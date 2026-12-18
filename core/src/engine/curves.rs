//! UnityEngine.AnimationCurve / Keyframe / Gradient and the ParticleSystem MinMaxCurve / MinMaxGradient
//! wrappers, with Unity's evaluation rules:
//! - AnimationCurve: cubic Hermite between keys using outSlope/inSlope; a segment whose out key or in key
//!   is weighted (weightedMode Out/In/Both) is a 2D cubic Bezier with tangent lengths outWeight/inWeight
//!   (1/3 when not weighted), solved for x; an infinite slope makes the segment constant (stepped).
//!   Outside the key range the curve is clamped (all the game's particle curves use ClampForever).
//! - Gradient: up to 8 colour and 8 alpha keys (times are u16 / 65535 in YAML), evaluated separately;
//!   Blend mode lerps between neighbours, Fixed mode takes the first key at or after t.
//! - MinMaxCurve modes 0 Constant, 1 Curve, 2 TwoCurves, 3 TwoConstants; `scalar` is the curve
//!   multiplier (and the max constant), `minScalar` the min constant.
//! - MinMaxGradient modes 0 Color, 1 Gradient, 2 TwoColors, 3 TwoGradients, 4 RandomColor.

use super::uyaml::Node;
use glam::Vec4;

#[derive(Clone, Copy, Debug, PartialEq, Default)]
pub struct Keyframe {
    pub time: f32,
    pub value: f32,
    pub in_tangent: f32,
    pub out_tangent: f32,
    /// 0 None, 1 In, 2 Out, 3 Both.
    pub weighted_mode: u8,
    pub in_weight: f32,
    pub out_weight: f32,
}

impl Keyframe {
    pub fn new(time: f32, value: f32) -> Self {
        Keyframe { time, value, in_tangent: 0.0, out_tangent: 0.0, weighted_mode: 0, in_weight: 1.0 / 3.0, out_weight: 1.0 / 3.0 }
    }
    pub fn with_tangents(time: f32, value: f32, in_t: f32, out_t: f32) -> Self {
        Keyframe { in_tangent: in_t, out_tangent: out_t, ..Keyframe::new(time, value) }
    }
}

/// UnityEngine.WrapMode as used by curves (pre/post wrap) and clips.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum WrapMode {
    #[default]
    Default,
    Once,
    Loop,
    PingPong,
    ClampForever,
}

/// UnityEngine.AnimationCurve: the one curve type of the engine (particles, lines, audio source curves,
/// animation clips, game fields). audio::Curve and animation::AnimationCurve are re-exports of this.
#[derive(Clone, Debug, Default, PartialEq)]
pub struct AnimationCurve {
    pub keys: Vec<Keyframe>,
    pub pre_wrap_mode: WrapMode,
    pub post_wrap_mode: WrapMode,
}

