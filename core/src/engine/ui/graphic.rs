//! Graphic (base data shared by every UI drawable), Sprite, Image (Simple / Sliced / Tiled / Filled),
//! RawImage, the CanvasRenderer colour (Selectable tints, CrossFadeColor) and Unity's built-in UI sprites.

use super::canvas::{canvas_of, fresh_base};
use super::draw::{UiPrim, UiVert};
use super::rect::{Rect, RectTransformExt};
use super::text::TextMeshProUgui;
use crate::engine::gc::Gc;
use crate::engine::render::{shader, Texture};
use crate::engine::scene::{Base, Component, GameObject};
use glam::{Vec2, Vec3, Vec4};
use std::cell::RefCell;
use std::collections::HashMap;

/// UnityEngine.Sprite: a rect of a texture with 9-slice borders.
pub struct Sprite {
    pub name: String,
    pub texture: Option<Gc<Texture>>,
    /// Pixels in the texture (y up from the bottom row, Unity convention).
    pub rect: Rect,
    /// Left, bottom, right, top in pixels.
    pub border: Vec4,
    pub pixels_per_unit: f32,
    /// Normalized pivot.
    pub pivot: Vec2,
}

impl Sprite {
    pub fn new(name: &str, texture: Gc<Texture>, rect: Rect, border: Vec4, ppu: f32) -> Gc<Sprite> {
        Gc::new(Sprite { name: name.into(), texture: Some(texture), rect, border, pixels_per_unit: ppu, pivot: Vec2::splat(0.5) })
    }
    /// Sprite.Create over a whole texture.
    pub fn whole(name: &str, texture: Gc<Texture>, ppu: f32) -> Gc<Sprite> {
        let r = Rect::new(0.0, 0.0, texture.width as f32, texture.height as f32);
        Sprite::new(name, texture, r, Vec4::ZERO, ppu)
    }
    fn tex_size(&self) -> Vec2 {
        self.texture.as_ref().map(|t| Vec2::new(t.width as f32, t.height as f32)).unwrap_or(Vec2::ONE)
    }
    /// DataUtility.GetOuterUV: (xmin, ymin, xmax, ymax).
    pub fn outer_uv(&self) -> Vec4 {
        let s = self.tex_size();
        Vec4::new(self.rect.x / s.x, self.rect.y / s.y, self.rect.x_max() / s.x, self.rect.y_max() / s.y)
    }
    /// DataUtility.GetInnerUV.
    pub fn inner_uv(&self) -> Vec4 {
        let s = self.tex_size();
        let b = self.border;
        Vec4::new((self.rect.x + b.x) / s.x, (self.rect.y + b.y) / s.y, (self.rect.x_max() - b.z) / s.x, (self.rect.y_max() - b.w) / s.y)
    }
    pub fn has_border(&self) -> bool { self.border != Vec4::ZERO }
    pub fn texture_id(&self) -> u32 { self.texture.as_ref().map(|t| t.m().gpu_id()).unwrap_or(0) }
    /// DataUtility.GetMinSize.
    pub fn min_size(&self) -> Vec2 { Vec2::new(self.border.x + self.border.z, self.border.y + self.border.w) }
}

#[derive(Clone, Copy, Debug)]
struct Tween {
    from: Vec4,
    to: Vec4,
    t: f32,
    dur: f32,
    rgb: bool,
    alpha: bool,
    unscaled: bool,
}

/// The data of UnityEngine.UI.Graphic + its CanvasRenderer.
#[derive(Clone, Debug)]
pub struct GraphicBase {
    pub color: Vec4,
    pub raycast_target: bool,
    /// Left, bottom, right, top (Unity raycastPadding).
    pub raycast_padding: Vec4,
    pub maskable: bool,
    /// CanvasRenderer.GetColor (multiplied in when drawing; Selectable transitions tween it).
    pub cr_color: Vec4,
    /// CanvasRenderer.cull.
    pub cull: bool,
    tween: Option<Tween>,
}

impl Default for GraphicBase {
    fn default() -> Self {
        GraphicBase { color: Vec4::ONE, raycast_target: true, raycast_padding: Vec4::ZERO, maskable: true, cr_color: Vec4::ONE, cull: false, tween: None }
    }
}

impl GraphicBase {
    pub fn with_color(c: Vec4) -> Self { GraphicBase { color: c, ..Default::default() } }
}

/// A Graphic on a GameObject (Unity allows one per object).
#[derive(Clone)]
pub enum GraphicRef {
    Image(Gc<Image>),
    Raw(Gc<RawImage>),
    Text(Gc<TextMeshProUgui>),
}

