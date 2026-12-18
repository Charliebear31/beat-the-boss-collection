//! UnityEngine.RenderSettings of the active scene: read from the scene's RenderSettings object by the
//! loader (assets::SceneSettings), changed here by scripts. Fog and ambient go to the shader globals
//! (assets::set_scene_settings); the sun is builtin::set_render_settings_sun.
//! PORT: ambient Trilight colours are kept but the globals' ambient is the sky colour (as at load); the
//! skybox material is not drawn by the engine (the game draws its sky with its own meshes).

use super::assets::{self, SceneSettings};
use super::builtin::{self, Light};
use super::gc::Gc;
use super::render::Material;
use glam::Vec4;
use std::cell::RefCell;

fn edit(f: impl FnOnce(&mut SceneSettings)) {
    let mut st = assets::scene_settings();
    f(&mut st);
    assets::set_scene_settings(st);
}

pub fn fog() -> bool { assets::scene_settings().fog }
pub fn set_fog(v: bool) { edit(|s| s.fog = v) }
pub fn fog_color() -> Vec4 { assets::scene_settings().fog_color }
pub fn set_fog_color(c: Vec4) { edit(|s| s.fog_color = c) }
/// FogMode: 1 Linear, 2 Exponential, 3 ExponentialSquared.
pub fn fog_mode() -> i32 { assets::scene_settings().fog_mode }
pub fn set_fog_mode(m: i32) { edit(|s| s.fog_mode = m) }
pub fn fog_density() -> f32 { assets::scene_settings().fog_density }
pub fn set_fog_density(d: f32) { edit(|s| s.fog_density = d) }
pub fn fog_start_distance() -> f32 { assets::scene_settings().fog_start }
pub fn set_fog_start_distance(d: f32) { edit(|s| s.fog_start = d) }
pub fn fog_end_distance() -> f32 { assets::scene_settings().fog_end }
pub fn set_fog_end_distance(d: f32) { edit(|s| s.fog_end = d) }
/// AmbientMode: 0 Skybox, 1 Trilight, 3 Flat.
pub fn ambient_mode() -> i32 { assets::scene_settings().ambient_mode }
pub fn set_ambient_mode(m: i32) { edit(|s| s.ambient_mode = m) }
/// `ambientLight` / `ambientSkyColor` (the same in Unity).
pub fn ambient_light() -> Vec4 { assets::scene_settings().ambient_sky }
pub fn set_ambient_light(c: Vec4) { edit(|s| s.ambient_sky = c) }
pub fn ambient_sky_color() -> Vec4 { ambient_light() }
pub fn set_ambient_sky_color(c: Vec4) { set_ambient_light(c) }
pub fn ambient_equator_color() -> Vec4 { assets::scene_settings().ambient_equator }
pub fn set_ambient_equator_color(c: Vec4) { edit(|s| s.ambient_equator = c) }
pub fn ambient_ground_color() -> Vec4 { assets::scene_settings().ambient_ground }
pub fn set_ambient_ground_color(c: Vec4) { edit(|s| s.ambient_ground = c) }
pub fn ambient_intensity() -> f32 { assets::scene_settings().ambient_intensity }
pub fn set_ambient_intensity(v: f32) { edit(|s| s.ambient_intensity = v) }
pub fn reflection_intensity() -> f32 { assets::scene_settings().reflection_intensity }
pub fn set_reflection_intensity(v: f32) { edit(|s| s.reflection_intensity = v) }

thread_local! {
    /// A skybox material a script assigned (overrides the scene's).
    static SKYBOX: RefCell<Option<Option<Gc<Material>>>> = const { RefCell::new(None) };
    static SUN: RefCell<Option<Option<Gc<Light>>>> = const { RefCell::new(None) };
}

/// `RenderSettings.skybox` (the scene's skybox material, one shared instance, so SetFloat("_Rotation")
/// sticks like Unity).
pub fn skybox() -> Option<Gc<Material>> {
    if let Some(m) = SKYBOX.with(|s| s.borrow().clone()) { return m; }
    assets::scene_settings().skybox.and_then(assets::material)
}
pub fn set_skybox(m: Option<Gc<Material>>) { SKYBOX.with(|s| *s.borrow_mut() = Some(m)) }
/// `RenderSettings.sun` (set by script; else the one the scene names).
pub fn sun() -> Option<Gc<Light>> {
    match SUN.with(|s| s.borrow().clone()) {
        Some(l) => l,
        None => builtin::render_settings_sun(),
    }
}
pub fn set_sun(l: Option<Gc<Light>>) {
    builtin::set_render_settings_sun(l.as_ref());
    SUN.with(|s| *s.borrow_mut() = Some(l));
}
/// Called by the loader on a single scene load: script overrides end with the scene.
pub fn reset_overrides() {
    SKYBOX.with(|s| *s.borrow_mut() = None);
    SUN.with(|s| *s.borrow_mut() = None);
}
