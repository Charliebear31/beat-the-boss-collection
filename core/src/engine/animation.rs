//! UnityEngine AnimationCurve, AnimationClip, Animator (+ RuntimeAnimatorController data) and the legacy
//! Animation component.
//!
//! What the game uses (survey 2026-11-21, juice/work/export + juice/work/src):
//! - 67 Animator components in scenes/prefabs, **all with m_Controller: {fileID: 0}** (no controller), so in
//!   Unity they never animate anything. 15 Avatar assets, all generic (m_HumanBoneIndex all -1); no humanoid.
//! - No .controller, .anim or AnimationClip asset in the export; no legacy Animation component.
//! - No game script touches Animator/Animation (no SetFloat/SetBool/Play/CrossFade on an Animator).
//! - No Stuff/*.glb has animations or morph targets.
//! So nothing in the shipped game plays a clip. This module still implements the generic subset (curves,
//! clips, states, transitions with conditions and exit time, cross-fades, 1D blend trees, override layers,
//! legacy Animation) so a converter or glTF file that does bring clips has a place to go; it is unit-tested
//! against hand values but has no game content to be compared with.
//!
//! Update order: `update_all()` runs after Update and coroutines, before LateUpdate (Unity's animation pass).

use super::gc::Gc;
use super::scene::{Base, Component, Transform};
use glam::{Quat, Vec3, Vec4};

// ---------------------------------------------------------------- AnimationCurve

// One curve type for the whole engine (engine/curves.rs); kept here as re-exports so existing paths work.
pub use super::curves::{hermite, AnimationCurve, Keyframe, WrapMode};

// ---------------------------------------------------------------- AnimationClip

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Channel {
    PosX, PosY, PosZ,
    RotX, RotY, RotZ, RotW,
    /// Euler curves (m_EulerCurves / localEulerAnglesRaw), degrees, applied as Quaternion.Euler.
    EulerX, EulerY, EulerZ,
    ScaleX, ScaleY, ScaleZ,
}

#[derive(Clone, Debug)]
pub struct TransformCurve {
    /// Hierarchy path relative to the animated root ("" = the root itself), like Unity's binding path.
    pub path: String,
    pub channel: Channel,
    pub curve: AnimationCurve,
}

/// A float binding on a component (material property, enabled, script field...). The sampled value is
/// handed to the Animator's `float_sink` callback (if any); nothing is written by the engine itself.
#[derive(Clone, Debug)]
pub struct FloatCurve {
    pub path: String,
    pub type_name: String,
    pub attribute: String,
    pub curve: AnimationCurve,
}

#[derive(Clone, Debug, Default)]
pub struct AnimationClip {
    pub name: String,
    pub length: f32,
    pub frame_rate: f32,
    pub wrap_mode: WrapMode,
    /// AnimationClipSettings.loopTime.
    pub loop_time: bool,
    pub legacy: bool,
    pub transforms: Vec<TransformCurve>,
    pub floats: Vec<FloatCurve>,
}

impl AnimationClip {
    pub fn new(name: &str) -> Self { AnimationClip { name: name.into(), frame_rate: 60.0, ..Default::default() } }
    pub fn add_curve(&mut self, path: &str, channel: Channel, curve: AnimationCurve) {
        if let Some(k) = curve.keys.last() { self.length = self.length.max(k.time); }
        self.transforms.push(TransformCurve { path: path.into(), channel, curve });
    }
    pub fn add_float_curve(&mut self, path: &str, type_name: &str, attribute: &str, curve: AnimationCurve) {
        if let Some(k) = curve.keys.last() { self.length = self.length.max(k.time); }
        self.floats.push(FloatCurve { path: path.into(), type_name: type_name.into(), attribute: attribute.into(), curve });
    }
    /// Clip-local time for a playing time `t` in seconds (loop or clamp).
    pub fn wrap_time(&self, t: f32) -> f32 {
        if self.length <= 0.0 { return 0.0; }
        let looped = self.loop_time || matches!(self.wrap_mode, WrapMode::Loop);
        if looped { t.rem_euclid(self.length) } else if matches!(self.wrap_mode, WrapMode::PingPong) {
            let x = t.rem_euclid(2.0 * self.length);
            if x > self.length { 2.0 * self.length - x } else { x }
        } else { t.clamp(0.0, self.length) }
    }
    /// Sampled local TRS of one path, starting from `default` (Unity's write-defaults for channels the clip
    /// does not animate). Returns which parts were animated (bits: 1 pos, 2 rot, 4 scale).
    pub fn sample_path(&self, path: &str, t: f32, default: &Trs) -> (Trs, u32) {
        let mut o = *default;
        let mut q = Vec4::new(default.rot.x, default.rot.y, default.rot.z, default.rot.w);
        let mut e: Option<Vec3> = None;
        let mut bits = 0u32;
        for c in self.transforms.iter().filter(|c| c.path == path) {
            let v = c.curve.evaluate(t);
            match c.channel {
                Channel::PosX => { o.pos.x = v; bits |= 1 }
                Channel::PosY => { o.pos.y = v; bits |= 1 }
                Channel::PosZ => { o.pos.z = v; bits |= 1 }
                Channel::RotX => { q.x = v; bits |= 2 }
                Channel::RotY => { q.y = v; bits |= 2 }
                Channel::RotZ => { q.z = v; bits |= 2 }
                Channel::RotW => { q.w = v; bits |= 2 }
                Channel::EulerX => { e.get_or_insert(super::umath3::euler_angles(default.rot)).x = v; bits |= 2 }
                Channel::EulerY => { e.get_or_insert(super::umath3::euler_angles(default.rot)).y = v; bits |= 2 }
                Channel::EulerZ => { e.get_or_insert(super::umath3::euler_angles(default.rot)).z = v; bits |= 2 }
                Channel::ScaleX => { o.scale.x = v; bits |= 4 }
                Channel::ScaleY => { o.scale.y = v; bits |= 4 }
                Channel::ScaleZ => { o.scale.z = v; bits |= 4 }
            }
        }
        if let Some(e) = e {
            o.rot = super::umath3::euler(e);
        } else if bits & 2 != 0 {
            // Quaternion curves are sampled per component and normalised.
            let l = q.length();
            o.rot = if l > 1e-12 { Quat::from_xyzw(q.x / l, q.y / l, q.z / l, q.w / l) } else { Quat::IDENTITY };
        }
        (o, bits)
    }
    pub fn paths(&self) -> Vec<String> {
        let mut v: Vec<String> = Vec::new();
        for c in &self.transforms { if !v.contains(&c.path) { v.push(c.path.clone()) } }
        v
    }
}

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Trs {
    pub pos: Vec3,
    pub rot: Quat,
    pub scale: Vec3,
}
impl Default for Trs {
    fn default() -> Self { Trs { pos: Vec3::ZERO, rot: Quat::IDENTITY, scale: Vec3::ONE } }
}