impl GraphicRef {
    pub fn of(go: &GameObject) -> Option<GraphicRef> {
        for s in &go.comps {
            if s.c.base().destroyed { continue; }
            if let Some(i) = Gc::<Image>::from_any(&s.any) { return Some(GraphicRef::Image(i)); }
            if let Some(i) = Gc::<RawImage>::from_any(&s.any) { return Some(GraphicRef::Raw(i)); }
            if let Some(i) = Gc::<TextMeshProUgui>::from_any(&s.any) { return Some(GraphicRef::Text(i)); }
        }
        None
    }
    pub fn base(&self) -> &Base {
        match self { GraphicRef::Image(i) => &i.base, GraphicRef::Raw(i) => &i.base, GraphicRef::Text(i) => &i.base }
    }
    pub fn g(&self) -> &mut GraphicBase {
        match self { GraphicRef::Image(i) => &mut i.m().g, GraphicRef::Raw(i) => &mut i.m().g, GraphicRef::Text(i) => &mut i.m().g }
    }
    pub fn game_object(&self) -> Gc<GameObject> { self.base().game_object() }
    pub fn is_active_and_enabled(&self) -> bool { self.base().enabled && !self.base().destroyed && self.game_object().active_in_hierarchy() }
    pub fn addr(&self) -> usize {
        match self { GraphicRef::Image(i) => i.addr(), GraphicRef::Raw(i) => i.addr(), GraphicRef::Text(i) => i.addr() }
    }
    /// Builds this graphic's quads in its RectTransform's local space.
    pub fn populate(&self, out: &mut Vec<UiPrim>) {
        match self {
            GraphicRef::Image(i) => i.populate(out),
            GraphicRef::Raw(i) => i.populate(out),
            GraphicRef::Text(t) => t.populate(out),
        }
    }
    /// Graphic.CrossFadeColor (on the CanvasRenderer colour).
    pub fn cross_fade_color(&self, target: Vec4, duration: f32, ignore_time_scale: bool, use_alpha: bool) {
        cross_fade(self, target, duration, ignore_time_scale, use_alpha, true)
    }
    /// Graphic.CrossFadeAlpha.
    pub fn cross_fade_alpha(&self, alpha: f32, duration: f32, ignore_time_scale: bool) {
        cross_fade(self, Vec4::new(1.0, 1.0, 1.0, alpha), duration, ignore_time_scale, true, false)
    }
    /// Unity's Graphic.Raycast: active, raycastTarget, inside the padded rect (screen-space canvases).
    pub fn raycast_hit(&self, screen: Vec2) -> bool {
        let g = self.g();
        if !g.raycast_target || !self.is_active_and_enabled() { return false; }
        let t = self.game_object().transform.clone();
        let Some(p) = super::rect::screen_point_to_local(&t, screen) else { return false };
        let r = t.rect();
        let pad = g.raycast_padding;
        let rr = Rect::new(r.x + pad.x, r.y + pad.y, r.width - pad.x - pad.z, r.height - pad.y - pad.w);
        rr.contains(p)
    }
    /// ILayoutElement values (min, preferred, flexible) on `axis`.
    pub fn layout_sizes(&self, axis: usize) -> (f32, f32, f32) {
        match self {
            GraphicRef::Image(i) => i.layout_sizes(axis),
            GraphicRef::Raw(i) => {
                let p = i.texture.as_ref().map(|t| if axis == 0 { t.width as f32 * i.uv_rect.width } else { t.height as f32 * i.uv_rect.height }).unwrap_or(0.0);
                (0.0, p, -1.0)
            }
            GraphicRef::Text(t) => {
                let p = if axis == 0 { t.preferred_width() } else { t.preferred_height() };
                (0.0, p, -1.0)
            }
        }
    }
}

thread_local! {
    static TWEENS: RefCell<Vec<GraphicRef>> = const { RefCell::new(Vec::new()) };
}

fn cross_fade(gr: &GraphicRef, target: Vec4, duration: f32, unscaled: bool, alpha: bool, rgb: bool) {
    let g = gr.g();
    let cur = g.cr_color;
    let mut to = cur;
    if rgb { to.x = target.x; to.y = target.y; to.z = target.z; }
    if alpha { to.w = target.w; }
    if duration <= 0.0 || !gr.is_active_and_enabled() {
        g.cr_color = to;
        g.tween = None;
        return;
    }
    if to == cur { g.tween = None; return; }
    g.tween = Some(Tween { from: cur, to, t: 0.0, dur: duration, rgb, alpha, unscaled });
    let a = gr.addr();
    TWEENS.with(|t| {
        let mut t = t.borrow_mut();
        if !t.iter().any(|x| x.addr() == a) { t.push(gr.clone()); }
    });
}