impl AnimationCurve {
    pub fn new(keys: Vec<Keyframe>) -> Self {
        let mut c = AnimationCurve { keys, ..Default::default() };
        c.keys.sort_by(|a, b| a.time.partial_cmp(&b.time).unwrap_or(core::cmp::Ordering::Equal));
        c
    }
    /// `AnimationCurve.Linear(t0, v0, t1, v1)`.
    pub fn linear(t0: f32, v0: f32, t1: f32, v1: f32) -> Self {
        if t0 == t1 { return AnimationCurve::new(vec![Keyframe::new(t0, v0)]); }
        let s = (v1 - v0) / (t1 - t0);
        AnimationCurve::new(vec![Keyframe::with_tangents(t0, v0, 0.0, s), Keyframe::with_tangents(t1, v1, s, 0.0)])
    }
    /// `AnimationCurve.Constant(t0, t1, v)`.
    pub fn constant(t0: f32, t1: f32, v: f32) -> Self {
        AnimationCurve::new(vec![Keyframe::new(t0, v), Keyframe::new(t1, v)])
    }
    /// One key at time 0 (what AudioSource's spatialBlend/spread/reverbZoneMix setters store).
    pub fn single(v: f32) -> Self { AnimationCurve::new(vec![Keyframe::new(0.0, v)]) }
    /// `AnimationCurve.EaseInOut(t0, v0, t1, v1)` (flat tangents).
    pub fn ease_in_out(t0: f32, v0: f32, t1: f32, v1: f32) -> Self {
        if t0 == t1 { return AnimationCurve::new(vec![Keyframe::new(t0, v0)]); }
        AnimationCurve::new(vec![Keyframe::new(t0, v0), Keyframe::new(t1, v1)])
    }
    /// The first key's value (Unity's spatialBlend/spread getters on a one-key curve).
    pub fn constant_value(&self) -> f32 { self.keys.first().map(|k| k.value).unwrap_or(0.0) }
    /// `curve.length` (number of keys).
    pub fn length(&self) -> i32 { self.keys.len() as i32 }
    /// `curve.AddKey(time, value)`: like Unity, the new key gets auto-smoothed tangents (flat at the ends,
    /// slope through the neighbours inside), and neighbours keep theirs. A key at an existing time is
    /// refused (-1), as Unity does.
    pub fn add_key(&mut self, time: f32, value: f32) -> i32 {
        if self.keys.iter().any(|k| k.time == time) { return -1; }
        let i = self.keys.iter().position(|k| k.time > time).unwrap_or(self.keys.len());
        self.keys.insert(i, Keyframe::new(time, value));
        self.smooth_tangent(i);
        i as i32
    }
    /// `curve.AddKey(key)`: the key as given (-1 when a key at that time exists).
    pub fn add(&mut self, k: Keyframe) -> i32 {
        if self.keys.iter().any(|x| x.time == k.time) { return -1; }
        let i = self.keys.iter().position(|x| x.time > k.time).unwrap_or(self.keys.len());
        self.keys.insert(i, k);
        i as i32
    }
    /// `curve.MoveKey(index, key)`: replaces key i and keeps the keys sorted; returns its new index.
    pub fn move_key(&mut self, i: usize, k: Keyframe) -> i32 {
        if i >= self.keys.len() { return -1; }
        self.keys.remove(i);
        self.add(k)
    }
    pub fn remove_key(&mut self, i: usize) { if i < self.keys.len() { self.keys.remove(i); } }
    /// `curve.SmoothTangents(index, weight)` (AnimationUtility-style average of the neighbouring slopes).
    pub fn smooth_tangents(&mut self, i: usize, weight: f32) {
        let n = self.keys.len();
        if n < 2 || i >= n { return; }
        let slope = |a: &Keyframe, b: &Keyframe| if b.time != a.time { (b.value - a.value) / (b.time - a.time) } else { 0.0 };
        let m = if i == 0 {
            slope(&self.keys[0], &self.keys[1])
        } else if i == n - 1 {
            slope(&self.keys[n - 2], &self.keys[n - 1])
        } else {
            let m1 = slope(&self.keys[i - 1], &self.keys[i]);
            let m2 = slope(&self.keys[i], &self.keys[i + 1]);
            (1.0 + weight) * 0.5 * m1 + (1.0 - weight) * 0.5 * m2
        };
        self.keys[i].in_tangent = m;
        self.keys[i].out_tangent = m;
    }
    /// Unity's "Auto"/ClampedAuto-style tangent for key i from its neighbours (0 at the ends).
    fn smooth_tangent(&mut self, i: usize) {
        let n = self.keys.len();
        if i == 0 || i + 1 >= n {
            self.keys[i].in_tangent = 0.0;
            self.keys[i].out_tangent = 0.0;
            return;
        }
        let (a, b) = (self.keys[i - 1], self.keys[i + 1]);
        let dt = b.time - a.time;
        let s = if dt != 0.0 { (b.value - a.value) / dt } else { 0.0 };
        self.keys[i].in_tangent = s;
        self.keys[i].out_tangent = s;
    }