/// The transform at `path` under `root` ("" = root itself).
pub fn find_path(root: &Gc<Transform>, path: &str) -> Option<Gc<Transform>> {
    if path.is_empty() { Some(root.clone()) } else { root.find(path) }
}

// ---------------------------------------------------------------- pose blending

/// Bindings of a set of clips onto one hierarchy, with the defaults captured at bind time.
#[derive(Default)]
pub struct Bindings {
    pub paths: Vec<String>,
    pub targets: Vec<Option<Gc<Transform>>>,
    pub defaults: Vec<Trs>,
}

impl Bindings {
    pub fn bind(root: &Gc<Transform>, clips: &[Gc<AnimationClip>]) -> Bindings {
        let mut b = Bindings::default();
        for c in clips {
            for p in c.paths() {
                if b.paths.contains(&p) { continue; }
                let t = find_path(root, &p);
                b.defaults.push(t.as_ref().map(|t| Trs { pos: t.local_position, rot: t.local_rotation, scale: t.local_scale }).unwrap_or_default());
                b.targets.push(t);
                b.paths.push(p);
            }
        }
        b
    }
}

/// Weighted accumulation of TRS per binding.
#[derive(Clone)]
pub struct Pose {
    pub pos: Vec<Vec3>,
    pub rot: Vec<Vec4>,
    pub scale: Vec<Vec3>,
    pub w: Vec<f32>,
}

impl Pose {
    pub fn new(n: usize) -> Pose { Pose { pos: vec![Vec3::ZERO; n], rot: vec![Vec4::ZERO; n], scale: vec![Vec3::ZERO; n], w: vec![0.0; n] } }
    /// Adds `clip` at clip time `t` with `weight`.
    pub fn add_clip(&mut self, b: &Bindings, clip: &AnimationClip, t: f32, weight: f32) {
        if weight <= 0.0 { return; }
        for (i, p) in b.paths.iter().enumerate() {
            let (s, _) = clip.sample_path(p, t, &b.defaults[i]);
            self.add(i, &s, weight);
        }
    }
    pub fn add(&mut self, i: usize, s: &Trs, weight: f32) {
        let mut q = Vec4::new(s.rot.x, s.rot.y, s.rot.z, s.rot.w);
        if self.w[i] > 0.0 && self.rot[i].dot(q) < 0.0 { q = -q; }
        self.pos[i] += s.pos * weight;
        self.rot[i] += q * weight;
        self.scale[i] += s.scale * weight;
        self.w[i] += weight;
    }
    pub fn get(&self, i: usize, default: &Trs) -> Trs {
        let w = self.w[i];
        if w <= 0.0 { return *default; }
        let q = self.rot[i] / w;
        let l = q.length();
        Trs {
            pos: self.pos[i] / w,
            rot: if l > 1e-12 { Quat::from_xyzw(q.x / l, q.y / l, q.z / l, q.w / l) } else { default.rot },
            scale: self.scale[i] / w,
        }
    }
    /// Normalised result of this pose blended over `base` by `weight` (Override layer).
    pub fn over(&self, base: &[Trs], defaults: &[Trs], weight: f32) -> Vec<Trs> {
        base.iter()
            .enumerate()
            .map(|(i, b)| {
                if self.w[i] <= 0.0 { return *b; }
                let s = self.get(i, &defaults[i]);
                Trs { pos: b.pos.lerp(s.pos, weight), rot: b.rot.slerp(s.rot, weight), scale: b.scale.lerp(s.scale, weight) }
            })
            .collect()
    }
}

pub fn apply_pose(b: &Bindings, pose: &[Trs]) {
    for (i, t) in b.targets.iter().enumerate() {
        if let Some(t) = t {
            let mut t = t.clone();
            t.local_position = pose[i].pos;
            t.local_rotation = pose[i].rot;
            t.local_scale = pose[i].scale;
        }
    }
}

// ---------------------------------------------------------------- AnimatorController

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum ParamKind { Float, Int, Bool, Trigger }