/// Advances CrossFadeColor/CrossFadeAlpha tweens (TweenRunner).
pub fn update_tweens() {
    let list = TWEENS.with(|t| std::mem::take(&mut *t.borrow_mut()));
    let mut keep = Vec::new();
    for gr in list {
        if gr.base().destroyed { continue; }
        let g = gr.g();
        let Some(mut tw) = g.tween else { continue };
        let dt = if tw.unscaled { crate::engine::time::unscaled_delta_time() } else { crate::engine::time::delta_time() };
        tw.t += dt;
        let k = (tw.t / tw.dur).clamp(0.0, 1.0);
        let c = tw.from.lerp(tw.to, k);
        if tw.rgb { g.cr_color.x = c.x; g.cr_color.y = c.y; g.cr_color.z = c.z; }
        if tw.alpha { g.cr_color.w = c.w; }
        if k >= 1.0 { g.tween = None; } else { g.tween = Some(tw); keep.push(gr); }
    }
    TWEENS.with(|t| t.borrow_mut().extend(keep));
}

// ---------------------------------------------------------------- Image

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ImageType {
    #[default]
    Simple = 0,
    Sliced = 1,
    Tiled = 2,
    Filled = 3,
}

impl ImageType {
    pub fn from_i32(v: i32) -> ImageType {
        match v { 1 => ImageType::Sliced, 2 => ImageType::Tiled, 3 => ImageType::Filled, _ => ImageType::Simple }
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum FillMethod {
    Horizontal = 0,
    Vertical = 1,
    Radial90 = 2,
    Radial180 = 3,
    #[default]
    Radial360 = 4,
}

impl FillMethod {
    pub fn from_i32(v: i32) -> FillMethod {
        match v { 0 => FillMethod::Horizontal, 1 => FillMethod::Vertical, 2 => FillMethod::Radial90, 3 => FillMethod::Radial180, _ => FillMethod::Radial360 }
    }
}

/// UnityEngine.UI.Image.
#[derive(Clone)]
pub struct Image {
    pub base: Base,
    pub g: GraphicBase,
    pub sprite: Option<Gc<Sprite>>,
    pub override_sprite: Option<Gc<Sprite>>,
    pub image_type: ImageType,
    pub preserve_aspect: bool,
    pub fill_center: bool,
    pub fill_method: FillMethod,
    pub fill_amount: f32,
    pub fill_clockwise: bool,
    pub fill_origin: i32,
    pub pixels_per_unit_multiplier: f32,
}

impl Default for Image {
    fn default() -> Self {
        Image {
            base: Base::default(),
            g: GraphicBase::default(),
            sprite: None,
            override_sprite: None,
            image_type: ImageType::Simple,
            preserve_aspect: false,
            fill_center: true,
            fill_method: FillMethod::Radial360,
            fill_amount: 1.0,
            fill_clockwise: true,
            fill_origin: 0,
            pixels_per_unit_multiplier: 1.0,
        }
    }
}

impl Component for Image {
    crate::component_base!(Image, 0);
    fn awake(self: Gc<Self>) { super::rect::make_rect(&self.base.game_object()); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Image { base: fresh_base(&self.base), ..self.clone() })) }
}

fn quad(p: &mut UiPrim, a: Vec2, b: Vec2, uva: Vec2, uvb: Vec2, col: Vec4) {
    let i = p.verts.len() as u32;
    let v = |x: f32, y: f32, u: f32, w: f32| UiVert { pos: Vec3::new(x, y, 0.0), uv: [u, w], color: col, extra: [0.0; 3] };
    p.verts.push(v(a.x, a.y, uva.x, uva.y));
    p.verts.push(v(a.x, b.y, uva.x, uvb.y));
    p.verts.push(v(b.x, b.y, uvb.x, uvb.y));
    p.verts.push(v(b.x, a.y, uvb.x, uva.y));
    p.idx.extend_from_slice(&[i, i + 1, i + 2, i + 2, i + 3, i]);
}

fn quad4(p: &mut UiPrim, xy: &[Vec2; 4], uv: &[Vec2; 4], col: Vec4) {
    let i = p.verts.len() as u32;
    for k in 0..4 {
        p.verts.push(UiVert { pos: xy[k].extend(0.0), uv: uv[k].to_array(), color: col, extra: [0.0; 3] });
    }
    p.idx.extend_from_slice(&[i, i + 1, i + 2, i + 2, i + 3, i]);
}

fn lerp(a: f32, b: f32, t: f32) -> f32 { a + (b - a) * t }

impl Image {
    pub fn new(color: Vec4, sprite: Option<Gc<Sprite>>, image_type: ImageType) -> Image {
        Image { g: GraphicBase::with_color(color), sprite, image_type, ..Default::default() }
    }
    pub fn active_sprite(&self) -> Option<Gc<Sprite>> { self.override_sprite.clone().or_else(|| self.sprite.clone()) }
    /// Image.pixelsPerUnit (sprite PPU / canvas reference PPU).
    pub fn pixels_per_unit(&self) -> f32 {
        let sp = self.active_sprite().map(|s| s.pixels_per_unit).unwrap_or(100.0);
        let rf = canvas_of(&self.base.transform()).map(|c| c.reference_pixels_per_unit).unwrap_or(100.0);
        sp / rf.max(1e-4)
    }
    fn multiplied_ppu(&self) -> f32 { self.pixels_per_unit() * self.pixels_per_unit_multiplier }

