//! UnityEngine.Graphics / RenderTexture statics / GL.Clear / Texture2D.ReadPixels over the host's render targets
//! (host/jg_core.h gfx_rt_*): Graphics.Blit (with a material = a post shader on a full-screen quad),
//! RenderTexture.active, GetTemporary/ReleaseTemporary, and the OnRenderImage chain state used by
//! render::render_frame.
//!
//! Where the commands go: inside the frame (a camera's OnRenderImage) they are appended to the frame's command
//! list (`install_frame`), so they draw in Unity's order; anywhere else (Start/Update: NewWorldTextureMixer,
//! SkyProbeRenderer, the world-gen test views) they are submitted at once, like Unity's immediate Graphics calls.

use super::gc::Gc;
use super::host::{self, Cmds, Vertex};
use super::render::{shader, Material, Texture};
use glam::Vec4;
use std::cell::{Cell, RefCell};

thread_local! {
    /// The frame's command list while a camera's OnRenderImage runs (None = draw immediately).
    static FRAME: RefCell<Option<Cmds>> = const { RefCell::new(None) };
    /// RenderTexture.active (None = the screen).
    static ACTIVE: RefCell<Option<Gc<Texture>>> = const { RefCell::new(None) };
    /// The OnRenderImage chain of the camera being drawn: its final destination (None = screen) and that
    /// destination's viewport (top-left based), plus (near, far) for the post shaders' globals.
    static CHAIN: RefCell<Option<Chain>> = const { RefCell::new(None) };
    /// Blits made into each destination during one OnRenderImage call (to find effects that drew nothing).
    static BLITS: Cell<u32> = const { Cell::new(0) };
    static QUAD: Cell<u32> = const { Cell::new(0) };
    static TEMPS: RefCell<Vec<Temp>> = const { RefCell::new(Vec::new()) };
    static WARNED: RefCell<Vec<String>> = const { RefCell::new(Vec::new()) };
    static STATS: Cell<(u32, u32)> = const { Cell::new((0, 0)) };
}

struct Chain {
    final_dst: Option<Gc<Texture>>,
    final_vp: (u32, u32, u32, u32),
    near: f32,
    far: f32,
}

struct Temp {
    tex: Gc<Texture>,
    in_use: bool,
    idle_frames: u32,
}

pub(crate) fn warn_once(key: &str, msg: &str) {
    let first = WARNED.with(|w| {
        let mut w = w.borrow_mut();
        if w.iter().any(|k| k == key) { false } else { w.push(key.to_string()); true }
    });
    if first { crate::warn!("{msg}"); }
}

/// Runs `f` with the frame's command list as the target of Graphics calls (camera OnRenderImage).
pub(crate) fn install_frame<R>(cmds: &mut Cmds, f: impl FnOnce() -> R) -> R {
    let taken = core::mem::take(cmds);
    let prev = FRAME.with(|c| c.borrow_mut().replace(taken));
    let r = f();
    let back = FRAME.with(|c| core::mem::replace(&mut *c.borrow_mut(), prev));
    *cmds = back.unwrap_or_default();
    r
}

/// Appends to the frame's list when inside one, else builds a list and submits it now.
fn with_cmds<R>(f: impl FnOnce(&mut Cmds) -> R) -> R {
    let inside = FRAME.with(|c| c.borrow().is_some());
    if inside {
        FRAME.with(|c| f(c.borrow_mut().as_mut().unwrap()))
    } else {
        let mut c = Cmds::default();
        let r = f(&mut c);
        if !c.w.is_empty() { c.submit(); }
        r
    }
}

pub(crate) fn begin_chain(final_dst: Option<Gc<Texture>>, final_vp: (u32, u32, u32, u32), near: f32, far: f32) {
    CHAIN.with(|c| *c.borrow_mut() = Some(Chain { final_dst, final_vp, near, far }));
}
pub(crate) fn end_chain() { CHAIN.with(|c| *c.borrow_mut() = None); }
pub(crate) fn reset_blits() { BLITS.with(|b| b.set(0)); }
pub(crate) fn blits() -> u32 { BLITS.with(|b| b.get()) }

fn same(a: &Option<Gc<Texture>>, b: &Option<&Gc<Texture>>) -> bool {
    match (a, b) {
        (None, None) => true,
        (Some(x), Some(y)) => Gc::ptr_eq(x, y),
        _ => false,
    }
}

