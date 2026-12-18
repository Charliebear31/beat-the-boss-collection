//! The core <-> host interface (host/jg_core.h). On wasm32 these are imports from module "jg"; on native
//! builds (cargo test) they are stubs that record nothing.

pub const OP_END: u32 = 0;
pub const OP_VIEW: u32 = 1;
pub const OP_CLEAR: u32 = 2;
pub const OP_GLOBALS: u32 = 3;
pub const OP_DRAW: u32 = 4;
pub const OP_TARGET: u32 = 5;
/// Draw into a render target: u32 target id, x, y, w, h (top-left based; w or h 0 = whole target).
pub const OP_RTARGET: u32 = 6;
/// rt_create flag: a depth buffer.
pub const RT_DEPTH: u32 = 4;
/// rt_create flag: RGBA16F colour (an HDR camera buffer, Unity's ARGBHalf) instead of RGBA8.
pub const RT_HALF: u32 = 8;

pub const STATE_BLEND_ALPHA: u32 = 1;
pub const STATE_BLEND_ADD: u32 = 2;
pub const STATE_NO_DEPTH_WRITE: u32 = 4;
pub const STATE_NO_DEPTH_TEST: u32 = 8;
pub const STATE_CULL_NONE: u32 = 16;
pub const STATE_CULL_FRONT: u32 = 32;
/// One, One (Blend One One).
pub const STATE_BLEND_ONE_ONE: u32 = 64;
/// One, OneMinusSrcAlpha (premultiplied alpha).
pub const STATE_BLEND_PREMUL: u32 = 128;
/// DstColor, One.
pub const STATE_BLEND_DSTCOLOR_ONE: u32 = 256;
/// SrcAlpha, One, reverse subtract (particles).
pub const STATE_BLEND_SUB: u32 = 512;
/// DstColor, Zero (particles).
pub const STATE_BLEND_MUL: u32 = 1024;
/// Depth test ALWAYS with depth write (render::clear_viewport's quad: clears depth inside a viewport).
pub const STATE_DEPTH_ALWAYS: u32 = 2048;
/// One, OneMinusSrcColor (Unity 4 Particles/Additive (Soft), BTB).
pub const STATE_BLEND_SOFT_ADD: u32 = 4096;
/// All blend bits (at most one is set).
pub const STATE_BLEND_MASK: u32 = STATE_BLEND_ALPHA | STATE_BLEND_ADD | STATE_BLEND_ONE_ONE | STATE_BLEND_PREMUL
    | STATE_BLEND_DSTCOLOR_ONE | STATE_BLEND_SUB | STATE_BLEND_MUL | STATE_BLEND_SOFT_ADD;

/// tex_create clamp-word bits (host/jg_core.h).
pub const TEX_CLAMP: u32 = 1;
/// Point (nearest) filtering, JG_TEX_POINT.
pub const TEX_POINT: u32 = 2;

/// Vertex layout shared with the host: 12 f32 words.
#[repr(C)]
#[derive(Clone, Copy, Debug, Default)]
pub struct Vertex {
    pub pos: [f32; 3],
    pub normal: [f32; 3],
    pub uv: [f32; 2],
    pub color: [f32; 4],
}

#[cfg(target_arch = "wasm32")]
mod imp {
    #[link(wasm_import_module = "jg")]
    extern "C" {
        fn mesh_create(verts: *const u32, nverts: u32, idx: *const u32, nidx: u32) -> u32;
        fn mesh_free(id: u32);
        fn mesh_update(id: u32, verts: *const u32, nverts: u32, idx: *const u32, nidx: u32) -> u32;
        fn tex_create(w: u32, h: u32, rgba: *const u8, mips: u32, clamp: u32) -> u32;
        fn tex_free(id: u32);
        fn frame(cmds: *const u32, nwords: u32);
        fn log(level: u32, msg: *const u8, len: u32);
        fn time() -> f64;
        fn rt_create(w: u32, h: u32, flags: u32) -> u32;
        fn tex_flags(id: u32, flags: u32);
        fn rt_read(id: u32, x: u32, y: u32, w: u32, h: u32, out: *mut u8) -> u32;
    }
    pub fn rt_create_(w: u32, h: u32, flags: u32) -> u32 { unsafe { rt_create(w, h, flags) } }
    pub fn tex_flags_(id: u32, flags: u32) { unsafe { tex_flags(id, flags) } }
    pub fn rt_read_(id: u32, x: u32, y: u32, w: u32, h: u32, out: &mut [u8]) -> bool {
        unsafe { rt_read(id, x, y, w, h, out.as_mut_ptr()) != 0 }
    }
    pub fn mesh_create_(v: &[super::Vertex], i: &[u32]) -> u32 {
        unsafe { mesh_create(v.as_ptr() as *const u32, v.len() as u32, i.as_ptr(), i.len() as u32) }
    }
    pub fn mesh_free_(id: u32) { unsafe { mesh_free(id) } }
    pub fn mesh_update_(id: u32, v: &[super::Vertex], i: &[u32]) -> u32 {
        unsafe { mesh_update(id, v.as_ptr() as *const u32, v.len() as u32, i.as_ptr(), i.len() as u32) }
    }
    pub fn tex_create_(w: u32, h: u32, rgba: &[u8], mips: bool, clamp: bool) -> u32 {
        unsafe { tex_create(w, h, rgba.as_ptr(), mips as u32, clamp as u32) }
    }
    pub fn tex_free_(id: u32) { unsafe { tex_free(id) } }
    pub fn frame_(cmds: &[u32]) { unsafe { frame(cmds.as_ptr(), cmds.len() as u32) } }
    pub fn log_(level: u32, s: &str) { unsafe { log(level, s.as_ptr(), s.len() as u32) } }
    pub fn time_() -> f64 { unsafe { time() } }
}