    pub fn layout_sizes(&self, axis: usize) -> (f32, f32, f32) {
        let Some(s) = self.active_sprite() else { return (0.0, 0.0, -1.0) };
        let ppu = self.pixels_per_unit();
        let ms = if axis == 0 { s.min_size().x } else { s.min_size().y };
        let full = if axis == 0 { s.rect.width } else { s.rect.height };
        match self.image_type {
            ImageType::Sliced | ImageType::Tiled => (ms / ppu, ms / ppu, -1.0),
            _ => (0.0, full / ppu, -1.0),
        }
    }

    /// Image.SetNativeSize.
    pub fn set_native_size(self: &Gc<Self>) {
        let s = self.m();
        if let Some(sp) = s.active_sprite() {
            let ppu = s.pixels_per_unit();
            let t = s.base.transform();
            t.set_anchors(t.anchor_min(), t.anchor_min());
            t.set_size_delta(Vec2::new(sp.rect.width / ppu, sp.rect.height / ppu));
        }
    }

    fn drawing_dimensions(&self, rect: Rect, preserve: bool) -> Vec4 {
        let mut r = rect;
        let size = self.active_sprite().map(|s| s.rect.size()).unwrap_or(Vec2::ZERO);
        if preserve && size.length_squared() > 0.0 {
            let pivot = self.base.transform().pivot();
            let sr = size.x / size.y;
            let rr = r.width / r.height;
            if sr > rr {
                let old = r.height;
                r.height = r.width * (1.0 / sr);
                r.y += (old - r.height) * pivot.y;
            } else {
                let old = r.width;
                r.width = r.height * sr;
                r.x += (old - r.width) * pivot.x;
            }
        }
        Vec4::new(r.x, r.y, r.x + r.width, r.y + r.height)
    }

    fn adjusted_borders(&self, mut border: Vec4, adjusted: Rect) -> Vec4 {
        let orig = self.base.transform().rect();
        for a in 0..2 {
            let (os, asz) = if a == 0 { (orig.width, adjusted.width) } else { (orig.height, adjusted.height) };
            if os != 0.0 {
                let k = asz / os;
                border[a] *= k;
                border[a + 2] *= k;
            }
            let comb = border[a] + border[a + 2];
            if asz < comb && comb != 0.0 {
                let k = asz / comb;
                border[a] *= k;
                border[a + 2] *= k;
            }
        }
        border
    }

    fn color(&self) -> Vec4 { self.g.color }

    pub fn populate(&self, out: &mut Vec<UiPrim>) {
        let rect = self.base.transform().rect();
        let sp = self.active_sprite();
        let mut p = UiPrim::new(sp.as_ref().map(|s| s.texture_id()).unwrap_or(0), shader::UI);
        let col = self.color();
        match (self.image_type, &sp) {
            (_, None) | (ImageType::Simple, _) => self.gen_simple(&mut p, rect, col, self.preserve_aspect),
            (ImageType::Sliced, Some(s)) => self.gen_sliced(&mut p, rect, col, s),
            (ImageType::Tiled, Some(s)) => self.gen_tiled(&mut p, rect, col, s),
            (ImageType::Filled, Some(_)) => self.gen_filled(&mut p, rect, col),
        }
        if !p.idx.is_empty() { out.push(p); }
    }

    fn gen_simple(&self, p: &mut UiPrim, rect: Rect, col: Vec4, preserve: bool) {
        let v = self.drawing_dimensions(rect, preserve);
        let uv = self.active_sprite().map(|s| s.outer_uv()).unwrap_or(Vec4::new(0.0, 0.0, 1.0, 1.0));
        quad(p, Vec2::new(v.x, v.y), Vec2::new(v.z, v.w), Vec2::new(uv.x, uv.y), Vec2::new(uv.z, uv.w), col);
    }

    fn gen_sliced(&self, p: &mut UiPrim, rect: Rect, col: Vec4, s: &Gc<Sprite>) {
        if !s.has_border() { return self.gen_simple(p, rect, col, false); }
        let outer = s.outer_uv();
        let inner = s.inner_uv();
        let ab = self.adjusted_borders(s.border / self.multiplied_ppu(), rect);
        let vs = [
            rect.position(),
            rect.position() + Vec2::new(ab.x, ab.y),
            rect.position() + Vec2::new(rect.width - ab.z, rect.height - ab.w),
            rect.position() + rect.size(),
        ];
        let us = [Vec2::new(outer.x, outer.y), Vec2::new(inner.x, inner.y), Vec2::new(inner.z, inner.w), Vec2::new(outer.z, outer.w)];
        for x in 0..3 {
            for y in 0..3 {
                if !self.fill_center && x == 1 && y == 1 { continue; }
                quad(p, Vec2::new(vs[x].x, vs[y].y), Vec2::new(vs[x + 1].x, vs[y + 1].y), Vec2::new(us[x].x, us[y].y), Vec2::new(us[x + 1].x, us[y + 1].y), col);
            }
        }
    }

