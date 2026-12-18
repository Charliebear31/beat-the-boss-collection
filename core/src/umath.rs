//! Unity.Mathematics (the game's build, 1.2.x) scalar functions and `noise`, with the same operation
//! order as the decompiled C# (juice/work/src-math). Vector ops there are per lane, so they are written
//! out per lane here. Unity's `math.sin/pow/sqrt(float)` cast to double and back; so do these.

#[inline] pub fn floor(x: f32) -> f32 { libm::floor(x as f64) as f32 }
#[inline] pub fn ceil(x: f32) -> f32 { libm::ceil(x as f64) as f32 }
#[inline] pub fn frac(x: f32) -> f32 { x - floor(x) }
#[inline] pub fn sqrt(x: f32) -> f32 { libm::sqrt(x as f64) as f32 }
#[inline] pub fn sin(x: f32) -> f32 { libm::sin(x as f64) as f32 }
#[inline] pub fn cos(x: f32) -> f32 { libm::cos(x as f64) as f32 }
#[inline] pub fn pow(x: f32, y: f32) -> f32 { libm::pow(x as f64, y as f64) as f32 }
#[inline] pub fn abs(x: f32) -> f32 { f32::from_bits(x.to_bits() & 0x7FFF_FFFF) }
#[inline] pub fn lerp(x: f32, y: f32, s: f32) -> f32 { x + s * (y - x) }

/// `math.min`: `!IsNaN(y) && !(x < y) ? y : x`.
#[inline] pub fn min(x: f32, y: f32) -> f32 { if !y.is_nan() && !(x < y) { y } else { x } }
/// `math.max`: `!IsNaN(y) && !(x > y) ? y : x`.
#[inline] pub fn max(x: f32, y: f32) -> f32 { if !y.is_nan() && !(x > y) { y } else { x } }
#[inline] pub fn mind(x: f64, y: f64) -> f64 { if !y.is_nan() && !(x < y) { y } else { x } }
#[inline] pub fn maxd(x: f64, y: f64) -> f64 { if !y.is_nan() && !(x > y) { y } else { x } }
#[inline] pub fn clampd(x: f64, a: f64, b: f64) -> f64 { maxd(a, mind(b, x)) }
#[inline] pub fn dot2(a: [f32; 2], b: [f32; 2]) -> f32 { a[0] * b[0] + a[1] * b[1] }
#[inline] pub fn length2(a: [f32; 2]) -> f32 { sqrt(dot2(a, a)) }
/// `math.distance(x, y)` = `length(y - x)`.
#[inline] pub fn distance2(x: [f32; 2], y: [f32; 2]) -> f32 { length2([y[0] - x[0], y[1] - x[1]]) }

/// UnityEngine.Mathf (managed parts).
pub mod mathf {
    #[inline] pub fn clamp01(v: f32) -> f32 { if v < 0.0 { 0.0 } else if v > 1.0 { 1.0 } else { v } }
    #[inline] pub fn sin(f: f32) -> f32 { libm::sin(f as f64) as f32 }
    #[inline] pub fn pow(f: f32, p: f32) -> f32 { libm::pow(f as f64, p as f64) as f32 }
    #[inline] pub fn min(a: f32, b: f32) -> f32 { if a < b { a } else { b } }
    #[inline] pub fn max(a: f32, b: f32) -> f32 { if a > b { a } else { b } }
    #[inline] pub fn floor_to_int(f: f32) -> i32 { crate::engine::clr::f64_to_i32(libm::floor(f as f64)) }
    #[inline] pub fn ceil_to_int(f: f32) -> i32 { crate::engine::clr::f64_to_i32(libm::ceil(f as f64)) }
}

pub mod noise {
    use super::*;

    #[inline] fn mod289(x: f32) -> f32 { x - floor(x * 0.0034602077) * 289.0 }
    #[inline] fn mod7(x: f32) -> f32 { x - floor(x * (1.0 / 7.0)) * 7.0 }
    #[inline] fn permute(x: f32) -> f32 { mod289((34.0 * x + 1.0) * x) }
    #[inline] fn taylor_inv_sqrt(r: f32) -> f32 { 1.7928429 - 0.85373473 * r }
    #[inline] fn fade(t: f32) -> f32 { t * t * t * (t * (t * 6.0 - 15.0) + 10.0) }

