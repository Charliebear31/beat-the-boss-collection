//! UI rendering: walks each canvas in hierarchy order (Unity's draw order), builds every Graphic's quads,
//! transforms them to screen pixels (overlay / screen-space camera canvases) or world space (world
//! canvases, TextMeshPro 3D), batches neighbours that share texture + shader + clip rect into one mesh
//! and draws them through the normal command list. Host meshes are reused while a batch is unchanged.
//!
//! Shader params for the UI shaders (host/shaders.h): [0] tint, [1] clip rect (xmin, ymin, xmax, ymax in
//! the vertex space; disabled when xmax < xmin), [2] outline colour, [3] (outline width, softness, 0, 0).
//! Vertex normal slot (unused by UI): x = SDF scale (screen px per SDF unit, TMP's `param.x`),
//! y = SDF weight (bold / dilate), z = 0.

use super::canvas::{root_canvases, Canvas, CanvasGroup, RenderMode};
use super::graphic::GraphicRef;
use super::mask::{Mask, RectMask2D};
use super::rect::{Rect, RectTransformExt};
use super::text::TextMeshPro;
use crate::engine::gc::Gc;
use crate::engine::host::{self, Cmds, Vertex};
use crate::engine::render::{screen_size, Camera};
use crate::engine::scene::Transform;
use glam::{Mat4, Vec2, Vec3, Vec4};
use std::cell::RefCell;

#[derive(Clone, Copy, Debug)]
pub struct UiVert {
    pub pos: Vec3,
    pub uv: [f32; 2],
    pub color: Vec4,
    /// Goes to the vertex normal: (SDF scale per local unit, SDF weight, 0).
    pub extra: [f32; 3],
}

/// One graphic's (or one font's part of a text's) geometry in local space.
#[derive(Clone, Debug)]
pub struct UiPrim {
    pub tex: u32,
    pub shader: u32,
    /// Material params 2 and 3 (outline colour, outline width...).
    pub p2: [f32; 4],
    pub p3: [f32; 4],
    pub verts: Vec<UiVert>,
    pub idx: Vec<u32>,
}

impl UiPrim {
    pub fn new(tex: u32, shader: u32) -> UiPrim { UiPrim { tex, shader, p2: [0.0; 4], p3: [0.0; 4], verts: Vec::new(), idx: Vec::new() } }
}

const NO_CLIP: [f32; 4] = [0.0, 0.0, -1.0, -1.0];

struct Batch {
    tex: u32,
    shader: u32,
    clip: [f32; 4],
    p2: [f32; 4],
    p3: [f32; 4],
    verts: Vec<Vertex>,
    idx: Vec<u32>,
}

/// How a canvas tree maps to the target: screen pixels or world (with a camera for SDF scales).
#[derive(Clone, Copy)]
enum Space {
    Screen,
    World { view_proj: Mat4, screen_h: f32, proj_y: f32 },
}

struct DrawRoot {
    order: i32,
    seq: usize,
    t: Gc<Transform>,
    alpha: f32,
    clip: Option<Rect>,
}

thread_local! {
    static MESHES: RefCell<(Vec<(u64, u32)>, usize)> = const { RefCell::new((Vec::new(), 0)) };
}

/// Called at the start of render_frame.
pub fn begin_frame() { MESHES.with(|m| m.borrow_mut().1 = 0); }

fn host_mesh(verts: &[Vertex], idx: &[u32]) -> u32 {
    let mut h: u64 = 0xcbf29ce484222325;
    let mut mix = |w: u32| { h ^= w as u64; h = h.wrapping_mul(0x100000001b3); };
    for v in verts {
        for f in v.pos.iter().chain(v.normal.iter()).chain(v.uv.iter()).chain(v.color.iter()) { mix(f.to_bits()); }
    }
    for i in idx { mix(*i); }
    mix(verts.len() as u32);
    MESHES.with(|m| {
        let mut m = m.borrow_mut();
        let slot = m.1;
        m.1 += 1;
        if slot < m.0.len() {
            if m.0[slot].0 == h && m.0[slot].1 != 0 { return m.0[slot].1; }
            host::mesh_free(m.0[slot].1);
            let id = host::mesh_create(verts, idx);
            m.0[slot] = (h, id);
            id
        } else {
            let id = host::mesh_create(verts, idx);
            m.0.push((h, id));
            id
        }
    })
}

/// Frees the meshes of batches that were not drawn this frame.
fn end_frame() {
    MESHES.with(|m| {
        let mut m = m.borrow_mut();
        let used = m.1;
        for (_, id) in m.0.drain(used..) { host::mesh_free(id); }
    });
}

fn clip_of_rect_world(t: &Gc<Transform>) -> Rect {
    let c = t.get_world_corners();
    let mut lo = Vec2::splat(f32::MAX);
    let mut hi = Vec2::splat(f32::MIN);
    for p in c { lo = lo.min(p.truncate()); hi = hi.max(p.truncate()); }
    Rect::min_max(lo, hi)
}