    fn gen_tiled(&self, p: &mut UiPrim, rect: Rect, col: Vec4, s: &Gc<Sprite>) {
        let outer = s.outer_uv();
        let inner = s.inner_uv();
        let ppu = self.multiplied_ppu();
        let ss = s.rect.size();
        let mut tw = (ss.x - s.border.x - s.border.z) / ppu;
        let mut th = (ss.y - s.border.y - s.border.w) / ppu;
        let b = self.adjusted_borders(s.border / ppu, rect);
        let (uvmin, uvmax) = (Vec2::new(inner.x, inner.y), Vec2::new(inner.z, inner.w));
        let (xmin, xmax, ymin, ymax) = (b.x, rect.width - b.z, b.y, rect.height - b.w);
        if tw <= 0.0 { tw = xmax - xmin; }
        if th <= 0.0 { th = ymax - ymin; }
        // Unity limits the vertex count by growing the tiles.
        let nx = ((xmax - xmin) / tw.max(1e-3)).ceil().max(1.0);
        let ny = ((ymax - ymin) / th.max(1e-3)).ceil().max(1.0);
        let max_tiles = 16000.0;
        if nx * ny > max_tiles {
            let k = (nx * ny / max_tiles).sqrt();
            tw *= k;
            th *= k;
        }
        let o = rect.position();
        if self.fill_center && tw > 0.0 && th > 0.0 {
            let mut j = ymin;
            while j < ymax {
                let mut y2 = j + th;
                let mut uv2 = uvmax;
                if y2 > ymax { uv2.y = uvmin.y + (uvmax.y - uvmin.y) * (ymax - j) / (y2 - j); y2 = ymax; }
                let mut i = xmin;
                while i < xmax {
                    let mut x2 = i + tw;
                    let mut uv3 = uv2;
                    if x2 > xmax { uv3.x = uvmin.x + (uvmax.x - uvmin.x) * (xmax - i) / (x2 - i); x2 = xmax; }
                    quad(p, o + Vec2::new(i, j), o + Vec2::new(x2, y2), uvmin, uv3, col);
                    i += tw;
                }
                j += th;
            }
        }
        if s.has_border() {
            // Left/right edges tiled vertically, bottom/top horizontally, then the corners.
            let mut j = ymin;
            while j < ymax && th > 0.0 {
                let mut y2 = j + th;
                let mut v2 = uvmax.y;
                if y2 > ymax { v2 = uvmin.y + (uvmax.y - uvmin.y) * (ymax - j) / (y2 - j); y2 = ymax; }
                quad(p, o + Vec2::new(0.0, j), o + Vec2::new(xmin, y2), Vec2::new(outer.x, uvmin.y), Vec2::new(uvmin.x, v2), col);
                quad(p, o + Vec2::new(xmax, j), o + Vec2::new(rect.width, y2), Vec2::new(uvmax.x, uvmin.y), Vec2::new(outer.z, v2), col);
                j += th;
            }
            let mut i = xmin;
            while i < xmax && tw > 0.0 {
                let mut x2 = i + tw;
                let mut u2 = uvmax.x;
                if x2 > xmax { u2 = uvmin.x + (uvmax.x - uvmin.x) * (xmax - i) / (x2 - i); x2 = xmax; }
                quad(p, o + Vec2::new(i, 0.0), o + Vec2::new(x2, ymin), Vec2::new(uvmin.x, outer.y), Vec2::new(u2, uvmin.y), col);
                quad(p, o + Vec2::new(i, ymax), o + Vec2::new(x2, rect.height), Vec2::new(uvmin.x, uvmax.y), Vec2::new(u2, outer.w), col);
                i += tw;
            }
            quad(p, o, o + Vec2::new(xmin, ymin), Vec2::new(outer.x, outer.y), Vec2::new(uvmin.x, uvmin.y), col);
            quad(p, o + Vec2::new(xmax, 0.0), o + Vec2::new(rect.width, ymin), Vec2::new(uvmax.x, outer.y), Vec2::new(outer.z, uvmin.y), col);
            quad(p, o + Vec2::new(0.0, ymax), o + Vec2::new(xmin, rect.height), Vec2::new(outer.x, uvmax.y), Vec2::new(uvmin.x, outer.w), col);
            quad(p, o + Vec2::new(xmax, ymax), o + rect.size(), Vec2::new(uvmax.x, uvmax.y), Vec2::new(outer.z, outer.w), col);
        }
    }