/// Binds `dst` (None = the screen) for drawing. The camera chain's final destination gets the camera's own
/// viewport; anything else is drawn whole.
fn bind(cmds: &mut Cmds, dst: Option<&Gc<Texture>>) -> bool {
    let vp = CHAIN.with(|c| c.borrow().as_ref().filter(|ch| same(&ch.final_dst, &dst)).map(|ch| ch.final_vp));
    match dst {
        Some(t) => {
            let id = t.m().gpu_id();
            if id == 0 { return false; }
            let (x, y, w, h) = vp.unwrap_or((0, 0, 0, 0));
            cmds.rtarget(id, x, y, w, h);
            super::render::set_target_size(Some((t.width.max(1), t.height.max(1))));
        }
        None => {
            let (sw, sh) = super::render::screen_size();
            let (x, y, w, h) = vp.unwrap_or((0, 0, sw, sh));
            cmds.target(0, x, y, w, h);
            super::render::set_target_size(None);
        }
    }
    true
}

/// The full-screen quad: clip-space corners, uv 0..1 with v = 0 at the bottom (Unity's Blit quad).
fn quad() -> u32 {
    QUAD.with(|q| {
        if q.get() == 0 {
            let v = |x: f32, y: f32, u: f32, w: f32| Vertex { pos: [x, y, 0.0], normal: [0.0, 0.0, 1.0], uv: [u, w], color: [1.0; 4] };
            q.set(host::mesh_create(&[v(-1.0, -1.0, 0.0, 0.0), v(1.0, -1.0, 1.0, 0.0), v(1.0, 1.0, 1.0, 1.0), v(-1.0, 1.0, 0.0, 1.0)], &[0, 1, 2, 0, 2, 3]));
        }
        q.get()
    })
}

const IDENT: [f32; 16] = [1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0];
const ROWS: [f32; 12] = [1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0];
const POST_STATE: u32 = host::STATE_NO_DEPTH_TEST | host::STATE_NO_DEPTH_WRITE | host::STATE_CULL_NONE;

fn blit_cmds(cmds: &mut Cmds, src: Option<&Gc<Texture>>, dst: Option<&Gc<Texture>>, mat: Option<&Gc<Material>>, pass: i32) {
    if let (Some(s), Some(d)) = (src, dst) {
        if Gc::ptr_eq(s, d) { warn_once("blit-self", "Graphics.Blit with source == destination: skipped"); return; }
    }
    if !bind(cmds, dst) { return; }
    cmds.view(&IDENT, &IDENT, [0.0; 3]);
    let (near, far) = CHAIN.with(|c| c.borrow().as_ref().map(|ch| (ch.near, ch.far))).unwrap_or((0.3, 1000.0));
    cmds.globals(&super::render::globals().to_array(near, far));
    let q = quad();
    match mat {
        Some(m) => {
            // Unity: Blit sets the material's _MainTex to the source.
            if let Some(s) = src { m.m().set_texture("_MainTex", Some(s.clone())); }
            if pass > 0 {
                let key = format!("blit-pass-{}-{}", m.shader, pass);
                warn_once(&key, &format!("Graphics.Blit: material '{}' (shader {}) pass {pass} is not translated: pass 0 drawn", m.name, m.shader));
            }
            let tex: Vec<u32> = m.textures.iter().map(|t| t.as_ref().map(|t| t.m().gpu_id()).unwrap_or(0)).collect();
            let state = (m.state() & host::STATE_BLEND_MASK) | POST_STATE;
            cmds.draw(q, m.shader, state, &ROWS, &m.params, &tex);
        }
        None => {
            // Plain copy: the DEV unlit shader (tex0 * params[0] * vertex colour).
            let id = src.map(|s| s.m().gpu_id()).unwrap_or(0);
            cmds.draw(q, shader::UNLIT_COLOR, POST_STATE, &ROWS, &[[1.0; 4]], &[id]);
        }
    }
    BLITS.with(|b| b.set(b.get() + 1));
    STATS.with(|s| { let v = s.get(); s.set((v.0 + 1, v.1)); });
}

