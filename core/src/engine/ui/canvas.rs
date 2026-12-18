//! Canvas, CanvasScaler, CanvasGroup, GraphicRaycaster.

use super::rect::{absorb_tree, make_rect, refresh_tree, sync_tree};
use crate::engine::gc::{Gc, WeakGc};
use crate::engine::render::{screen_size, Camera};
use crate::engine::scene::{Base, Component, GameObject, Remap, Transform};
use glam::{Quat, Vec2, Vec3};

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum RenderMode {
    #[default]
    ScreenSpaceOverlay = 0,
    ScreenSpaceCamera = 1,
    WorldSpace = 2,
}

impl RenderMode {
    pub fn from_i32(v: i32) -> RenderMode {
        match v { 1 => RenderMode::ScreenSpaceCamera, 2 => RenderMode::WorldSpace, _ => RenderMode::ScreenSpaceOverlay }
    }
}

/// UnityEngine.Canvas. Screen Space - Camera canvases are laid out like overlay canvases (screen
/// pixels) and drawn right after their camera, without depth against the 3D scene.
#[derive(Clone)]
pub struct Canvas {
    pub base: Base,
    pub render_mode: RenderMode,
    pub sorting_order: i32,
    pub override_sorting: bool,
    pub plane_distance: f32,
    pub world_camera: Option<WeakGc<Camera>>,
    pub scale_factor: f32,
    pub reference_pixels_per_unit: f32,
    pub pixel_perfect: bool,
}

impl Default for Canvas {
    fn default() -> Self {
        Canvas {
            base: Base::default(),
            render_mode: RenderMode::ScreenSpaceOverlay,
            sorting_order: 0,
            override_sorting: false,
            plane_distance: 100.0,
            world_camera: None,
            scale_factor: 1.0,
            reference_pixels_per_unit: 100.0,
            pixel_perfect: false,
        }
    }
}

impl Component for Canvas {
    crate::component_base!(Canvas, 0);
    fn awake(self: Gc<Self>) { make_rect(&self.base.game_object()); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(Canvas { base: fresh_base(&self.base), ..self.clone() })) }
}

/// A Base for an Instantiate copy (same enabled flag, nothing run yet).
pub(crate) fn fresh_base(b: &Base) -> Base { Base { enabled: b.enabled, ..Base::default() } }

impl Canvas {
    /// The canvas at the top of this canvas's hierarchy (Canvas.rootCanvas).
    pub fn root_canvas(self: &Gc<Self>) -> Gc<Canvas> {
        let mut cur = self.clone();
        let mut t = self.base.transform().parent();
        while let Some(p) = t {
            if let Some(c) = p.game_object().get_component::<Canvas>() {
                if c.base.enabled { cur = c; }
            }
            t = p.parent();
        }
        cur
    }
    pub fn is_root_canvas(self: &Gc<Self>) -> bool { Gc::ptr_eq(&self.root_canvas(), self) }
    /// The sorting order this canvas draws with (nested canvases inherit unless overrideSorting).
    pub fn effective_sorting_order(self: &Gc<Self>) -> i32 {
        if self.is_root_canvas() || self.override_sorting { self.sorting_order } else { self.root_canvas().sorting_order }
    }
    pub fn camera(&self) -> Option<Gc<Camera>> { self.world_camera.as_ref().and_then(|c| c.upgrade()) }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ScaleMode {
    #[default]
    ConstantPixelSize = 0,
    ScaleWithScreenSize = 1,
    ConstantPhysicalSize = 2,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum ScreenMatchMode {
    #[default]
    MatchWidthOrHeight = 0,
    Expand = 1,
    Shrink = 2,
}

/// UnityEngine.UI.CanvasScaler. The game's canvases (exported scenes): Canvas and DialogCanvas use
/// ScaleWithScreenSize 800x600 Expand; LowResCanvas and InvCanvas ConstantPixelSize 1; the Loading Screen
/// ScaleWithScreenSize 640x480 MatchWidthOrHeight 1.
#[derive(Clone)]
pub struct CanvasScaler {
    pub base: Base,
    pub ui_scale_mode: ScaleMode,
    pub scale_factor: f32,
    pub reference_resolution: Vec2,
    pub screen_match_mode: ScreenMatchMode,
    pub match_width_or_height: f32,
    pub reference_pixels_per_unit: f32,
    pub dynamic_pixels_per_unit: f32,
}

impl Default for CanvasScaler {
    fn default() -> Self {
        CanvasScaler {
            base: Base::default(),
            ui_scale_mode: ScaleMode::ConstantPixelSize,
            scale_factor: 1.0,
            reference_resolution: Vec2::new(800.0, 600.0),
            screen_match_mode: ScreenMatchMode::MatchWidthOrHeight,
            match_width_or_height: 0.0,
            reference_pixels_per_unit: 100.0,
            dynamic_pixels_per_unit: 1.0,
        }
    }
}

impl Component for CanvasScaler {
    crate::component_base!(CanvasScaler, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(CanvasScaler { base: fresh_base(&self.base), ..self.clone() })) }
}

impl CanvasScaler {
    /// The game's main canvas setup (Canvas / DialogCanvas in every scene).
    pub fn game_default() -> CanvasScaler {
        CanvasScaler {
            ui_scale_mode: ScaleMode::ScaleWithScreenSize,
            reference_resolution: Vec2::new(800.0, 600.0),
            screen_match_mode: ScreenMatchMode::Expand,
            ..Default::default()
        }
    }
    /// CanvasScaler.HandleScaleWithScreenSize / HandleConstantPixelSize.
    pub fn compute_scale(&self, screen: Vec2) -> f32 {
        match self.ui_scale_mode {
            ScaleMode::ConstantPixelSize => self.scale_factor,
            ScaleMode::ConstantPhysicalSize => 1.0,
            ScaleMode::ScaleWithScreenSize => {
                let r = self.reference_resolution;
                match self.screen_match_mode {
                    ScreenMatchMode::MatchWidthOrHeight => {
                        let lw = (screen.x / r.x).log2();
                        let lh = (screen.y / r.y).log2();
                        let l = lw + (lh - lw) * self.match_width_or_height;
                        2f32.powf(l)
                    }
                    ScreenMatchMode::Expand => (screen.x / r.x).min(screen.y / r.y),
                    ScreenMatchMode::Shrink => (screen.x / r.x).max(screen.y / r.y),
                }
            }
        }
    }
}

/// UnityEngine.CanvasGroup.
#[derive(Clone)]
pub struct CanvasGroup {
    pub base: Base,
    pub alpha: f32,
    pub interactable: bool,
    pub blocks_raycasts: bool,
    pub ignore_parent_groups: bool,
}

impl Default for CanvasGroup {
    fn default() -> Self { CanvasGroup { base: Base::default(), alpha: 1.0, interactable: true, blocks_raycasts: true, ignore_parent_groups: false } }
}

impl Component for CanvasGroup {
    crate::component_base!(CanvasGroup, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(CanvasGroup { base: fresh_base(&self.base), ..self.clone() })) }
}

