//! Mask and RectMask2D. Both clip their children to the screen-space bounding rectangle of their
//! RectTransform (draw.rs passes the rect to the UI shaders, raycasts use the same test). Unity's Mask
//! uses the stencil with the mask graphic's shape; every Mask in the game sits on a rectangular
//! ScrollRect viewport / dropdown template, so the rectangle is the same picture.

use super::canvas::fresh_base;
use super::rect::{Rect, RectTransformExt};
use crate::engine::gc::Gc;
use crate::engine::scene::{Base, Component, Transform};
use glam::{Vec2, Vec4};

#[derive(Clone)]
pub struct Mask {
    pub base: Base,
    pub show_mask_graphic: bool,
}

impl Default for Mask {
    fn default() -> Self { Mask { base: Base::default(), show_mask_graphic: true } }
}

impl Component for Mask {
    crate::component_base!(Mask, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Mask { base: fresh_base(&self.base), ..self.clone() })) }
}

#[derive(Clone)]
pub struct RectMask2D {
    pub base: Base,
    /// Left, bottom, right, top.
    pub padding: Vec4,
    pub softness: Vec2,
}

impl Default for RectMask2D {
    fn default() -> Self { RectMask2D { base: Base::default(), padding: Vec4::ZERO, softness: Vec2::ZERO } }
}

impl Component for RectMask2D {
    crate::component_base!(RectMask2D, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(RectMask2D { base: fresh_base(&self.base), ..self.clone() })) }
}

fn world_rect(t: &Gc<Transform>) -> Rect {
    let c = t.get_world_corners();
    let mut lo = Vec2::splat(f32::MAX);
    let mut hi = Vec2::splat(f32::MIN);
    for p in c { lo = lo.min(p.truncate()); hi = hi.max(p.truncate()); }
    Rect::min_max(lo, hi)
}

/// Whether a screen point passes every Mask / RectMask2D above `t` (raycasts into scrolled content).
pub fn point_visible(t: &Gc<Transform>, p: Vec2) -> bool {
    let mut cur = t.parent();
    while let Some(tr) = cur {
        let go = tr.game_object();
        if go.get_component::<Mask>().map(|m| m.base.enabled).unwrap_or(false) && !world_rect(&tr).contains(p) { return false; }
        if let Some(m) = go.get_component::<RectMask2D>() {
            if m.base.enabled {
                let r = world_rect(&tr);
                let r = Rect::new(r.x + m.padding.x, r.y + m.padding.y, r.width - m.padding.x - m.padding.z, r.height - m.padding.y - m.padding.w);
                if !r.contains(p) { return false; }
            }
        }
        cur = tr.parent();
    }
    true
}