    /// `noise.cnoise(float2)`: classic Perlin noise.
    pub fn cnoise(p: [f32; 2]) -> f32 {
        let x = [
            mod289(floor(p[0]) + 0.0),
            mod289(floor(p[1]) + 0.0),
            mod289(floor(p[0]) + 1.0),
            mod289(floor(p[1]) + 1.0),
        ];
        let f = [frac(p[0]) - 0.0, frac(p[1]) - 0.0, frac(p[0]) - 1.0, frac(p[1]) - 1.0];
        let xzxz = [x[0], x[2], x[0], x[2]];
        let yyww = [x[1], x[1], x[3], x[3]];
        let fxzxz = [f[0], f[2], f[0], f[2]];
        let fyyww = [f[1], f[1], f[3], f[3]];
        let mut obj = [0f32; 4];
        let mut f6 = [0f32; 4];
        let mut obj2 = [0f32; 4];
        for i in 0..4 {
            obj[i] = frac(permute(permute(xzxz[i]) + yyww[i]) * (1.0 / 41.0)) * 2.0 - 1.0;
            f6[i] = abs(obj[i]) - 0.5;
            let f7 = floor(obj[i] + 0.5);
            obj2[i] = obj[i] - f7;
        }
        let mut g8 = [obj2[0], f6[0]];
        let mut g9 = [obj2[1], f6[1]];
        let mut g10 = [obj2[2], f6[2]];
        let mut g11 = [obj2[3], f6[3]];
        let n = [
            taylor_inv_sqrt(dot2(g8, g8)),
            taylor_inv_sqrt(dot2(g10, g10)),
            taylor_inv_sqrt(dot2(g9, g9)),
            taylor_inv_sqrt(dot2(g11, g11)),
        ];
        g8 = [g8[0] * n[0], g8[1] * n[0]];
        g10 = [g10[0] * n[1], g10[1] * n[1]];
        g9 = [g9[0] * n[2], g9[1] * n[2]];
        g11 = [g11[0] * n[3], g11[1] * n[3]];
        let x2 = dot2(g8, [fxzxz[0], fyyww[0]]);
        let x3 = dot2(g9, [fxzxz[1], fyyww[1]]);
        let y = dot2(g10, [fxzxz[2], fyyww[2]]);
        let y2 = dot2(g11, [fxzxz[3], fyyww[3]]);
        let f13 = [fade(f[0]), fade(f[1])];
        let f14 = [lerp(x2, x3, f13[0]), lerp(y, y2, f13[0])];
        let num = lerp(f14[0], f14[1], f13[1]);
        2.3 * num
    }

    /// `noise.cellular(float2)`: Worley noise, returns (F1, F2).
    pub fn cellular(p: [f32; 2]) -> [f32; 2] {
        let f5 = [mod289(floor(p[0])), mod289(floor(p[1]))];
        let obj = [frac(p[0]), frac(p[1])];
        let f6 = [-1.0f32, 0.0, 1.0];
        let f7 = [-0.5f32, 0.5, 1.5];
        let f8 = [permute(f5[0] + f6[0]), permute(f5[0] + f6[1]), permute(f5[0] + f6[2])];
        let row = |px: f32, ox: f32| -> [f32; 3] {
            let mut d = [0f32; 3];
            for i in 0..3 {
                let o = permute(px + f5[1] + f6[i]);
                let f9 = frac(o * (1.0 / 7.0)) - 0.42857143;
                let f10 = mod7(floor(o * (1.0 / 7.0))) * (1.0 / 7.0) - 0.42857143;
                let f11 = obj[0] + ox + 1.0 * f9;
                let f12 = obj[1] - f7[i] + 1.0 * f10;
                d[i] = f11 * f11 + f12 * f12;
            }
            d
        };
        let mut x = row(f8[0], 0.5);
        let mut y = row(f8[1], -0.5);
        let y2 = row(f8[2], -1.5);
        let vmin = |a: [f32; 3], b: [f32; 3]| [min(a[0], b[0]), min(a[1], b[1]), min(a[2], b[2])];
        let vmax = |a: [f32; 3], b: [f32; 3]| [max(a[0], b[0]), max(a[1], b[1]), max(a[2], b[2])];
        let x2 = vmin(x, y);
        y = vmax(x, y);
        y = vmin(y, y2);
        x = vmin(x2, y);
        y = vmax(x2, y);
        if !(x[0] < x[1]) { x.swap(0, 1); }
        if !(x[0] < x[2]) { x.swap(0, 2); }
        x[1] = min(x[1], y[1]);
        x[2] = min(x[2], y[2]);
        x[1] = min(x[1], x[2]);
        x[1] = min(x[1], y[0]);
        [sqrt(x[0]), sqrt(x[1])]
    }
}