/// What the CanvasGroups above (and on) `go` allow: (interactable, blocksRaycasts).
pub fn group_allows(go: &Gc<GameObject>) -> (bool, bool) {
    let mut inter = true;
    let mut blocks = true;
    let mut t = Some(go.transform.clone());
    while let Some(tr) = t {
        let g = tr.game_object();
        let mut stop = false;
        for cg in g.get_components::<CanvasGroup>() {
            if !cg.base.enabled { continue; }
            inter &= cg.interactable;
            blocks &= cg.blocks_raycasts;
            stop |= cg.ignore_parent_groups;
        }
        if stop { break; }
        t = tr.parent();
    }
    (inter, blocks)
}

/// UnityEngine.UI.GraphicRaycaster (per canvas; raycasts are done by events.rs over all canvases).
#[derive(Clone)]
pub struct GraphicRaycaster {
    pub base: Base,
    pub ignore_reversed_graphics: bool,
}

impl Default for GraphicRaycaster {
    fn default() -> Self { GraphicRaycaster { base: Base::default(), ignore_reversed_graphics: true } }
}

impl Component for GraphicRaycaster {
    crate::component_base!(GraphicRaycaster, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(GraphicRaycaster { base: fresh_base(&self.base), ..self.clone() })) }
    fn remap(&mut self, _map: &Remap) {}
}

/// Every active root canvas, in draw order (sorting order, then creation order).
pub fn root_canvases() -> Vec<Gc<Canvas>> {
    let mut v: Vec<Gc<Canvas>> = crate::engine::scene::find_objects_of_type::<Canvas>()
        .into_iter()
        .filter(|c| c.base.enabled && c.is_root_canvas())
        .collect();
    v.sort_by_key(|c| c.sorting_order);
    v
}

/// The canvas a UI object is drawn by (nearest enabled Canvas up the hierarchy).
pub fn canvas_of(t: &Gc<Transform>) -> Option<Gc<Canvas>> {
    let mut cur = Some(t.clone());
    while let Some(tr) = cur {
        if let Some(c) = tr.game_object().get_component::<Canvas>() {
            if c.base.enabled { return Some(c); }
        }
        cur = tr.parent();
    }
    None
}

/// Size, position and scale of every screen-space root canvas from the screen and its CanvasScaler.
pub fn update_canvases() {
    let (w, h) = screen_size();
    let screen = Vec2::new(w as f32, h as f32);
    for c in root_canvases() {
        let go = c.base.game_object();
        let mut cm = c.clone();
        if let Some(s) = go.get_component::<CanvasScaler>() {
            if s.base.enabled {
                cm.scale_factor = s.compute_scale(screen);
                cm.reference_pixels_per_unit = s.reference_pixels_per_unit;
            }
        }
        if c.render_mode == RenderMode::WorldSpace {
            refresh_tree(&go.transform);
            continue;
        }
        let s = c.scale_factor.max(1e-4);
        let mut t = make_rect(&go);
        for ch in t.children.clone() { if ch.rect.is_some() { absorb_tree(&ch); } }
        {
            let r = t.rect.as_mut().unwrap();
            r.anchor_min = Vec2::ZERO;
            r.anchor_max = Vec2::ZERO;
            r.pivot = Vec2::splat(0.5);
            r.size_delta = screen / s;
        }
        t.local_position = Vec3::new(screen.x * 0.5, screen.y * 0.5, 0.0);
        t.local_rotation = Quat::IDENTITY;
        t.local_scale = Vec3::new(s, s, s);
        for ch in t.children.clone() { if ch.rect.is_some() { sync_tree(&ch); } }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn scaler_modes() {
        let s = CanvasScaler::game_default();
        assert_eq!(s.compute_scale(Vec2::new(1280.0, 720.0)), 1.2);
        assert_eq!(s.compute_scale(Vec2::new(1920.0, 1080.0)), 1.8);
        let l = CanvasScaler {
            ui_scale_mode: ScaleMode::ScaleWithScreenSize,
            reference_resolution: Vec2::new(640.0, 480.0),
            match_width_or_height: 1.0,
            ..Default::default()
        };
        assert!((l.compute_scale(Vec2::new(1280.0, 720.0)) - 1.5).abs() < 1e-5);
        assert_eq!(CanvasScaler::default().compute_scale(Vec2::new(1280.0, 720.0)), 1.0);
    }
}