#[derive(Clone, Debug)]
pub struct AnimatorControllerParameter {
    pub name: String,
    pub kind: ParamKind,
    pub default_float: f32,
    pub default_int: i32,
    pub default_bool: bool,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum ConditionMode { If, IfNot, Greater, Less, Equals, NotEqual }

#[derive(Clone, Debug)]
pub struct Condition {
    pub mode: ConditionMode,
    pub parameter: String,
    pub threshold: f32,
}

#[derive(Clone, Debug)]
pub struct Transition {
    /// Destination state index; None = exit (back to the default state).
    pub dest: Option<usize>,
    pub conditions: Vec<Condition>,
    pub has_exit_time: bool,
    pub exit_time: f32,
    pub has_fixed_duration: bool,
    pub duration: f32,
    pub offset: f32,
    pub can_transition_to_self: bool,
}

impl Default for Transition {
    fn default() -> Self {
        Transition { dest: None, conditions: Vec::new(), has_exit_time: false, exit_time: 0.75, has_fixed_duration: true, duration: 0.25, offset: 0.0, can_transition_to_self: true }
    }
}

#[derive(Clone, Debug)]
pub enum Motion {
    None,
    Clip(Gc<AnimationClip>),
    /// 1D blend tree: parameter, children sorted by threshold.
    Blend1D { parameter: String, children: Vec<(f32, Gc<AnimationClip>)> },
}

impl Motion {
    pub fn length(&self, anim: &AnimatorParams) -> f32 {
        match self {
            Motion::None => 1.0,
            Motion::Clip(c) => c.length,
            Motion::Blend1D { parameter, children } => {
                let w = blend1d_weights(children, anim.get_float(parameter));
                children.iter().zip(w).map(|((_, c), w)| c.length * w).sum::<f32>()
            }
        }
    }
    pub fn clips(&self) -> Vec<Gc<AnimationClip>> {
        match self {
            Motion::None => Vec::new(),
            Motion::Clip(c) => vec![c.clone()],
            Motion::Blend1D { children, .. } => children.iter().map(|c| c.1.clone()).collect(),
        }
    }
}

/// 1D blend tree weights (linear between the two thresholds around `v`, clamped at the ends).
pub fn blend1d_weights(children: &[(f32, Gc<AnimationClip>)], v: f32) -> Vec<f32> {
    let n = children.len();
    let mut w = vec![0.0; n];
    if n == 0 { return w; }
    if v <= children[0].0 { w[0] = 1.0; return w; }
    if v >= children[n - 1].0 { w[n - 1] = 1.0; return w; }
    for i in 0..n - 1 {
        let (a, b) = (children[i].0, children[i + 1].0);
        if v >= a && v <= b {
            let t = if b > a { (v - a) / (b - a) } else { 0.0 };
            w[i] = 1.0 - t;
            w[i + 1] = t;
            break;
        }
    }
    w
}

#[derive(Clone, Debug)]
pub struct AnimatorState {
    pub name: String,
    pub tag: String,
    pub motion: Motion,
    pub speed: f32,
    pub speed_parameter: Option<String>,
    pub cycle_offset: f32,
    pub transitions: Vec<Transition>,
}

impl AnimatorState {
    pub fn new(name: &str, motion: Motion) -> Self {
        AnimatorState { name: name.into(), tag: String::new(), motion, speed: 1.0, speed_parameter: None, cycle_offset: 0.0, transitions: Vec::new() }
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum LayerBlending { Override, Additive }

#[derive(Clone, Debug)]
pub struct AnimatorControllerLayer {
    pub name: String,
    pub default_weight: f32,
    pub blending: LayerBlending,
    pub states: Vec<AnimatorState>,
    pub default_state: usize,
    pub any_state_transitions: Vec<Transition>,
}

#[derive(Clone, Debug, Default)]
pub struct AnimatorController {
    pub name: String,
    pub parameters: Vec<AnimatorControllerParameter>,
    pub layers: Vec<AnimatorControllerLayer>,
}

impl AnimatorController {
    pub fn clips(&self) -> Vec<Gc<AnimationClip>> {
        let mut v: Vec<Gc<AnimationClip>> = Vec::new();
        for l in &self.layers { for s in &l.states { for c in s.motion.clips() { if !v.iter().any(|x| Gc::ptr_eq(x, &c)) { v.push(c) } } } }
        v
    }
}

/// Animator.StringToHash (CRC-32 of the UTF-8 name, as an int).
pub fn string_to_hash(s: &str) -> i32 {
    let mut c: u32 = 0xFFFF_FFFF;
    for &b in s.as_bytes() {
        c ^= b as u32;
        for _ in 0..8 { c = if c & 1 != 0 { (c >> 1) ^ 0xEDB8_8320 } else { c >> 1 }; }
    }
    (!c) as i32
}

// ---------------------------------------------------------------- Animator

#[derive(Clone, Debug, Default)]
pub struct AnimatorParams {
    pub names: Vec<String>,
    pub kinds: Vec<ParamKind>,
    pub values: Vec<f32>,
}

impl AnimatorParams {
    fn idx(&self, n: &str) -> Option<usize> { self.names.iter().position(|x| x == n) }
    pub fn get_float(&self, n: &str) -> f32 { self.idx(n).map(|i| self.values[i]).unwrap_or(0.0) }
    fn set(&mut self, n: &str, v: f32) {
        match self.idx(n) { Some(i) => self.values[i] = v, None => crate::warn!("Animator: parameter '{n}' does not exist") }
    }
}

/// AnimatorStateInfo (the fields scripts read).
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct AnimatorStateInfo {
    pub full_path_hash: i32,
    pub short_name_hash: i32,
    pub tag_hash: i32,
    pub normalized_time: f32,
    pub length: f32,
    pub speed: f32,
    pub loop_: bool,
}

#[derive(Clone, Debug, Default)]
struct LayerRt {
    cur: usize,
    cur_t: f32,
    next: Option<(usize, f32)>,
    trans_elapsed: f32,
    trans_duration: f32,
    weight: f32,
}

/// UnityEngine.Animator. Without a controller (every Animator in the shipped scenes) it does nothing.
pub struct Animator {
    pub base: Base,
    pub controller: Option<Gc<AnimatorController>>,
    pub speed: f32,
    pub apply_root_motion: bool,
    /// 0 AlwaysAnimate, 1 CullUpdateTransforms, 2 CullCompletely (stored; culling not implemented).
    pub culling_mode: i32,
    pub params: AnimatorParams,
    layers: Vec<LayerRt>,
    bindings: Option<Bindings>,
    /// Receives sampled float curves: (path, type, attribute, value).
    pub float_sink: Option<Box<dyn FnMut(&str, &str, &str, f32)>>,
}

impl Component for Animator {
    crate::component_base!(Animator, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        let mut a = Animator::new(self.controller.clone());
        a.base.enabled = self.base.enabled;
        a.speed = self.speed;
        a.apply_root_motion = self.apply_root_motion;
        a.culling_mode = self.culling_mode;
        Some(Box::new(a))
    }
}

impl Animator {
    pub fn new(controller: Option<Gc<AnimatorController>>) -> Self {
        let mut a = Animator { base: Base::default(), controller: None, speed: 1.0, apply_root_motion: false, culling_mode: 0, params: AnimatorParams::default(), layers: Vec::new(), bindings: None, float_sink: None };
        a.set_controller(controller);
        a
    }
    /// `animator.runtimeAnimatorController = c` (resets state and parameters).
    pub fn set_controller(&mut self, c: Option<Gc<AnimatorController>>) {
        self.controller = c;
        self.bindings = None;
        self.params = AnimatorParams::default();
        self.layers.clear();
        if let Some(c) = &self.controller {
            for p in &c.parameters {
                self.params.names.push(p.name.clone());
                self.params.kinds.push(p.kind);
                self.params.values.push(match p.kind {
                    ParamKind::Float => p.default_float,
                    ParamKind::Int => p.default_int as f32,
                    ParamKind::Bool | ParamKind::Trigger => p.default_bool as i32 as f32,
                });
            }
            for (i, l) in c.layers.iter().enumerate() {
                let cyc = l.states.get(l.default_state).map(|s| s.cycle_offset).unwrap_or(0.0);
                self.layers.push(LayerRt { cur: l.default_state, cur_t: cyc, weight: if i == 0 { 1.0 } else { l.default_weight }, ..Default::default() });
            }
        }
    }
    pub fn set_float(&mut self, n: &str, v: f32) { self.params.set(n, v) }
    pub fn get_float(&self, n: &str) -> f32 { self.params.get_float(n) }
    pub fn set_integer(&mut self, n: &str, v: i32) { self.params.set(n, v as f32) }
    pub fn get_integer(&self, n: &str) -> i32 { self.params.get_float(n) as i32 }
    pub fn set_bool(&mut self, n: &str, v: bool) { self.params.set(n, v as i32 as f32) }
    pub fn get_bool(&self, n: &str) -> bool { self.params.get_float(n) != 0.0 }
    pub fn set_trigger(&mut self, n: &str) { self.params.set(n, 1.0) }
    pub fn reset_trigger(&mut self, n: &str) { self.params.set(n, 0.0) }
    pub fn set_layer_weight(&mut self, l: usize, w: f32) { if let Some(x) = self.layers.get_mut(l) { if l > 0 { x.weight = w } } }
    pub fn get_layer_weight(&self, l: usize) -> f32 { self.layers.get(l).map(|x| x.weight).unwrap_or(0.0) }

    fn state_index(&self, layer: usize, name: &str) -> Option<usize> {
        let c = self.controller.as_ref()?;
        let l = c.layers.get(layer)?;
        let short = name.rsplit('.').next().unwrap_or(name);
        l.states.iter().position(|s| s.name == short)
    }
    fn find_layer(&self, layer: i32, name: &str) -> Option<(usize, usize)> {
        let n = self.layers.len();
        let ls: Vec<usize> = if layer >= 0 { vec![layer as usize] } else { (0..n).collect() };
        ls.into_iter().find_map(|l| self.state_index(l, name).map(|s| (l, s)))
    }
    /// Animator.Play(stateName, layer = -1, normalizedTime = -inf -> 0).
    pub fn play(&mut self, name: &str, layer: i32, normalized_time: Option<f32>) {
        if let Some((l, s)) = self.find_layer(layer, name) {
            let r = &mut self.layers[l];
            r.cur = s;
            r.cur_t = normalized_time.unwrap_or(0.0);
            r.next = None;
        }
    }
    /// Animator.CrossFade (duration normalised to the destination... Unity: to the *source* state length).
    pub fn cross_fade(&mut self, name: &str, normalized_duration: f32, layer: i32, normalized_time: f32) {
        let Some((l, s)) = self.find_layer(layer, name) else { return };
        let len = self.state_length(l, self.layers[l].cur);
        self.begin_transition(l, s, normalized_duration * len, normalized_time);
    }
    /// Animator.CrossFadeInFixedTime.
    pub fn cross_fade_in_fixed_time(&mut self, name: &str, seconds: f32, layer: i32, normalized_time: f32) {
        let Some((l, s)) = self.find_layer(layer, name) else { return };
        self.begin_transition(l, s, seconds, normalized_time);
    }
    fn begin_transition(&mut self, l: usize, dest: usize, seconds: f32, offset: f32) {
        let r = &mut self.layers[l];
        if seconds <= 0.0 {
            r.cur = dest;
            r.cur_t = offset;
            r.next = None;
        } else {
            r.next = Some((dest, offset));
            r.trans_elapsed = 0.0;
            r.trans_duration = seconds;
        }
    }
    fn state_length(&self, l: usize, s: usize) -> f32 {
        let c = self.controller.as_ref().unwrap();
        let st = &c.layers[l].states[s];
        let len = st.motion.length(&self.params);
        if len > 0.0 { len } else { 1.0 }
    }
    fn state_speed(&self, l: usize, s: usize) -> f32 {
        let c = self.controller.as_ref().unwrap();
        let st = &c.layers[l].states[s];
        st.speed * st.speed_parameter.as_ref().map(|p| self.params.get_float(p)).unwrap_or(1.0)
    }
    pub fn is_in_transition(&self, layer: usize) -> bool { self.layers.get(layer).map(|r| r.next.is_some()).unwrap_or(false) }
    pub fn get_current_animator_state_info(&self, layer: usize) -> AnimatorStateInfo {
        let (Some(c), Some(r)) = (self.controller.as_ref(), self.layers.get(layer)) else { return AnimatorStateInfo::default() };
        self.info(c, layer, r.cur, r.cur_t)
    }
    pub fn get_next_animator_state_info(&self, layer: usize) -> AnimatorStateInfo {
        let (Some(c), Some(r)) = (self.controller.as_ref(), self.layers.get(layer)) else { return AnimatorStateInfo::default() };
        match r.next { Some((s, t)) => self.info(c, layer, s, t), None => AnimatorStateInfo::default() }
    }
    fn info(&self, c: &AnimatorController, l: usize, s: usize, t: f32) -> AnimatorStateInfo {
        let st = &c.layers[l].states[s];
        AnimatorStateInfo {
            full_path_hash: string_to_hash(&format!("{}.{}", c.layers[l].name, st.name)),
            short_name_hash: string_to_hash(&st.name),
            tag_hash: string_to_hash(&st.tag),
            normalized_time: t,
            length: self.state_length(l, s),
            speed: self.state_speed(l, s),
            loop_: st.motion.clips().first().map(|c| c.loop_time).unwrap_or(false),
        }
    }

    fn conditions_met(&self, t: &Transition) -> bool {
        t.conditions.iter().all(|c| {
            let v = self.params.get_float(&c.parameter);
            match c.mode {
                ConditionMode::If => v != 0.0,
                ConditionMode::IfNot => v == 0.0,
                ConditionMode::Greater => v > c.threshold,
                ConditionMode::Less => v < c.threshold,
                ConditionMode::Equals => v == c.threshold,
                ConditionMode::NotEqual => v != c.threshold,
            }
        })
    }
    fn consume_triggers(&mut self, t: &Transition) {
        for c in &t.conditions {
            if let Some(i) = self.params.idx(&c.parameter) {
                if self.params.kinds[i] == ParamKind::Trigger { self.params.values[i] = 0.0; }
            }
        }
    }

    /// One animation step (`dt` already scaled by Time.timeScale): advance layers, take transitions, sample
    /// and write the pose.
    pub fn step(self: &Gc<Self>, dt: f32) {
        let s = self.m();
        let Some(c) = s.controller.clone() else { return };
        if s.bindings.is_none() {
            let root = s.base.transform();
            s.bindings = Some(Bindings::bind(&root, &c.clips()));
        }
        let dt = dt * s.speed;
        for l in 0..s.layers.len() {
            let layer = &c.layers[l];
            // Advance.
            let (cur, t0) = (s.layers[l].cur, s.layers[l].cur_t);
            let t1 = t0 + dt * s.state_speed(l, cur) / s.state_length(l, cur);
            s.layers[l].cur_t = t1;
            if let Some((n, nt)) = s.layers[l].next {
                let nt1 = nt + dt * s.state_speed(l, n) / s.state_length(l, n);
                s.layers[l].next = Some((n, nt1));
                s.layers[l].trans_elapsed += dt.abs();
                if s.layers[l].trans_elapsed >= s.layers[l].trans_duration {
                    s.layers[l].cur = n;
                    s.layers[l].cur_t = nt1;
                    s.layers[l].next = None;
                }
                continue;
            }
            // Transitions: Any State first, then the current state's, in order.
            let cands: Vec<Transition> = layer.any_state_transitions.iter().chain(layer.states[cur].transitions.iter()).cloned().collect();
            for (k, t) in cands.iter().enumerate() {
                let any = k < layer.any_state_transitions.len();
                if any && !t.can_transition_to_self && t.dest == Some(cur) { continue; }
                if t.has_exit_time {
                    let e = t.exit_time;
                    let crossed = if e < 1.0 {
                        // Checked on every loop at the fractional exit time.
                        let k0 = (t0 - e).floor();
                        let k1 = (t1 - e).floor();
                        k1 > k0 || (t0 <= e && t1 >= e)
                    } else {
                        t0 < e && t1 >= e
                    };
                    if !crossed { continue; }
                } else if t.conditions.is_empty() {
                    continue;
                }
                if !s.conditions_met(t) { continue; }
                s.consume_triggers(t);
                let dest = t.dest.unwrap_or(layer.default_state);
                let secs = if t.has_fixed_duration { t.duration } else { t.duration * s.state_length(l, cur) };
                s.begin_transition(l, dest, secs, t.offset);
                break;
            }
        }
        // Sample.
        let b = s.bindings.as_ref().unwrap();
        let mut pose: Vec<Trs> = b.defaults.clone();
        for l in 0..s.layers.len() {
            let r = s.layers[l].clone();
            let w = if l == 0 { 1.0 } else { r.weight };
            if w <= 0.0 { continue; }
            if c.layers[l].blending == LayerBlending::Additive { continue; }
            let mut acc = Pose::new(b.paths.len());
            let fade = match r.next { Some(_) => (r.trans_elapsed / r.trans_duration.max(1e-6)).clamp(0.0, 1.0), None => 0.0 };
            add_state(&mut acc, b, &c.layers[l].states[r.cur], r.cur_t, 1.0 - fade, &s.params);
            if let Some((n, nt)) = r.next { add_state(&mut acc, b, &c.layers[l].states[n], nt, fade, &s.params); }
            pose = acc.over(&pose, &b.defaults, w);
        }
        apply_pose(b, &pose);
        if let Some(sink) = s.float_sink.as_mut() {
            let r = &s.layers[0];
            for clip in c.layers[0].states[r.cur].motion.clips() {
                let ct = clip.wrap_time(r.cur_t * clip.length);
                for f in &clip.floats { sink(&f.path, &f.type_name, &f.attribute, f.curve.evaluate(ct)); }
            }
        }
    }
}

fn add_state(acc: &mut Pose, b: &Bindings, st: &AnimatorState, ntime: f32, weight: f32, params: &AnimatorParams) {
    if weight <= 0.0 { return; }
    match &st.motion {
        Motion::None => {}
        Motion::Clip(c) => acc.add_clip(b, c, c.wrap_time(ntime * c.length), weight),
        Motion::Blend1D { parameter, children } => {
            let ws = blend1d_weights(children, params.get_float(parameter));
            for ((_, c), w) in children.iter().zip(ws) {
                if w > 0.0 { acc.add_clip(b, c, c.wrap_time(ntime * c.length), weight * w); }
            }
        }
    }
}

// ---------------------------------------------------------------- legacy Animation

#[derive(Clone, Debug)]
pub struct AnimationState {
    pub clip: Gc<AnimationClip>,
    pub time: f32,
    pub speed: f32,
    pub weight: f32,
    pub enabled: bool,
    fade_to: f32,
    fade_speed: f32,
}

/// UnityEngine.Animation (legacy). glTFast adds one when a glTF has animations (AnimationMethod.Legacy).
pub struct Animation {
    pub base: Base,
    pub clips: Vec<Gc<AnimationClip>>,
    pub clip: Option<Gc<AnimationClip>>,
    pub play_automatically: bool,
    pub wrap_mode: WrapMode,
    pub states: Vec<AnimationState>,
    bindings: Option<Bindings>,
    started: bool,
}

impl Component for Animation {
    crate::component_base!(Animation, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        let mut a = Animation::new();
        a.base.enabled = self.base.enabled;
        a.clips = self.clips.clone();
        a.clip = self.clip.clone();
        a.play_automatically = self.play_automatically;
        a.wrap_mode = self.wrap_mode;
        Some(Box::new(a))
    }
}

impl Animation {
    pub fn new() -> Self {
        Animation { base: Base::default(), clips: Vec::new(), clip: None, play_automatically: true, wrap_mode: WrapMode::Default, states: Vec::new(), bindings: None, started: false }
    }
    fn state(&mut self, name: &str) -> Option<usize> {
        if let Some(i) = self.states.iter().position(|s| s.clip.name == name) { return Some(i); }
        let c = self.clips.iter().find(|c| c.name == name)?.clone();
        self.states.push(AnimationState { clip: c, time: 0.0, speed: 1.0, weight: 0.0, enabled: false, fade_to: 0.0, fade_speed: 0.0 });
        Some(self.states.len() - 1)
    }
    /// Animation.Play(name): stops the others, rewinds nothing (Unity keeps time of a playing state).
    pub fn play(&mut self, name: &str) -> bool {
        let Some(i) = self.state(name) else { return false };
        for (k, s) in self.states.iter_mut().enumerate() {
            if k == i { s.enabled = true; s.weight = 1.0; s.fade_to = 1.0; s.fade_speed = 0.0; } else { s.enabled = false; s.weight = 0.0; s.time = 0.0; }
        }
        true
    }
    /// Animation.CrossFade(name, fadeLength = 0.3).
    pub fn cross_fade(&mut self, name: &str, fade_length: f32) {
        let Some(i) = self.state(name) else { return };
        let f = if fade_length > 0.0 { 1.0 / fade_length } else { f32::INFINITY };
        for (k, s) in self.states.iter_mut().enumerate() {
            if k == i {
                if !s.enabled { s.enabled = true; s.time = 0.0; s.weight = 0.0; }
                s.fade_to = 1.0;
            } else {
                s.fade_to = 0.0;
            }
            s.fade_speed = f;
        }
    }
    pub fn stop(&mut self) { for s in &mut self.states { s.enabled = false; s.time = 0.0; s.weight = 0.0; } }
    pub fn is_playing(&self, name: &str) -> bool { self.states.iter().any(|s| s.enabled && s.clip.name == name) }
    /// `Animation.Blend(name, targetWeight = 1, fadeLength = 0.3)`: fades only this state's weight to
    /// `target_weight` over `fade_length` seconds (enabling it if needed); the other states are left alone.
    pub fn blend(&mut self, name: &str, target_weight: f32, fade_length: f32) {
        let Some(i) = self.state(name) else { return };
        let s = &mut self.states[i];
        if !s.enabled { s.enabled = true; s.weight = 0.0; }
        s.fade_to = target_weight;
        if fade_length > 0.0 {
            s.fade_speed = ((target_weight - s.weight).abs() / fade_length).max(1e-6);
        } else {
            s.weight = target_weight;
            s.fade_speed = 0.0;
        }
    }
    /// `Animation.Play()` (the default clip).
    pub fn play_default(&mut self) -> bool {
        match self.clip.clone() { Some(c) => { let n = c.name.clone(); self.play(&n) } None => false }
    }
    /// `animation[name]` (None when the clip is not in the component).
    pub fn get_state(&mut self, name: &str) -> Option<&mut AnimationState> {
        let i = self.state(name)?;
        self.states.get_mut(i)
    }
    /// `Animation.isPlaying` (any state).
    pub fn is_playing_any(&self) -> bool { self.states.iter().any(|s| s.enabled) }

    pub fn step(self: &Gc<Self>, dt: f32) {
        let s = self.m();
        if !s.started {
            s.started = true;
            if s.play_automatically && s.states.iter().all(|x| !x.enabled) {
                if let Some(c) = s.clip.clone() { let n = c.name.clone(); s.play(&n); }
            }
        }
        if !s.states.iter().any(|x| x.enabled) { return; }
        if s.bindings.is_none() {
            let root = s.base.transform();
            s.bindings = Some(Bindings::bind(&root, &s.clips));
        }
        let wrap = s.wrap_mode;
        for st in &mut s.states {
            if !st.enabled { continue; }
            st.time += dt * st.speed;
            if st.fade_speed > 0.0 {
                let d = st.fade_speed * dt;
                st.weight = if st.weight < st.fade_to { (st.weight + d).min(st.fade_to) } else { (st.weight - d).max(st.fade_to) };
                if st.weight <= 0.0 && st.fade_to <= 0.0 { st.enabled = false; st.time = 0.0; }
                // The fade is over once the target weight is reached (a finished clip may then stop).
                if st.weight == st.fade_to { st.fade_speed = 0.0; }
            }
            let looped = st.clip.loop_time || matches!(st.clip.wrap_mode, WrapMode::Loop) || matches!(wrap, WrapMode::Loop);
            if !looped && st.time > st.clip.length && !matches!(wrap, WrapMode::ClampForever) && st.fade_speed == 0.0 {
                st.enabled = false;
            }
        }
        let b = s.bindings.as_ref().unwrap();
        let mut acc = Pose::new(b.paths.len());
        for st in &s.states {
            if !st.enabled && st.weight <= 0.0 { continue; }
            let mut c = (*st.clip).clone();
            if matches!(wrap, WrapMode::Loop) { c.loop_time = true; }
            acc.add_clip(b, &c, c.wrap_time(st.time), st.weight.max(if st.enabled { 1e-6 } else { 0.0 }));
        }
        let pose: Vec<Trs> = (0..b.paths.len()).map(|i| acc.get(i, &b.defaults[i])).collect();
        apply_pose(b, &pose);
    }
}

impl Default for Animation {
    fn default() -> Self { Self::new() }
}

/// Unity's WrapMode value (Default 0, Once 1, Loop 2, PingPong 4, ClampForever 8).
pub fn wrap_mode_from_unity(v: i32) -> WrapMode {
    match v {
        1 => WrapMode::Once,
        2 => WrapMode::Loop,
        4 => WrapMode::PingPong,
        8 => WrapMode::ClampForever,
        _ => WrapMode::Default,
    }
}

thread_local! {
    static LEGACY_CLIPS: std::cell::RefCell<std::collections::HashMap<(u32, u32), Option<Gc<AnimationClip>>>> = std::cell::RefCell::new(Default::default());
}

/// A Unity 4 legacy AnimationClip asset (class 74) from the pack: m_PositionCurves / m_RotationCurves /
/// m_ScaleCurves / m_EulerCurves (vector keyframes, split per component) and m_FloatCurves. Cached per asset.
pub fn legacy_clip(r: super::assets::ObjRef) -> Option<Gc<AnimationClip>> {
    if let Some(c) = LEGACY_CLIPS.with(|m| m.borrow().get(&(r.entry, r.obj)).cloned()) { return c; }
    let made = (|| {
        let (file, i) = super::assets::object(r)?;
        let v = &file.objs[i as usize].value;
        Some(Gc::new(legacy_clip_from(v)))
    })();
    LEGACY_CLIPS.with(|m| m.borrow_mut().insert((r.entry, r.obj), made.clone()));
    made
}

/// Builds a clip from an `AnimationClip:` field tree (see `legacy_clip`).
pub fn legacy_clip_from(v: &super::assets::Value) -> AnimationClip {
    use super::curves::Keyframe;
    let mut clip = AnimationClip::new(&v.get("m_Name").str());
    clip.legacy = true;
    clip.frame_rate = if v.has("m_SampleRate") { v.get("m_SampleRate").f32() } else { 60.0 };
    clip.wrap_mode = wrap_mode_from_unity(v.get("m_WrapMode").i32());
    let comp = |x: &super::assets::Value, k: usize| -> f32 {
        let name = ["x", "y", "z", "w"][k];
        if x.has(name) { x.get(name).f32() } else { x.f32() }
    };
    let mut vector = |key: &str, channels: &[Channel]| {
        for c in v.get(key).seq() {
            let path = c.get("path").str();
            let keys = c.get("curve").get("m_Curve").seq();
            for (k, ch) in channels.iter().enumerate() {
                let kf: Vec<Keyframe> = keys
                    .iter()
                    .map(|kv| {
                        let mut f = Keyframe::new(kv.get("time").f32(), comp(kv.get("value"), k));
                        f.in_tangent = comp(kv.get("inSlope"), k);
                        f.out_tangent = comp(kv.get("outSlope"), k);
                        f
                    })
                    .collect();
                clip.add_curve(&path, *ch, AnimationCurve::new(kf));
            }
        }
    };
    vector("m_PositionCurves", &[Channel::PosX, Channel::PosY, Channel::PosZ]);
    vector("m_RotationCurves", &[Channel::RotX, Channel::RotY, Channel::RotZ, Channel::RotW]);
    vector("m_EulerCurves", &[Channel::EulerX, Channel::EulerY, Channel::EulerZ]);
    vector("m_ScaleCurves", &[Channel::ScaleX, Channel::ScaleY, Channel::ScaleZ]);
    for c in v.get("m_FloatCurves").seq() {
        let keys: Vec<Keyframe> = c.get("curve").get("m_Curve").seq().iter().map(|kv| {
            let mut f = Keyframe::new(kv.get("time").f32(), kv.get("value").f32());
            f.in_tangent = kv.get("inSlope").f32();
            f.out_tangent = kv.get("outSlope").f32();
            f
        }).collect();
        clip.add_float_curve(&c.get("path").str(), &c.get("classID").str(), &c.get("attribute").str(), AnimationCurve::new(keys));
    }
    clip
}

/// The animation pass: every enabled Animator / Animation on an active object (Unity runs it between Update
/// and LateUpdate).
pub fn update_all() {
    let dt = super::time::delta_time();
    for a in super::scene::find_objects_of_type::<Animator>() {
        if a.base.enabled && a.controller.is_some() { a.step(dt); }
    }
    for a in super::scene::find_objects_of_type::<Animation>() {
        if a.base.enabled { a.step(dt); }
    }
}

// ---------------------------------------------------------------- glTF animations

/// glTFast AnimationUtils: a glTF animation as a legacy clip (paths from the unique node names).
pub fn clip_from_gltf(a: &gltf::Animation, bufs: &[Option<&[u8]>], names: Option<&[String]>, parent: &[i32]) -> Option<Gc<AnimationClip>> {
    let get = |b: gltf::Buffer| bufs.get(b.index()).copied().flatten();
    let names = names?;
    let mut clip = AnimationClip::new(a.name().unwrap_or(&format!("Clip_{}", a.index())));
    clip.legacy = true;
    clip.wrap_mode = WrapMode::Loop;
    for ch in a.channels() {
        let node = ch.target().node().index();
        // Path from the scene's root node down (CreateAnimationPath; the Animation sits on the scene object).
        let mut parts = vec![names[node].clone()];
        let mut p = parent[node];
        while p >= 0 { parts.insert(0, names[p as usize].clone()); p = parent[p as usize]; }
        let path = parts.join("/");
        let r = ch.reader(get);
        let Some(times) = r.read_inputs() else { continue };
        let times: Vec<f32> = times.collect();
        let interp = ch.sampler().interpolation();
        let outs: Vec<Vec<f32>> = match r.read_outputs() {
            Some(gltf::animation::util::ReadOutputs::Translations(it)) => it.map(|v| vec![-v[0], v[1], v[2]]).collect(),
            Some(gltf::animation::util::ReadOutputs::Rotations(it)) => it.into_f32().map(|q| vec![q[0], -q[1], -q[2], q[3]]).collect(),
            Some(gltf::animation::util::ReadOutputs::Scales(it)) => it.map(|v| v.to_vec()).collect(),
            _ => continue,
        };
        let chans: &[Channel] = match ch.target().property() {
            gltf::animation::Property::Translation => &[Channel::PosX, Channel::PosY, Channel::PosZ],
            gltf::animation::Property::Rotation => &[Channel::RotX, Channel::RotY, Channel::RotZ, Channel::RotW],
            gltf::animation::Property::Scale => &[Channel::ScaleX, Channel::ScaleY, Channel::ScaleZ],
            _ => continue,
        };
        for (ci, chn) in chans.iter().enumerate() {
            let mut keys = Vec::new();
            let n = times.len();
            for k in 0..n {
                let (v, ti, to) = match interp {
                    gltf::animation::Interpolation::CubicSpline => (outs[k * 3 + 1][ci], outs[k * 3][ci], outs[k * 3 + 2][ci]),
                    gltf::animation::Interpolation::Step => (outs[k][ci], f32::INFINITY, f32::INFINITY),
                    gltf::animation::Interpolation::Linear => {
                        let sl = |a: usize, b: usize| (outs[b][ci] - outs[a][ci]) / (times[b] - times[a]).max(1e-9);
                        let i = if k > 0 { sl(k - 1, k) } else { 0.0 };
                        let o = if k + 1 < n { sl(k, k + 1) } else { 0.0 };
                        (outs[k][ci], i, o)
                    }
                };
                keys.push(Keyframe::with_tangents(times[k], v, ti, to));
            }
            clip.add_curve(&path, *chn, AnimationCurve::new(keys));
        }
    }
    Some(Gc::new(clip))
}