fn walk(t: &Gc<Transform>, alpha: f32, clip: Option<Rect>, is_root: bool, space: Space, out: &mut Vec<Batch>, roots: &mut Vec<DrawRoot>) {
    let go = t.game_object();
    if !go.active_in_hierarchy() { return; }
    if !is_root {
        if let Some(c) = go.get_component::<Canvas>() {
            if c.base.enabled && c.override_sorting {
                let seq = roots.len() + 1000;
                roots.push(DrawRoot { order: c.sorting_order, seq, t: t.clone(), alpha, clip });
                return;
            }
        }
    }
    let mut a = alpha;
    for g in go.get_components::<CanvasGroup>() {
        if !g.base.enabled { continue; }
        if g.ignore_parent_groups { a = g.alpha; } else { a *= g.alpha; }
    }
    // Masks: rectangular clip of this rect for the children (stencil Masks too; see mask.rs).
    let mut child_clip = clip;
    let mut draw_self = true;
    if let Some(m) = go.get_component::<Mask>() {
        if m.base.enabled {
            let r = clip_of_rect_world(t);
            child_clip = Some(child_clip.map(|c| c.intersect(&r)).unwrap_or(r));
            draw_self = m.show_mask_graphic;
        }
    }
    if let Some(m) = go.get_component::<RectMask2D>() {
        if m.base.enabled {
            let mut r = clip_of_rect_world(t);
            let p = m.padding;
            r = Rect::new(r.x + p.x, r.y + p.y, r.width - p.x - p.z, r.height - p.y - p.w);
            child_clip = Some(child_clip.map(|c| c.intersect(&r)).unwrap_or(r));
        }
    }
    if draw_self {
        if let Some(gr) = GraphicRef::of(&go) {
            if gr.base().enabled && !gr.g().cull {
                emit_graphic(&gr, t, a, if gr.g().maskable { clip } else { None }, space, out);
            }
        }
    }
    for ch in t.children.clone() {
        walk(&ch, a, child_clip, false, space, out, roots);
    }
}

fn emit_graphic(gr: &GraphicRef, t: &Gc<Transform>, alpha: f32, clip: Option<Rect>, space: Space, out: &mut Vec<Batch>) {
    // (A RawImage showing a RenderTexture samples the render target like any texture: RawImage::populate.)
    let mut prims = Vec::new();
    gr.populate(&mut prims);
    let g = gr.g();
    let tint = g.cr_color * Vec4::new(1.0, 1.0, 1.0, alpha);
    let m = t.local_to_world();
    emit_prims(&prims, &m, tint, clip, space, out);
}

fn emit_prims(prims: &[UiPrim], m: &Mat4, tint: Vec4, clip: Option<Rect>, space: Space, out: &mut Vec<Batch>) {
    let unit = m.transform_vector3(Vec3::X).length().max(1e-6);
    let cl = clip.map(|c| [c.x, c.y, c.x_max(), c.y_max()]).unwrap_or(NO_CLIP);
    for p in prims {
        if p.idx.is_empty() || tint.w <= 0.0 { continue; }
        let need_new = match out.last() {
            Some(b) => b.tex != p.tex || b.shader != p.shader || b.clip != cl || b.p2 != p.p2 || b.p3 != p.p3 || b.verts.len() + p.verts.len() > 60000,
            None => true,
        };
        if need_new {
            out.push(Batch { tex: p.tex, shader: p.shader, clip: cl, p2: p.p2, p3: p.p3, verts: Vec::new(), idx: Vec::new() });
        }
        let b = out.last_mut().unwrap();
        let base = b.verts.len() as u32;
        for v in &p.verts {
            let w = m.transform_point3(v.pos);
            let mut px = unit;
            if let Space::World { view_proj, screen_h, proj_y } = space {
                // Screen pixels per world unit at this point (for the SDF edge width).
                let c = view_proj * w.extend(1.0);
                px *= screen_h * 0.5 * proj_y.abs() / c.w.abs().max(1e-4);
            }
            b.verts.push(Vertex {
                pos: w.to_array(),
                normal: [v.extra[0] * px, v.extra[1], v.extra[2]],
                uv: v.uv,
                color: (v.color * tint).to_array(),
            });
        }
        b.idx.extend(p.idx.iter().map(|i| i + base));
    }
}

const IDENTITY_ROWS: [f32; 12] = [1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0];

fn submit(cmds: &mut Cmds, batches: &[Batch], state: u32) {
    for b in batches {
        if b.idx.is_empty() { continue; }
        let id = host_mesh(&b.verts, &b.idx);
        let params = [[1.0, 1.0, 1.0, 1.0], b.clip, b.p2, b.p3];
        cmds.draw(id, b.shader, state, &IDENTITY_ROWS, &params, &[b.tex]);
    }
}