    fn gen_filled(&self, p: &mut UiPrim, rect: Rect, col: Vec4) {
        if self.fill_amount < 0.001 { return; }
        let mut v = self.drawing_dimensions(rect, self.preserve_aspect);
        let o = self.active_sprite().map(|s| s.outer_uv()).unwrap_or(Vec4::new(0.0, 0.0, 1.0, 1.0));
        let (mut tx0, mut ty0, mut tx1, mut ty1) = (o.x, o.y, o.z, o.w);
        let fa = self.fill_amount.clamp(0.0, 1.0);
        match self.fill_method {
            FillMethod::Horizontal => {
                let fill = (tx1 - tx0) * fa;
                if self.fill_origin == 1 { v.x = v.z - (v.z - v.x) * fa; tx0 = tx1 - fill; } else { v.z = v.x + (v.z - v.x) * fa; tx1 = tx0 + fill; }
            }
            FillMethod::Vertical => {
                let fill = (ty1 - ty0) * fa;
                if self.fill_origin == 1 { v.y = v.w - (v.w - v.y) * fa; ty0 = ty1 - fill; } else { v.w = v.y + (v.w - v.y) * fa; ty1 = ty0 + fill; }
            }
            _ => {}
        }
        let mut xy = [Vec2::new(v.x, v.y), Vec2::new(v.x, v.w), Vec2::new(v.z, v.w), Vec2::new(v.z, v.y)];
        let mut uv = [Vec2::new(tx0, ty0), Vec2::new(tx0, ty1), Vec2::new(tx1, ty1), Vec2::new(tx1, ty0)];
        match self.fill_method {
            FillMethod::Horizontal | FillMethod::Vertical => quad4(p, &xy, &uv, col),
            FillMethod::Radial90 => {
                if radial_cut(&mut xy, &mut uv, fa, self.fill_clockwise, self.fill_origin) { quad4(p, &xy, &uv, col); }
            }
            FillMethod::Radial180 => {
                for side in 0..2 {
                    let (fx0, fx1, fy0, fy1);
                    if self.fill_origin == 0 || self.fill_origin == 2 {
                        fy0 = 0.0; fy1 = 1.0;
                        if side == 0 { fx0 = 0.0; fx1 = 0.5; } else { fx0 = 0.5; fx1 = 1.0; }
                    } else {
                        fx0 = 0.0; fx1 = 1.0;
                        if side == 0 { fy0 = 0.5; fy1 = 1.0; } else { fy0 = 0.0; fy1 = 0.5; }
                    }
                    set_corners(&mut xy, &mut uv, v, (tx0, ty0, tx1, ty1), fx0, fx1, fy0, fy1);
                    let val = if self.fill_clockwise { fa * 2.0 - side as f32 } else { fa * 2.0 - (1 - side) as f32 };
                    if radial_cut(&mut xy, &mut uv, val.clamp(0.0, 1.0), self.fill_clockwise, (side + self.fill_origin + 3) % 4) { quad4(p, &xy, &uv, col); }
                }
            }
            FillMethod::Radial360 => {
                for corner in 0..4 {
                    let (fx0, fx1) = if corner < 2 { (0.0, 0.5) } else { (0.5, 1.0) };
                    let (fy0, fy1) = if corner == 0 || corner == 3 { (0.0, 0.5) } else { (0.5, 1.0) };
                    set_corners(&mut xy, &mut uv, v, (tx0, ty0, tx1, ty1), fx0, fx1, fy0, fy1);
                    let k = (corner + self.fill_origin) % 4;
                    let val = if self.fill_clockwise { fa * 4.0 - k as f32 } else { fa * 4.0 - (3 - k) as f32 };
                    if radial_cut(&mut xy, &mut uv, val.clamp(0.0, 1.0), self.fill_clockwise, (corner + 2) % 4) { quad4(p, &xy, &uv, col); }
                }
            }
        }
    }
}

#[allow(clippy::too_many_arguments)]
fn set_corners(xy: &mut [Vec2; 4], uv: &mut [Vec2; 4], v: Vec4, t: (f32, f32, f32, f32), fx0: f32, fx1: f32, fy0: f32, fy1: f32) {
    xy[0].x = lerp(v.x, v.z, fx0); xy[1].x = xy[0].x; xy[2].x = lerp(v.x, v.z, fx1); xy[3].x = xy[2].x;
    xy[0].y = lerp(v.y, v.w, fy0); xy[1].y = lerp(v.y, v.w, fy1); xy[2].y = xy[1].y; xy[3].y = xy[0].y;
    uv[0].x = lerp(t.0, t.2, fx0); uv[1].x = uv[0].x; uv[2].x = lerp(t.0, t.2, fx1); uv[3].x = uv[2].x;
    uv[0].y = lerp(t.1, t.3, fy0); uv[1].y = lerp(t.1, t.3, fy1); uv[2].y = uv[1].y; uv[3].y = uv[0].y;
}

fn radial_cut(xy: &mut [Vec2; 4], uv: &mut [Vec2; 4], fill: f32, mut invert: bool, corner: i32) -> bool {
    if fill < 0.001 { return false; }
    if corner & 1 == 1 { invert = !invert; }
    if !invert && fill > 0.999 { return true; }
    let mut angle = fill.clamp(0.0, 1.0);
    if invert { angle = 1.0 - angle; }
    angle *= 90.0f32.to_radians();
    let (c, s) = (angle.cos(), angle.sin());
    radial_cut_pts(xy, c, s, invert, corner);
    radial_cut_pts(uv, c, s, invert, corner);
    true
}