#[cfg(not(target_arch = "wasm32"))]
mod imp {
    use std::sync::atomic::{AtomicU32, Ordering};
    static NEXT: AtomicU32 = AtomicU32::new(1);
    pub fn mesh_create_(_v: &[super::Vertex], _i: &[u32]) -> u32 { NEXT.fetch_add(1, Ordering::Relaxed) }
    pub fn mesh_free_(_id: u32) {}
    pub fn mesh_update_(id: u32, _v: &[super::Vertex], _i: &[u32]) -> u32 {
        if id != 0 { id } else { NEXT.fetch_add(1, Ordering::Relaxed) }
    }
    pub fn tex_create_(_w: u32, _h: u32, _rgba: &[u8], _mips: bool, _clamp: bool) -> u32 {
        NEXT.fetch_add(1, Ordering::Relaxed)
    }
    pub fn tex_free_(_id: u32) {}
    pub fn frame_(_cmds: &[u32]) {}
    pub fn log_(level: u32, s: &str) { eprintln!("[{level}] {s}") }
    pub fn time_() -> f64 { 0.0 }
    pub fn rt_create_(_w: u32, _h: u32, _flags: u32) -> u32 { NEXT.fetch_add(1, Ordering::Relaxed) }
    pub fn tex_flags_(_id: u32, _flags: u32) {}
    /// Native builds (cargo test) have no GPU: a read-back gives transparent black.
    pub fn rt_read_(_id: u32, _x: u32, _y: u32, _w: u32, _h: u32, out: &mut [u8]) -> bool { out.fill(0); true }
}

pub fn mesh_create(v: &[Vertex], idx: &[u32]) -> u32 { imp::mesh_create_(v, idx) }
pub fn mesh_free(id: u32) { if id != 0 { imp::mesh_free_(id) } }
/// Replaces the contents of a dynamic mesh (id 0 = create one); returns the id to keep using. The host
/// reuses the mesh's buffers (particles, lines: rebuilt every frame).
/// `idx` empty with `v` non-empty on an existing mesh = vertices only, the indices are kept (CPU skinning).
pub fn mesh_update(id: u32, v: &[Vertex], idx: &[u32]) -> u32 { imp::mesh_update_(id, v, idx) }
/// Vertex-only mesh_update (same vertex count as before; indices unchanged). For CPU skinning.
pub fn mesh_update_verts(id: u32, v: &[Vertex]) { if id != 0 && !v.is_empty() { imp::mesh_update_(id, v, &[]); } }
pub fn tex_create(w: u32, h: u32, rgba: &[u8], mips: bool, clamp: bool) -> u32 {
    assert!(rgba.len() >= (w * h * 4) as usize);
    imp::tex_create_(w, h, rgba, mips, clamp)
}
pub fn tex_free(id: u32) { if id != 0 { imp::tex_free_(id) } }
/// tex_create with point filtering (host flag JG_TEX_POINT = bit 1 of the clamp word), for pixel fonts.
pub fn tex_create_point(w: u32, h: u32, rgba: &[u8], clamp: bool) -> u32 {
    assert!(rgba.len() >= (w * h * 4) as usize);
    #[cfg(target_arch = "wasm32")]
    {
        #[link(wasm_import_module = "jg")]
        extern "C" { fn tex_create(w: u32, h: u32, rgba: *const u8, mips: u32, clamp: u32) -> u32; }
        unsafe { tex_create(w, h, rgba.as_ptr(), 0, clamp as u32 | TEX_POINT) }
    }
    #[cfg(not(target_arch = "wasm32"))]
    { imp::tex_create_(w, h, rgba, false, clamp) }
}
/// A render target (RenderTexture) of w x h pixels; flags = RT_DEPTH | TEX_CLAMP | TEX_POINT. The id is a texture
/// id: draws sample it, `tex_free` frees it, OP_RTARGET draws into it. 0 = failed (no GPU memory).
pub fn rt_create(w: u32, h: u32, flags: u32) -> u32 { imp::rt_create_(w.max(1), h.max(1), flags) }
/// Sampling flags (TEX_CLAMP | TEX_POINT) of a texture or target.
pub fn tex_flags(id: u32, flags: u32) { if id != 0 { imp::tex_flags_(id, flags) } }
/// ReadPixels: w x h RGBA8 at (x, y) from the bottom-left of target `id` (0 = the screen), rows bottom first.
/// Waits for the GPU; submit pending commands first (`Cmds::flush_keep_state`).
pub fn rt_read(id: u32, x: u32, y: u32, w: u32, h: u32, out: &mut [u8]) -> bool {
    if w == 0 || h == 0 || out.len() < (w * h * 4) as usize { return false; }
    imp::rt_read_(id, x, y, w, h, &mut out[..(w * h * 4) as usize])
}
pub fn submit_frame(cmds: &[u32]) { imp::frame_(cmds) }
pub fn log(level: u32, s: &str) { imp::log_(level, s) }
pub fn time() -> f64 { imp::time_() }