fn screen_view(cmds: &mut Cmds) {
    let (w, h) = screen_size();
    let proj = Mat4::orthographic_rh_gl(0.0, w as f32, 0.0, h as f32, -100000.0, 100000.0);
    cmds.view(&proj.to_cols_array(), &Mat4::IDENTITY.to_cols_array(), [0.0, 0.0, 0.0]);
}

const SCREEN_STATE: u32 = host::STATE_BLEND_ALPHA | host::STATE_NO_DEPTH_WRITE | host::STATE_NO_DEPTH_TEST | host::STATE_CULL_NONE;
const WORLD_STATE: u32 = host::STATE_BLEND_ALPHA | host::STATE_NO_DEPTH_WRITE | host::STATE_CULL_NONE;

fn draw_roots(cmds: &mut Cmds, roots: Vec<DrawRoot>, space: Space, state: u32) {
    let mut roots = roots;
    let mut done: Vec<(i32, usize, Vec<Batch>)> = Vec::new();
    while !roots.is_empty() {
        let mut more = Vec::new();
        for r in roots.drain(..) {
            let mut out = Vec::new();
            let mut found = Vec::new();
            walk(&r.t, r.alpha, r.clip, true, space, &mut out, &mut found);
            done.push((r.order, r.seq, out));
            more.extend(found);
        }
        roots = more;
    }
    done.sort_by_key(|d| (d.0, d.1));
    for (_, _, b) in done { submit(cmds, &b, state); }
}

/// Screen Space - Overlay canvases (and camera canvases without a camera), after every camera.
pub fn render_overlay(cmds: &mut Cmds) {
    let roots: Vec<DrawRoot> = root_canvases()
        .into_iter()
        .filter(|c| match c.render_mode {
            RenderMode::ScreenSpaceOverlay => true,
            RenderMode::ScreenSpaceCamera => c.camera().map(|k| !k.base.enabled).unwrap_or(true),
            RenderMode::WorldSpace => false,
        })
        .enumerate()
        .map(|(i, c)| DrawRoot { order: c.sorting_order, seq: i, t: c.base.transform(), alpha: 1.0, clip: None })
        .collect();
    if !roots.is_empty() {
        screen_view(cmds);
        draw_roots(cmds, roots, Space::Screen, SCREEN_STATE);
    }
    end_frame();
}

/// Inside a camera's pass (after its transparent queue): world-space canvases and TextMeshPro 3D seen by
/// this camera, then its Screen Space - Camera canvases. `proj`/`view` are the camera's matrices.
pub fn render_camera(cmds: &mut Cmds, cam: &Gc<Camera>, proj: &Mat4, view: &Mat4) {
    let (_, sh) = screen_size();
    let vp = *proj * *view;
    let space = Space::World { view_proj: vp, screen_h: sh as f32, proj_y: proj.y_axis.y };
    let visible = |t: &Gc<Transform>| (1u32 << (t.game_object().layer as u32 & 31)) & cam.culling_mask != 0;
    let canvases = root_canvases();
    let world: Vec<DrawRoot> = canvases
        .iter()
        .filter(|c| c.render_mode == RenderMode::WorldSpace && visible(&c.base.transform()))
        .enumerate()
        .map(|(i, c)| DrawRoot { order: c.sorting_order, seq: i, t: c.base.transform(), alpha: 1.0, clip: None })
        .collect();
    if !world.is_empty() { draw_roots(cmds, world, space, WORLD_STATE); }
    // TextMeshPro (3D, MeshRenderer-based).
    let mut out = Vec::new();
    for t in crate::engine::scene::find_objects_of_type::<TextMeshPro>() {
        if !t.base.enabled || !visible(&t.base.transform()) { continue; }
        let mut prims = Vec::new();
        t.populate(&mut prims);
        let m = t.base.transform().local_to_world();
        emit_prims(&prims, &m, Vec4::ONE, None, space, &mut out);
    }
    submit(cmds, &out, WORLD_STATE);
    let screen: Vec<DrawRoot> = canvases
        .iter()
        .filter(|c| c.render_mode == RenderMode::ScreenSpaceCamera && c.camera().map(|k| Gc::ptr_eq(&k, cam)).unwrap_or(false))
        .enumerate()
        .map(|(i, c)| DrawRoot { order: c.sorting_order, seq: i, t: c.base.transform(), alpha: 1.0, clip: None })
        .collect();
    if !screen.is_empty() {
        screen_view(cmds);
        draw_roots(cmds, screen, Space::Screen, SCREEN_STATE);
        cmds.view(&proj.to_cols_array(), &view.to_cols_array(), cam.base.transform().position().to_array());
    }
}