fn radial_cut_pts(xy: &mut [Vec2; 4], mut cos: f32, mut sin: f32, invert: bool, corner: i32) {
    let i0 = corner as usize;
    let i1 = ((corner + 1) % 4) as usize;
    let i2 = ((corner + 2) % 4) as usize;
    let i3 = ((corner + 3) % 4) as usize;
    if corner & 1 == 1 {
        if sin > cos {
            cos /= sin; sin = 1.0;
            if invert { xy[i1].x = lerp(xy[i0].x, xy[i2].x, cos); xy[i2].x = xy[i1].x; }
        } else if cos > sin {
            sin /= cos; cos = 1.0;
            if !invert { xy[i2].y = lerp(xy[i0].y, xy[i2].y, sin); xy[i3].y = xy[i2].y; }
        } else { cos = 1.0; sin = 1.0; }
        if !invert { xy[i3].x = lerp(xy[i0].x, xy[i2].x, cos); } else { xy[i1].y = lerp(xy[i0].y, xy[i2].y, sin); }
    } else {
        if cos > sin {
            sin /= cos; cos = 1.0;
            if !invert { xy[i1].y = lerp(xy[i0].y, xy[i2].y, sin); xy[i2].y = xy[i1].y; }
        } else if sin > cos {
            cos /= sin; sin = 1.0;
            if invert { xy[i2].x = lerp(xy[i0].x, xy[i2].x, cos); xy[i3].x = xy[i2].x; }
        } else { cos = 1.0; sin = 1.0; }
        if invert { xy[i3].y = lerp(xy[i0].y, xy[i2].y, sin); } else { xy[i1].x = lerp(xy[i0].x, xy[i2].x, cos); }
    }
}

// ---------------------------------------------------------------- RawImage

/// UnityEngine.UI.RawImage.
#[derive(Clone)]
pub struct RawImage {
    pub base: Base,
    pub g: GraphicBase,
    pub texture: Option<Gc<Texture>>,
    pub uv_rect: Rect,
}

impl Default for RawImage {
    fn default() -> Self { RawImage { base: Base::default(), g: GraphicBase::default(), texture: None, uv_rect: Rect::new(0.0, 0.0, 1.0, 1.0) } }
}

impl Component for RawImage {
    crate::component_base!(RawImage, 0);
    fn awake(self: Gc<Self>) { super::rect::make_rect(&self.base.game_object()); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(RawImage { base: fresh_base(&self.base), ..self.clone() })) }
}

impl RawImage {
    pub fn populate(&self, out: &mut Vec<UiPrim>) {
        let r = self.base.transform().rect();
        let mut p = UiPrim::new(self.texture.as_ref().map(|t| t.m().gpu_id()).unwrap_or(0), shader::UI);
        let u = self.uv_rect;
        quad(&mut p, r.min(), r.max(), u.min(), u.max(), self.g.color);
        out.push(p);
    }
}

// ---------------------------------------------------------------- built-in sprites