#[macro_export]
macro_rules! info { ($($t:tt)*) => { $crate::engine::host::log(2, &format!($($t)*)) } }
#[macro_export]
macro_rules! warn { ($($t:tt)*) => { $crate::engine::host::log(1, &format!($($t)*)) } }
#[macro_export]
macro_rules! error { ($($t:tt)*) => { $crate::engine::host::log(0, &format!($($t)*)) } }

/// One frame's command list.
#[derive(Default)]
pub struct Cmds {
    pub w: Vec<u32>,
    /// Start of the last TARGET/RTARGET, VIEW and GLOBALS ops in `w` (re-sent after `flush_keep_state`).
    last_target: Option<usize>,
    last_view: Option<usize>,
    last_globals: Option<usize>,
}

impl Cmds {
    fn f(&mut self, v: f32) { self.w.push(v.to_bits()) }
    fn fs(&mut self, v: &[f32]) { for x in v { self.f(*x) } }
    pub fn clear(&mut self, rgba: [f32; 4], color: bool, depth: bool) {
        self.w.push(OP_CLEAR);
        self.fs(&rgba);
        self.w.push(color as u32 | (depth as u32) << 1);
    }
    pub fn view(&mut self, proj: &[f32; 16], view: &[f32; 16], cam: [f32; 3]) {
        self.last_view = Some(self.w.len());
        self.w.push(OP_VIEW);
        self.fs(proj);
        self.fs(view);
        self.fs(&cam);
        self.f(1.0);
    }
    pub fn globals(&mut self, g: &[[f32; 4]]) {
        self.last_globals = Some(self.w.len());
        self.w.push(OP_GLOBALS);
        self.w.push(g.len() as u32);
        for v in g { self.fs(v) }
    }
    /// Draw into render target `id` (a `rt_create` id); rect from the top-left of its picture, 0 size = all.
    pub fn rtarget(&mut self, id: u32, x: u32, y: u32, w: u32, h: u32) {
        self.last_target = Some(self.w.len());
        self.w.extend_from_slice(&[OP_RTARGET, id, x, y, w, h]);
    }
    /// Submits what is queued (the host draws it now) and starts a new list on the same target, view and
    /// globals, so the commands after it draw the same. For ReadPixels in the middle of a frame.
    pub fn flush_keep_state(&mut self) {
        if self.w.is_empty() { return; }
        let words = |at: Option<usize>, len: usize, w: &[u32]| at.map(|i| w[i..(i + len).min(w.len())].to_vec()).unwrap_or_default();
        let t = words(self.last_target, 6, &self.w);
        let v = words(self.last_view, 37, &self.w);
        let g = match self.last_globals { Some(i) if i + 1 < self.w.len() => words(Some(i), 2 + 4 * self.w[i + 1] as usize, &self.w), _ => Vec::new() };
        self.submit();
        self.last_target = if t.is_empty() { None } else { Some(0) };
        self.w.extend_from_slice(&t);
        self.last_view = if v.is_empty() { None } else { Some(self.w.len()) };
        self.w.extend_from_slice(&v);
        self.last_globals = if g.is_empty() { None } else { Some(self.w.len()) };
        self.w.extend_from_slice(&g);
    }
    /// `model` is the 3x4 top of a column-major 4x4 written as three rows.
    pub fn draw(&mut self, mesh: u32, shader: u32, state: u32, model_rows: &[f32; 12], params: &[[f32; 4]], tex: &[u32]) {
        if mesh == 0 { return; }
        self.w.push(OP_DRAW);
        self.w.push(mesh);
        self.w.push(shader);
        self.w.push(state);
        self.fs(model_rows);
        self.w.push(params.len() as u32);
        for p in params { self.fs(p) }
        self.w.push(tex.len() as u32);
        self.w.extend_from_slice(tex);
    }
    pub fn target(&mut self, screen: u32, x: u32, y: u32, w: u32, h: u32) {
        self.last_target = Some(self.w.len());
        self.w.extend_from_slice(&[OP_TARGET, screen, x, y, w, h]);
    }
    pub fn submit(&mut self) {
        self.w.push(OP_END);
        submit_frame(&self.w);
        self.w.clear();
        self.last_target = None;
        self.last_view = None;
        self.last_globals = None;
    }
}