    pub fn evaluate(&self, t: f32) -> f32 {
        let k = &self.keys;
        match k.len() {
            0 => return 0.0,
            1 => return k[0].value,
            _ => {}
        }
        let (t0, t1) = (k[0].time, k[k.len() - 1].time);
        let len = t1 - t0;
        let mut t = t;
        if t < t0 || t > t1 {
            let mode = if t < t0 { self.pre_wrap_mode } else { self.post_wrap_mode };
            match mode {
                WrapMode::Loop if len > 0.0 => t = t0 + (t - t0).rem_euclid(len),
                WrapMode::PingPong if len > 0.0 => {
                    let x = (t - t0).rem_euclid(2.0 * len);
                    t = t0 + if x > len { 2.0 * len - x } else { x };
                }
                _ => return if t < t0 { k[0].value } else { k[k.len() - 1].value },
            }
        }
        if t <= t0 { return k[0].value; }
        if t >= t1 { return k[k.len() - 1].value; }
        // Segment search (binary; the key before t and the one after).
        let mut lo = 0usize;
        let mut hi = k.len() - 1;
        while hi - lo > 1 {
            let mid = (lo + hi) / 2;
            if k[mid].time <= t { lo = mid } else { hi = mid }
        }
        eval_segment(&k[lo], &k[hi], t)
    }

    pub fn from_yaml(n: &Node) -> Self {
        let keys = n
            .at("m_Curve")
            .list()
            .iter()
            .map(|k| Keyframe {
                time: k.at("time").f32(),
                value: k.at("value").f32(),
                in_tangent: k.at("inSlope").f32(),
                out_tangent: k.at("outSlope").f32(),
                weighted_mode: k.at("weightedMode").i32() as u8,
                in_weight: k.at("inWeight").f32_or(1.0 / 3.0),
                out_weight: k.at("outWeight").f32_or(1.0 / 3.0),
            })
            .collect();
        let mut c = AnimationCurve::new(keys);
        if n.has("m_PreInfinity") { c.pre_wrap_mode = wrap_from_unity(n.at("m_PreInfinity").i32()); }
        if n.has("m_PostInfinity") { c.post_wrap_mode = wrap_from_unity(n.at("m_PostInfinity").i32()); }
        c
    }
}

/// Serialized m_PreInfinity / m_PostInfinity: Unity's internal wrap mode (0 PingPong, 1 Repeat, 2 Clamp;
/// every default curve in the data has 2), not the UnityEngine.WrapMode numbers.
pub fn wrap_from_unity(v: i32) -> WrapMode {
    match v {
        0 => WrapMode::PingPong,
        1 => WrapMode::Loop,
        _ => WrapMode::Default,
    }
}

/// Cubic Hermite between two keys (non-weighted), stepped on an infinite tangent.
pub fn hermite(l: &Keyframe, r: &Keyframe, x: f32) -> f32 {
    let dx = r.time - l.time;
    if dx <= 0.0 { return l.value; }
    if !l.out_tangent.is_finite() || !r.in_tangent.is_finite() { return l.value; }
    let t = (x - l.time) / dx;
    let m1 = l.out_tangent * dx;
    let m2 = r.in_tangent * dx;
    let t2 = t * t;
    let t3 = t2 * t;
    (2.0 * t3 - 3.0 * t2 + 1.0) * l.value + (t3 - 2.0 * t2 + t) * m1 + (t3 - t2) * m2 + (-2.0 * t3 + 3.0 * t2) * r.value
}