/// Unity's built-in UI sprites (unity_builtin_extra), drawn procedurally since they are not in the
/// export: 10901 Checkmark, 10905 UISprite, 10907 Background, 10911 InputFieldBackground, 10913 Knob,
/// 10915 DropdownArrow, 10917 UIMask. Textures are bottom-up (Unity UV convention).
pub fn builtin_sprite(file_id: i64) -> Option<Gc<Sprite>> {
    thread_local! { static CACHE: RefCell<HashMap<i64, Gc<Sprite>>> = RefCell::new(HashMap::new()); }
    if let Some(s) = CACHE.with(|c| c.borrow().get(&file_id).cloned()) { return Some(s); }
    let (name, w, h, border, f): (&str, u32, u32, f32, Box<dyn Fn(f32, f32) -> [u8; 4]>) = match file_id {
        // Rounded rect, light grey rim (UISprite: button/dropdown base).
        10905 => ("UISprite", 32, 32, 10.0, Box::new(|x, y| rounded(x, y, 32.0, 32.0, 4.0, Some(0.85)))),
        10907 => ("Background", 32, 32, 10.0, Box::new(|x, y| rounded(x, y, 32.0, 32.0, 4.0, None))),
        10911 => ("InputFieldBackground", 32, 32, 10.0, Box::new(|x, y| rounded(x, y, 32.0, 32.0, 3.0, Some(0.7)))),
        10917 => ("UIMask", 32, 32, 10.0, Box::new(|x, y| rounded(x, y, 32.0, 32.0, 4.0, None))),
        10913 => ("Knob", 32, 32, 0.0, Box::new(|x, y| {
            let d = ((x - 16.0).powi(2) + (y - 16.0).powi(2)).sqrt();
            let a = (15.5 - d).clamp(0.0, 1.0);
            [255, 255, 255, (a * 255.0) as u8]
        })),
        10901 => ("Checkmark", 64, 64, 0.0, Box::new(|x, y| {
            // Two strokes: (14,34)-(26,20) and (26,20)-(52,48), 7 px thick.
            let seg = |ax: f32, ay: f32, bx: f32, by: f32| {
                let (dx, dy) = (bx - ax, by - ay);
                let t = (((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)).clamp(0.0, 1.0);
                ((x - ax - t * dx).powi(2) + (y - ay - t * dy).powi(2)).sqrt()
            };
            let d = seg(12.0, 34.0, 26.0, 18.0).min(seg(26.0, 18.0, 52.0, 48.0));
            let a = (4.0 - d).clamp(0.0, 1.0);
            [50, 50, 50, (a * 255.0) as u8]
        })),
        10915 => ("DropdownArrow", 64, 64, 0.0, Box::new(|x, y| {
            // Downward triangle.
            let inside = y > 20.0 && y < 44.0 && (x - 32.0).abs() < (y - 20.0) * 0.9;
            [50, 50, 50, if inside { 255 } else { 0 }]
        })),
        _ => return None,
    };
    let mut px = vec![0u8; (w * h * 4) as usize];
    for y in 0..h {
        for x in 0..w {
            let c = f(x as f32 + 0.5, y as f32 + 0.5);
            let o = ((y * w + x) * 4) as usize;
            px[o..o + 4].copy_from_slice(&c);
        }
    }
    let tex = Texture::from_rgba(name, w, h, &px, false, true);
    let s = Sprite::new(name, tex, Rect::new(0.0, 0.0, w as f32, h as f32), Vec4::splat(border), 100.0);
    CACHE.with(|c| c.borrow_mut().insert(file_id, s.clone()));
    Some(s)
}

/// A white rounded rectangle (optional grey rim) for the built-in sprites.
fn rounded(x: f32, y: f32, w: f32, h: f32, r: f32, rim: Option<f32>) -> [u8; 4] {
    let qx = (x - w * 0.5).abs() - (w * 0.5 - r);
    let qy = (y - h * 0.5).abs() - (h * 0.5 - r);
    let d = Vec2::new(qx.max(0.0), qy.max(0.0)).length() + qx.max(qy).min(0.0) - r;
    let a = (0.5 - d).clamp(0.0, 1.0);
    let c = match rim { Some(g) if d > -1.5 => (g * 255.0) as u8, _ => 255 };
    [c, c, c, (a * 255.0) as u8]
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::engine::add_component;

    fn img(w: f32, h: f32, im: Image) -> Gc<Image> {
        let go = GameObject::new("img");
        let t = super::super::rect::make_rect(&go);
        t.set_size_delta(Vec2::new(w, h));
        add_component(&go, im)
    }

    #[test]
    fn sliced_nine_quads_with_borders() {
        let sp = builtin_sprite(10905).unwrap();
        let i = img(200.0, 40.0, Image::new(Vec4::ONE, Some(sp), ImageType::Sliced));
        let mut out = Vec::new();
        i.populate(&mut out);
        assert_eq!(out.len(), 1);
        assert_eq!(out[0].verts.len(), 9 * 4);
        let xs: Vec<f32> = out[0].verts.iter().map(|v| v.pos.x).collect();
        assert!(xs.contains(&-100.0) && xs.contains(&-90.0) && xs.contains(&90.0) && xs.contains(&100.0));
    }

    #[test]
    fn filled_horizontal_and_radial() {
        let sp = builtin_sprite(10907).unwrap();
        let mut im = Image::new(Vec4::ONE, Some(sp.clone()), ImageType::Filled);
        im.fill_method = FillMethod::Horizontal;
        im.fill_amount = 0.25;
        let i = img(100.0, 10.0, im);
        let mut out = Vec::new();
        i.populate(&mut out);
        let xmax = out[0].verts.iter().map(|v| v.pos.x).fold(f32::MIN, f32::max);
        assert_eq!(xmax, -25.0);
        let mut im = Image::new(Vec4::ONE, Some(sp), ImageType::Filled);
        im.fill_amount = 0.5;
        let i = img(100.0, 100.0, im);
        let mut out = Vec::new();
        i.populate(&mut out);
        assert!(out[0].verts.len() >= 8);
    }

    #[test]
    fn preserve_aspect() {
        let sp = builtin_sprite(10901).unwrap();
        let mut im = Image::new(Vec4::ONE, Some(sp), ImageType::Simple);
        im.preserve_aspect = true;
        let i = img(100.0, 50.0, im);
        let mut out = Vec::new();
        i.populate(&mut out);
        let xs: Vec<f32> = out[0].verts.iter().map(|v| v.pos.x).collect();
        assert_eq!(xs.iter().cloned().fold(f32::MAX, f32::min), -25.0);
    }
}