/// `Graphics.Blit(source, dest, mat, pass)`: dest None = the screen (inside a camera's OnRenderImage: that
/// camera's viewport). `mat` None = a plain copy.
pub fn blit(src: Option<&Gc<Texture>>, dst: Option<&Gc<Texture>>, mat: Option<&Gc<Material>>, pass: i32) {
    with_cmds(|c| blit_cmds(c, src, dst, mat, pass));
}
/// `Graphics.Blit(source, dest)`.
pub fn blit_copy(src: &Gc<Texture>, dst: Option<&Gc<Texture>>) { blit(Some(src), dst, None, 0) }
/// `Graphics.Blit(null, mat)` / `Graphics.Blit(source, mat)`: into RenderTexture.active.
pub fn blit_to_active(src: Option<&Gc<Texture>>, mat: &Gc<Material>, pass: i32) {
    let a = active();
    blit(src, a.as_ref(), Some(mat), pass);
}
thread_local! {
    /// Collection widescreen frame: (left texture, right texture, the game's own aspect). PORT: not in any
    /// original game; BTB1's 3:2 room leaves side strips on a 16:9 screen and the collection fills them.
    static SIDE_FRAME: RefCell<Option<(Gc<Texture>, Gc<Texture>, f32)>> = const { RefCell::new(None) };
}

/// Sets (or clears) the side frame drawn in the strips beside a `aspect` (w / h) picture.
pub fn set_side_frame(f: Option<(Gc<Texture>, Gc<Texture>, f32)>) { SIDE_FRAME.with(|s| *s.borrow_mut() = f); }

thread_local! {
    static SCREEN_HOOK: Cell<Option<fn(&mut Cmds)>> = const { Cell::new(None) };
}
/// Collection launcher: drawn on the screen after everything else (not Unity API).
pub fn set_screen_hook(f: Option<fn(&mut Cmds)>) { SCREEN_HOOK.with(|h| h.set(f)); }
pub(crate) fn draw_screen_hook(cmds: &mut Cmds) {
    if let Some(f) = SCREEN_HOOK.with(|h| h.get()) {
        let (sw, sh) = super::render::screen_size();
        cmds.target(0, 0, 0, sw, sh);
        cmds.view(&IDENT, &IDENT, [0.0; 3]);
        f(cmds);
    }
}
/// The shared unit quad (-1..1, uv 0..1) for screen drawing.
pub fn screen_quad() -> u32 { quad() }

/// Draws the side frame over the strips left and right of the centred game picture (render_frame, after the
/// screen cameras). Nothing when no frame is set or the screen is not wider than the game.
pub(crate) fn draw_side_frame(cmds: &mut Cmds) {
    let Some((l, r, aspect)) = SIDE_FRAME.with(|s| s.borrow().clone()) else { return };
    let (sw, sh) = super::render::screen_size();
    let game_w = (sh as f32 * aspect).round() as u32;
    if game_w + 2 > sw { return; }
    let bw = (sw - game_w) / 2;
    let q = quad();
    for (tex, x) in [(&l, 0), (&r, sw - bw)] {
        cmds.target(0, x, 0, bw, sh);
        cmds.view(&IDENT, &IDENT, [0.0; 3]);
        cmds.draw(q, shader::UNLIT_COLOR, POST_STATE, &ROWS, &[[1.0; 4]], &[tex.m().gpu_id()]);
    }
    cmds.target(0, 0, 0, sw, sh);
}

/// A copy inside an already open list (render.rs: the fallback when an effect drew nothing).
pub(crate) fn blit_in(cmds: &mut Cmds, src: &Gc<Texture>, dst: Option<&Gc<Texture>>) { blit_cmds(cmds, Some(src), dst, None, 0) }

/// `RenderTexture.active` (get / set). `Graphics.SetRenderTarget(rt)` is the same setter here (PORT: the cube
/// face / mip arguments are not supported; there are no cube targets).
pub fn active() -> Option<Gc<Texture>> { ACTIVE.with(|a| a.borrow().clone()) }
pub fn set_active(t: Option<Gc<Texture>>) { ACTIVE.with(|a| *a.borrow_mut() = t); }
pub fn set_render_target(t: Option<Gc<Texture>>) { set_active(t) }

/// `GL.Clear(clearDepth, clearColor, color)` on RenderTexture.active (the whole target).
pub fn gl_clear(clear_depth: bool, clear_color: bool, color: Vec4) {
    let a = active();
    with_cmds(|c| {
        if bind(c, a.as_ref()) { c.clear(color.to_array(), clear_color, clear_depth); }
    });
}