fn eval_segment(a: &Keyframe, b: &Keyframe, t: f32) -> f32 {
    let dx = b.time - a.time;
    if dx <= 0.0 { return a.value; }
    let m0 = a.out_tangent;
    let m1 = b.in_tangent;
    if !m0.is_finite() || !m1.is_finite() { return a.value; }
    let weighted = (a.weighted_mode & 2) != 0 || (b.weighted_mode & 1) != 0;
    if !weighted {
        let s = (t - a.time) / dx;
        let s2 = s * s;
        let s3 = s2 * s;
        let h00 = 2.0 * s3 - 3.0 * s2 + 1.0;
        let h10 = s3 - 2.0 * s2 + s;
        let h01 = -2.0 * s3 + 3.0 * s2;
        let h11 = s3 - s2;
        return h00 * a.value + h10 * dx * m0 + h01 * b.value + h11 * dx * m1;
    }
    let w0 = if a.weighted_mode & 2 != 0 { a.out_weight } else { 1.0 / 3.0 };
    let w1 = if b.weighted_mode & 1 != 0 { b.in_weight } else { 1.0 / 3.0 };
    // Bezier in normalized x: P0 = (0, v0), P1 = (w0, v0 + w0 dx m0), P2 = (1 - w1, v1 - w1 dx m1), P3 = (1, v1).
    let x = (t - a.time) / dx;
    let (x1, x2) = (w0, 1.0 - w1);
    let (y0, y1, y2, y3) = (a.value, a.value + w0 * dx * m0, b.value - w1 * dx * m1, b.value);
    let bez = |p0: f32, p1: f32, p2: f32, p3: f32, u: f32| {
        let v = 1.0 - u;
        v * v * v * p0 + 3.0 * v * v * u * p1 + 3.0 * v * u * u * p2 + u * u * u * p3
    };
    // Solve bez(0, x1, x2, 1, u) = x: Newton from u = x, bisection fallback.
    let (mut lo, mut hi, mut u) = (0.0f32, 1.0f32, x);
    for _ in 0..24 {
        let f = bez(0.0, x1, x2, 1.0, u) - x;
        if f.abs() < 1e-6 { break; }
        if f > 0.0 { hi = u } else { lo = u }
        let v = 1.0 - u;
        let d = 3.0 * v * v * x1 + 6.0 * v * u * (x2 - x1) + 3.0 * u * u * (1.0 - x2);
        let nu = if d.abs() > 1e-6 { u - f / d } else { -1.0 };
        u = if nu > lo && nu < hi { nu } else { 0.5 * (lo + hi) };
    }
    bez(y0, y1, y2, y3, u)
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum GradientMode {
    #[default]
    Blend,
    Fixed,
}

#[derive(Clone, Debug, PartialEq)]
pub struct Gradient {
    /// (time, rgb)
    pub color_keys: Vec<(f32, [f32; 3])>,
    /// (time, alpha)
    pub alpha_keys: Vec<(f32, f32)>,
    pub mode: GradientMode,
}

impl Default for Gradient {
    fn default() -> Self {
        Gradient { color_keys: vec![(0.0, [1.0; 3]), (1.0, [1.0; 3])], alpha_keys: vec![(0.0, 1.0), (1.0, 1.0)], mode: GradientMode::Blend }
    }
}

impl Gradient {
    pub fn new(colors: Vec<(f32, [f32; 3])>, alphas: Vec<(f32, f32)>) -> Self {
        Gradient { color_keys: colors, alpha_keys: alphas, mode: GradientMode::Blend }
    }
    pub fn evaluate(&self, t: f32) -> Vec4 {
        let c = eval_keys(&self.color_keys, t, self.mode, |a, b, f| [a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f, a[2] + (b[2] - a[2]) * f]);
        let a = eval_keys(&self.alpha_keys, t, self.mode, |a, b, f| a + (b - a) * f);
        let c = c.unwrap_or([1.0; 3]);
        Vec4::new(c[0], c[1], c[2], a.unwrap_or(1.0))
    }
    pub fn from_yaml(n: &Node) -> Self {
        let nc = n.at("m_NumColorKeys").i32().clamp(0, 8) as usize;
        let na = n.at("m_NumAlphaKeys").i32().clamp(0, 8) as usize;
        let mut ck = Vec::with_capacity(nc);
        let mut ak = Vec::with_capacity(na);
        for i in 0..nc {
            let c = n.at(&format!("key{i}")).color();
            ck.push((n.at(&format!("ctime{i}")).f32() / 65535.0, [c[0], c[1], c[2]]));
        }
        for i in 0..na {
            let c = n.at(&format!("key{i}")).color();
            ak.push((n.at(&format!("atime{i}")).f32() / 65535.0, c[3]));
        }
        ck.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap_or(core::cmp::Ordering::Equal));
        ak.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap_or(core::cmp::Ordering::Equal));
        Gradient { color_keys: ck, alpha_keys: ak, mode: if n.at("m_Mode").i32() == 1 { GradientMode::Fixed } else { GradientMode::Blend } }
    }
}

fn eval_keys<T: Copy>(k: &[(f32, T)], t: f32, mode: GradientMode, lerp: impl Fn(T, T, f32) -> T) -> Option<T> {
    let first = k.first()?;
    if t <= first.0 { return Some(first.1); }
    let last = k[k.len() - 1];
    if t >= last.0 { return Some(last.1); }
    for w in k.windows(2) {
        let (a, b) = (w[0], w[1]);
        if t <= b.0 {
            return Some(match mode {
                GradientMode::Fixed => b.1,
                GradientMode::Blend => {
                    let d = b.0 - a.0;
                    if d <= 0.0 { b.1 } else { lerp(a.1, b.1, (t - a.0) / d) }
                }
            });
        }
    }
    Some(last.1)
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum CurveMode {
    #[default]
    Constant = 0,
    Curve = 1,
    TwoCurves = 2,
    TwoConstants = 3,
}

/// ParticleSystem.MinMaxCurve.
#[derive(Clone, Debug, PartialEq, Default)]
pub struct MinMaxCurve {
    pub mode: CurveMode,
    /// constantMax / curveMultiplier
    pub scalar: f32,
    /// constantMin
    pub min_scalar: f32,
    pub max_curve: AnimationCurve,
    pub min_curve: AnimationCurve,
}

impl MinMaxCurve {
    pub fn constant(v: f32) -> Self { MinMaxCurve { mode: CurveMode::Constant, scalar: v, min_scalar: v, ..Default::default() } }
    /// `new MinMaxCurve(min, max)`
    pub fn two_constants(min: f32, max: f32) -> Self { MinMaxCurve { mode: CurveMode::TwoConstants, scalar: max, min_scalar: min, ..Default::default() } }
    /// `new MinMaxCurve(multiplier, curve)`
    pub fn curve(mul: f32, c: AnimationCurve) -> Self { MinMaxCurve { mode: CurveMode::Curve, scalar: mul, min_scalar: mul, max_curve: c, min_curve: AnimationCurve::default() } }
    pub fn two_curves(mul: f32, min: AnimationCurve, max: AnimationCurve) -> Self {
        MinMaxCurve { mode: CurveMode::TwoCurves, scalar: mul, min_scalar: mul, max_curve: max, min_curve: min }
    }
    /// `.constant` getter (constantMax).
    pub fn constant_value(&self) -> f32 { self.scalar }
    /// `Evaluate(time, lerpFactor)`: t = normalized time for curves, rnd = the per-particle random 0..1.
    pub fn evaluate(&self, t: f32, rnd: f32) -> f32 {
        match self.mode {
            CurveMode::Constant => self.scalar,
            CurveMode::TwoConstants => self.min_scalar + (self.scalar - self.min_scalar) * rnd,
            CurveMode::Curve => self.max_curve.evaluate(t) * self.scalar,
            CurveMode::TwoCurves => {
                let a = self.min_curve.evaluate(t);
                let b = self.max_curve.evaluate(t);
                (a + (b - a) * rnd) * self.scalar
            }
        }
    }
    /// True when the value never changes with time/random (lets the simulation skip work).
    pub fn is_const(&self) -> bool { self.mode == CurveMode::Constant || (self.mode == CurveMode::TwoConstants && self.scalar == self.min_scalar) }
    pub fn from_yaml(n: &Node) -> Self {
        let mode = match n.at("minMaxState").i32() {
            1 => CurveMode::Curve,
            2 => CurveMode::TwoCurves,
            3 => CurveMode::TwoConstants,
            _ => CurveMode::Constant,
        };
        let mut c = MinMaxCurve {
            mode,
            scalar: n.at("scalar").f32(),
            min_scalar: n.at("minScalar").f32(),
            max_curve: AnimationCurve::from_yaml(n.at("maxCurve")),
            min_curve: AnimationCurve::from_yaml(n.at("minCurve")),
        };
        if !n.has("minScalar") && n.has("scalar") {
            // Unity 4.x has no minScalar: "Random Between Two Constants" keeps the two constants as the
            // first key values of minCurve / maxCurve, both times `scalar` (the 5.3 upgrade turns them into
            // minScalar / scalar the same way). Constant mode is `scalar` alone.
            let first = |a: &AnimationCurve| a.keys.first().map(|k| k.value).unwrap_or(1.0);
            if mode == CurveMode::TwoConstants {
                let s = c.scalar;
                c.min_scalar = first(&c.min_curve) * s;
                c.scalar = first(&c.max_curve) * s;
            } else {
                c.min_scalar = c.scalar;
            }
        }
        c
    }
}

impl From<f32> for MinMaxCurve {
    fn from(v: f32) -> Self { MinMaxCurve::constant(v) }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum GradientModeMM {
    #[default]
    Color = 0,
    Gradient = 1,
    TwoColors = 2,
    TwoGradients = 3,
    RandomColor = 4,
}

/// ParticleSystem.MinMaxGradient.
#[derive(Clone, Debug, PartialEq, Default)]
pub struct MinMaxGradient {
    pub mode: GradientModeMM,
    pub min_color: Vec4,
    pub max_color: Vec4,
    pub min_gradient: Gradient,
    pub max_gradient: Gradient,
}

impl MinMaxGradient {
    pub fn color(c: Vec4) -> Self { MinMaxGradient { mode: GradientModeMM::Color, min_color: c, max_color: c, ..Default::default() } }
    pub fn gradient(g: Gradient) -> Self { MinMaxGradient { mode: GradientModeMM::Gradient, min_color: Vec4::ONE, max_color: Vec4::ONE, max_gradient: g, ..Default::default() } }
    pub fn two_colors(a: Vec4, b: Vec4) -> Self { MinMaxGradient { mode: GradientModeMM::TwoColors, min_color: a, max_color: b, ..Default::default() } }
    pub fn evaluate(&self, t: f32, rnd: f32) -> Vec4 {
        match self.mode {
            GradientModeMM::Color => self.max_color,
            GradientModeMM::Gradient => self.max_gradient.evaluate(t),
            GradientModeMM::TwoColors => self.min_color.lerp(self.max_color, rnd),
            GradientModeMM::TwoGradients => self.min_gradient.evaluate(t).lerp(self.max_gradient.evaluate(t), rnd),
            GradientModeMM::RandomColor => self.max_gradient.evaluate(rnd),
        }
    }
    pub fn from_yaml(n: &Node) -> Self {
        let mode = match n.at("minMaxState").i32() {
            1 => GradientModeMM::Gradient,
            2 => GradientModeMM::TwoColors,
            3 => GradientModeMM::TwoGradients,
            4 => GradientModeMM::RandomColor,
            _ => GradientModeMM::Color,
        };
        MinMaxGradient {
            mode,
            min_color: Vec4::from_array(n.at("minColor").color()),
            max_color: Vec4::from_array(n.at("maxColor").color()),
            min_gradient: Gradient::from_yaml(n.at("minGradient")),
            max_gradient: Gradient::from_yaml(n.at("maxGradient")),
        }
    }
}

impl From<Vec4> for MinMaxGradient {
    fn from(c: Vec4) -> Self { MinMaxGradient::color(c) }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn close(a: f32, b: f32) -> bool { (a - b).abs() < 1e-4 }

    #[test]
    fn hermite_matches_closed_form() {
        // Linear curve: Hermite with slopes = chord slope reproduces the line exactly.
        let c = AnimationCurve::linear(0.0, 1.0, 1.0, 3.0);
        for i in 0..=10 {
            let t = i as f32 / 10.0;
            assert!(close(c.evaluate(t), 1.0 + 2.0 * t), "t={t} {}", c.evaluate(t));
        }
        // Firesplosion SizeModule: (0,1, out -2) -> (1,0, in 0). h(s) = 1 - 2s + s^2... check closed form:
        // h00*1 + h10*(-2) + h01*0 + h11*0 = 2s^3-3s^2+1 - 2(s^3-2s^2+s) = s^2 - 2s + 1 = (1-s)^2.
        let c = AnimationCurve::new(vec![Keyframe::with_tangents(0.0, 1.0, -2.0, -2.0), Keyframe::with_tangents(1.0, 0.0, 0.0, 0.0)]);
        for i in 0..=10 {
            let s = i as f32 / 10.0;
            assert!(close(c.evaluate(s), (1.0 - s) * (1.0 - s)));
        }
        // Clamped outside, step on infinite slope.
        assert_eq!(c.evaluate(-1.0), 1.0);
        assert_eq!(c.evaluate(2.0), 0.0);
        let st = AnimationCurve::new(vec![Keyframe::with_tangents(0.0, 5.0, 0.0, f32::INFINITY), Keyframe::new(1.0, 7.0)]);
        assert_eq!(st.evaluate(0.5), 5.0);
    }

    #[test]
    fn weighted_bezier_with_third_weights_equals_hermite() {
        // A weighted key whose weights are 1/3 is the same cubic as the Hermite form.
        let mut a = Keyframe::with_tangents(0.0, 0.0, 0.0, 1.5);
        let mut b = Keyframe::with_tangents(2.0, 1.0, -0.5, 0.0);
        let h = AnimationCurve::new(vec![a, b]);
        a.weighted_mode = 2;
        b.weighted_mode = 1;
        let w = AnimationCurve::new(vec![a, b]);
        for i in 0..=20 {
            let t = i as f32 / 10.0;
            assert!(close(h.evaluate(t), w.evaluate(t)), "t={t}: {} vs {}", h.evaluate(t), w.evaluate(t));
        }
        // A different weight changes the shape but keeps the end points.
        b.in_weight = 0.9;
        let w2 = AnimationCurve::new(vec![a, b]);
        assert!(close(w2.evaluate(0.0), 0.0) && close(w2.evaluate(2.0), 1.0));
        assert!((w2.evaluate(1.0) - w.evaluate(1.0)).abs() > 1e-3);
    }

    #[test]
    fn add_key_like_wfb_bubbletropolis() {
        // WFB_Bubbletropolis: AddKey(0,0), AddKey(0.5,1), AddKey(1,0) -> peak 1 at the middle, 0 at the ends.
        let mut c = AnimationCurve::default();
        c.add_key(0.0, 0.0);
        c.add_key(0.5, 1.0);
        c.add_key(1.0, 0.0);
        assert!(close(c.evaluate(0.5), 1.0));
        assert!(close(c.evaluate(0.0), 0.0) && close(c.evaluate(1.0), 0.0));
        assert!(c.evaluate(0.25) > 0.0 && c.evaluate(0.25) < 1.0);
    }

    #[test]
    fn gradient_blend_and_fixed() {
        // Firesplosion ColorModule: red @0, (1,0.658,0.125) @8096/65535, white @1; alpha 1 -> 0.
        let g = Gradient::new(vec![(0.0, [1.0, 0.0, 0.0]), (8096.0 / 65535.0, [1.0, 0.658433, 0.12549019]), (1.0, [1.0, 1.0, 1.0])], vec![(0.0, 1.0), (1.0, 0.0)]);
        let c = g.evaluate(0.0);
        assert_eq!(c, Vec4::new(1.0, 0.0, 0.0, 1.0));
        let t1 = 8096.0 / 65535.0;
        let m = g.evaluate(t1 * 0.5);
        assert!(close(m.y, 0.658433 * 0.5) && close(m.w, 1.0 - t1 * 0.5));
        let e = g.evaluate(1.0);
        assert_eq!(e, Vec4::new(1.0, 1.0, 1.0, 0.0));
        let mut f = g.clone();
        f.mode = GradientMode::Fixed;
        assert_eq!(f.evaluate(t1 * 0.5).y, 0.658433);
        assert_eq!(f.evaluate(0.5).x, 1.0);
        assert_eq!(f.evaluate(0.5).y, 1.0);
    }

    #[test]
    fn min_max_modes() {
        let c = MinMaxCurve::two_constants(2.0, 6.0);
        assert_eq!(c.evaluate(0.3, 0.0), 2.0);
        assert_eq!(c.evaluate(0.3, 1.0), 6.0);
        assert_eq!(c.evaluate(0.3, 0.25), 3.0);
        let k = MinMaxCurve::curve(10.0, AnimationCurve::linear(0.0, 0.0, 1.0, 1.0));
        assert!(close(k.evaluate(0.5, 0.9), 5.0));
        let tc = MinMaxCurve::two_curves(2.0, AnimationCurve::constant(0.0, 1.0, 1.0), AnimationCurve::constant(0.0, 1.0, 3.0));
        assert!(close(tc.evaluate(0.5, 0.5), 4.0));
        let g = MinMaxGradient::two_colors(Vec4::ZERO, Vec4::ONE);
        assert_eq!(g.evaluate(0.0, 0.5), Vec4::splat(0.5));
        let r = MinMaxGradient { mode: GradientModeMM::RandomColor, max_gradient: Gradient::new(vec![(0.0, [0.0; 3]), (1.0, [1.0; 3])], vec![(0.0, 1.0)]), ..Default::default() };
        assert!(close(r.evaluate(0.0, 0.75).x, 0.75));
    }

    #[test]
    fn from_unity_yaml() {
        let t = "m:\n  serializedVersion: 2\n  minMaxState: 1\n  scalar: 10\n  minScalar: 1\n  maxCurve:\n    serializedVersion: 2\n    m_Curve:\n    - serializedVersion: 3\n      time: 0\n      value: 0\n      inSlope: 0\n      outSlope: 1\n      tangentMode: 0\n      weightedMode: 0\n      inWeight: 0.33333334\n      outWeight: 0.33333334\n    - serializedVersion: 3\n      time: 1\n      value: 1\n      inSlope: 1\n      outSlope: 0\n      tangentMode: 0\n      weightedMode: 0\n      inWeight: 0.33333334\n      outWeight: 0.33333334\n    m_PreInfinity: 2\n  minCurve:\n    serializedVersion: 2\n    m_Curve: []\n";
        let n = super::super::uyaml::parse_lines(&t.lines().collect::<Vec<_>>());
        let c = MinMaxCurve::from_yaml(n.at("m"));
        assert_eq!(c.mode, CurveMode::Curve);
        assert_eq!(c.max_curve.keys.len(), 2);
        assert!(close(c.evaluate(0.5, 0.0), 5.0));
    }

    #[test]
    fn unity4_two_constants_and_packed_gradient() {
        // Unity 4: no minScalar; the constants are the first key values times scalar.
        let n = crate::engine::uyaml::parse_lines(&[
            "m:",
            "  scalar: 3",
            "  maxCurve:",
            "    m_Curve:",
            "    - time: 0",
            "      value: 1",
            "  minCurve:",
            "    m_Curve:",
            "    - time: 0",
            "      value: 0.5",
            "  minMaxState: 3",
            "c:",
            "  scalar: 7",
            "  minMaxState: 0",
            "g:",
            "  key0:",
            "    serializedVersion: 2",
            "    rgba: 4278190335",
            "  key1:",
            "    serializedVersion: 2",
            "    rgba: 16711680",
            "  ctime0: 0",
            "  ctime1: 65535",
            "  atime0: 0",
            "  atime1: 65535",
            "  m_NumColorKeys: 2",
            "  m_NumAlphaKeys: 2",
        ]);
        let c = MinMaxCurve::from_yaml(n.at("m"));
        assert!(close(c.min_scalar, 1.5) && close(c.scalar, 3.0));
        assert!(close(c.evaluate(0.0, 0.5), 2.25));
        let k = MinMaxCurve::from_yaml(n.at("c"));
        assert!(close(k.evaluate(0.3, 0.9), 7.0) && close(k.min_scalar, 7.0));
        // 0xFF0000FF = opaque red, 0x00FF0000 = transparent blue.
        let g = Gradient::from_yaml(n.at("g"));
        let a = g.evaluate(0.0);
        let b = g.evaluate(1.0);
        assert!(close(a.x, 1.0) && close(a.z, 0.0) && close(a.w, 1.0), "{a:?}");
        assert!(close(b.x, 0.0) && close(b.z, 1.0) && close(b.w, 0.0), "{b:?}");
    }
}