/// `RenderTexture.GetTemporary(w, h, depth)`: a pooled target (bilinear, clamp), contents undefined.
pub fn get_temporary(w: u32, h: u32, depth: u32) -> Gc<Texture> { get_temporary_fmt(w, h, depth, false) }
/// `RenderTexture.GetTemporary(w, h, depth, RenderTextureFormat.DefaultHDR)` when `hdr` (host RGBA16F target).
pub fn get_temporary_fmt(w: u32, h: u32, depth: u32, hdr: bool) -> Gc<Texture> {
    let (w, h) = (w.max(1), h.max(1));
    let found = TEMPS.with(|t| {
        let mut t = t.borrow_mut();
        let e = t.iter_mut().find(|e| !e.in_use && e.tex.width == w && e.tex.height == h && (e.tex.depth > 0) == (depth > 0) && !e.tex.point && e.tex.hdr == hdr)?;
        e.in_use = true;
        e.idle_frames = 0;
        Some(e.tex.clone())
    });
    if let Some(t) = found { return t; }
    let t = Texture::render_texture(w, h, depth);
    t.m().hdr = hdr;
    t.m().name = format!("TempBuffer {w}x{h}{}", if hdr { " HDR" } else { "" });
    TEMPS.with(|p| p.borrow_mut().push(Temp { tex: t.clone(), in_use: true, idle_frames: 0 }));
    t
}
/// `RenderTexture.ReleaseTemporary(rt)`.
pub fn release_temporary(t: &Gc<Texture>) {
    TEMPS.with(|p| { if let Some(e) = p.borrow_mut().iter_mut().find(|e| Gc::ptr_eq(&e.tex, t)) { e.in_use = false; } });
}
/// Once per frame: temporaries unused for a while are freed (Unity frees them after a few frames too).
pub(crate) fn end_frame() {
    TEMPS.with(|p| {
        let mut p = p.borrow_mut();
        for e in p.iter_mut() { if !e.in_use { e.idle_frames += 1; } }
        p.retain(|e| e.in_use || e.idle_frames < 30);
    });
}
/// (blits so far, live temporaries) for logs.
pub fn stats() -> (u32, usize) { (STATS.with(|s| s.get().0), TEMPS.with(|p| p.borrow().len())) }

/// `Texture2D.ReadPixels(new Rect(x, y, w, h), dx, dy)`: pixels of RenderTexture.active (None = the screen) from
/// its bottom-left into `dst`'s CPU copy at (dx, dy); `Apply()` uploads them. Anything queued is drawn first.
pub fn read_pixels(dst: &Gc<Texture>, x: i32, y: i32, w: i32, h: i32, dx: i32, dy: i32) {
    FRAME.with(|c| { if let Some(c) = c.borrow_mut().as_mut() { c.flush_keep_state(); } });
    let src = active();
    let (sw, sh) = match &src { Some(t) => (t.width as i32, t.height as i32), None => { let (a, b) = super::render::screen_size(); (a as i32, b as i32) } };
    let id = match &src { Some(t) => t.m().gpu_id(), None => 0 };
    // Unity clamps the rect to the source.
    let (x0, y0) = (x.max(0), y.max(0));
    let (x1, y1) = ((x + w).min(sw), (y + h).min(sh));
    if x1 <= x0 || y1 <= y0 { return; }
    let (rw, rh) = ((x1 - x0) as u32, (y1 - y0) as u32);
    let mut buf = vec![0u8; (rw * rh * 4) as usize];
    if !host::rt_read(id, x0 as u32, y0 as u32, rw, rh, &mut buf) {
        warn_once("readpixels-fail", "Texture2D.ReadPixels: the host could not read the target");
        return;
    }
    let d = dst.m();
    let (tw, th) = (d.width as i32, d.height as i32);
    let ox = dx + (x0 - x);
    let oy = dy + (y0 - y);
    let px = d.cpu_pixels();
    for r in 0..rh as i32 {
        let ty = oy + r;
        if ty < 0 || ty >= th { continue; }
        for c in 0..rw as i32 {
            let tx = ox + c;
            if tx < 0 || tx >= tw { continue; }
            let si = ((r * rw as i32 + c) * 4) as usize;
            let di = ((ty * tw + tx) * 4) as usize;
            px[di..di + 4].copy_from_slice(&buf[si..si + 4]);
        }
    }
}
