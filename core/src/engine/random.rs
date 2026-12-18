//! UnityEngine.Random, ported bit for bit from the native player of Juice Galaxy
//! (Unity 2021.3.45f2, UnityPlayer.dll x64). See RANDOM.md next to this file for the
//! native function addresses (RVAs) and how every detail was verified.
//!
//! Generator: Xorshift128 (Marsaglia), 4 x u32 state, seeded by InitState with
//! x = seed, y = x*1812433253+1, z = y*1812433253+1, w = z*1812433253+1.
//! Every float op below mirrors one SSE scalar instruction of the native code, in the
//! same order (no FMA, no reassociation); `v * 0.0` terms are kept on purpose because
//! the native code computes them (they only matter for -0.0 / NaN, but keep them).
//! cos/sin/pow go through libm plus a small fix-up table so the results equal the
//! native MSVC CRT functions (FMA3 path, which every CPU with FMA3 takes).

use glam::{Quat, Vec2, Vec3, Vec4};
use std::cell::Cell;

/// UnityEngine.Random.State: s0..s3 are the Xorshift128 words x, y, z, w (in memory order).
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Hash)]
#[repr(C)]
pub struct RandomState {
    pub s0: u32,
    pub s1: u32,
    pub s2: u32,
    pub s3: u32,
}

/// 1/8388607 rounded to f32 (bits 0x34000001), RVA 0x16E4F38 in .rdata.
const INV_23: f32 = f32::from_bits(0x3400_0001);
/// 2*pi as f32 (bits 0x40C90FDB), RVA 0x16E4F78.
const TWO_PI: f32 = f32::from_bits(0x40C9_0FDB);
/// 1/3 as f32 (bits 0x3EAAAAAB), RVA 0x16E4F4C.
const ONE_THIRD: f32 = f32::from_bits(0x3EAA_AAAB);
/// Quaternion length threshold of rotation (bits 0x3727C5AC, ~1e-5), RVA 0x17548C0.
const QUAT_EPS: f32 = f32::from_bits(0x3727_C5AC);

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct UnityRandom {
    pub x: u32,
    pub y: u32,
    pub z: u32,
    pub w: u32,
}

impl Default for UnityRandom {
    fn default() -> Self {
        UnityRandom::new(0)
    }
}

impl UnityRandom {
    /// Same as InitState(seed) on a fresh generator.
    pub fn new(seed: i32) -> Self {
        let mut r = UnityRandom { x: 0, y: 0, z: 0, w: 0 };
        r.init_state(seed);
        r
    }

    /// Random.InitState / set_seed (native RVA 0xBC490).
    pub fn init_state(&mut self, seed: i32) {
        let x = seed as u32;
        let y = x.wrapping_mul(1_812_433_253).wrapping_add(1);
        let z = y.wrapping_mul(1_812_433_253).wrapping_add(1);
        let w = z.wrapping_mul(1_812_433_253).wrapping_add(1);
        self.x = x;
        self.y = y;
        self.z = z;
        self.w = w;
    }

    /// Obsolete Random.seed getter (native RVA 0xBDAD0): returns the x word.
    pub fn seed(&self) -> i32 {
        self.x as i32
    }

    /// Random.state getter (native RVA 0xBC630): copies the 16 state bytes.
    pub fn state(&self) -> RandomState {
        RandomState { s0: self.x, s1: self.y, s2: self.z, s3: self.w }
    }

    /// Random.state setter (native RVA 0xBC900).
    pub fn set_state(&mut self, s: RandomState) {
        self.x = s.s0;
        self.y = s.s1;
        self.z = s.s2;
        self.w = s.s3;
    }

    /// One Xorshift128 step; returns the new w.
    #[inline]
    pub fn next_u32(&mut self) -> u32 {
        let t = self.x ^ (self.x << 11);
        self.x = self.y;
        self.y = self.z;
        self.z = self.w;
        self.w = self.w ^ (self.w >> 19) ^ t ^ (t >> 8);
        self.w
    }

    /// Random.value (native RVA 0xBCCD0): low 23 bits * (1/8388607); 0 and 1 inclusive.
    #[inline]
    pub fn value(&mut self) -> f32 {
        (self.next_u32() & 0x7F_FFFF) as f32 * INV_23
    }

    /// Random.Range(float, float) (native RVA 0xBCA20): (1-v)*max + v*min.
    #[inline]
    pub fn range_f32(&mut self, min: f32, max: f32) -> f32 {
        let v = self.value();
        (1.0 - v) * max + v * min
    }

    /// Random.Range(int, int) -> RandomRangeInt (native RVA 0xBCAD0).
    /// min < max: min + r % (max-min); min > max: min - r % (min-max); equal: min, no draw.
    /// All in wrapping u32 arithmetic (div is unsigned 32-bit).
    #[inline]
    pub fn range_i32(&mut self, min: i32, max: i32) -> i32 {
        if min < max {
            let r = self.next_u32();
            (min as u32).wrapping_add(r % (max.wrapping_sub(min) as u32)) as i32
        } else if min > max {
            let r = self.next_u32();
            (min as u32).wrapping_sub(r % (min.wrapping_sub(max) as u32)) as i32
        } else {
            min
        }
    }

    /// Random.onUnitSphere (native RVA 0xBD240 -> 0xFC800). Two draws:
    /// z = (1-v1)-v1, angle = (1-v2)*2pi + v2*0, r = sqrt(1-z*z), (cos*r, sin*r, z).
    pub fn on_unit_sphere(&mut self) -> Vec3 {
        let v1 = self.value();
        let v2 = self.value();
        let z = (1.0 - v1) - v1;
        let a = (1.0 - v2) * TWO_PI + v2 * 0.0;
        let r = sqrt(1.0 - z * z);
        Vec3::new(cos(a) * r, sin(a) * r, z)
    }

    /// Random.insideUnitSphere (native RVA 0xBCD40): onUnitSphere, then a third draw
    /// v3 scales it by powf(v3, 1/3).
    pub fn inside_unit_sphere(&mut self) -> Vec3 {
        let u = self.on_unit_sphere();
        let v3 = self.value();
        let f = pow_third(v3);
        Vec3::new(u.x * f, u.y * f, u.z * f)
    }

    /// Random.insideUnitCircle -> GetRandomUnitCircle (native RVA 0xBD0F0). Two draws:
    /// angle = (1-v1)*2pi + v1*0, r = (1-v2) + v2*0, (cos*sqrt r, sin*sqrt r).
    pub fn inside_unit_circle(&mut self) -> Vec2 {
        let v1 = self.value();
        let a = (1.0 - v1) * TWO_PI + v1 * 0.0;
        let c = cos(a);
        let s = sin(a);
        let v2 = self.value();
        let r = (1.0 - v2) + v2 * 0.0;
        let q = sqrt(r);
        Vec2::new(c * q, s * q)
    }

    /// Random.rotation (native RVA 0xBD480 -> 0xFC340). Four draws, each (1-v)-v in [-1,1]
    /// for x, y, z, w; normalised (identity when the length is < ~1e-5); negated when w < 0
    /// (via the dot with identity ((x*0 + y*0) + z*0) + w).
    pub fn rotation(&mut self) -> Quat {
        let v1 = self.value();
        let v2 = self.value();
        let v3 = self.value();
        let v4 = self.value();
        let mut x = (1.0 - v1) - v1;
        let mut y = (1.0 - v2) - v2;
        let mut z = (1.0 - v3) - v3;
        let mut w = (1.0 - v4) - v4;
        let sum = ((y * y + x * x) + z * z) + w * w;
        let len = sqrt(sum);
        if QUAT_EPS > len {
            x = 0.0;
            y = 0.0;
            z = 0.0;
            w = 1.0;
        } else {
            x /= len;
            y /= len;
            z /= len;
            w /= len;
        }
        fix_hemisphere(x, y, z, w)
    }

    /// Random.rotationUniform (native RVA 0xBD4F0 -> 0xFC5A0). Three draws:
    /// u = (1-v1) + v1*0, a1 = (1-v2)*2pi + v2*0, a2 = (1-v3)*2pi + v3*0,
    /// s1 = sqrt(1-u), s2 = sqrt(u), q = (sin a1*s1, cos a1*s1, sin a2*s2, cos a2*s2),
    /// negated when w < 0 (same dot test as rotation).
    pub fn rotation_uniform(&mut self) -> Quat {
        let v1 = self.value();
        let v2 = self.value();
        let v3 = self.value();
        let u = (1.0 - v1) + v1 * 0.0;
        let a1 = (1.0 - v2) * TWO_PI + v2 * 0.0;
        let a2 = (1.0 - v3) * TWO_PI + v3 * 0.0;
        let s1 = sqrt(1.0 - u);
        let s2 = sqrt(u);
        let x = sin(a1) * s1;
        let y = cos(a1) * s1;
        let z = sin(a2) * s2;
        let w = cos(a2) * s2;
        fix_hemisphere(x, y, z, w)
    }

    /// Random.ColorHSV() = ColorHSV(0,1, 0,1, 0,1, 1,1).
    pub fn color_hsv(&mut self) -> Vec4 {
        self.color_hsv_full(0.0, 1.0, 0.0, 1.0, 0.0, 1.0, 1.0, 1.0)
    }

    pub fn color_hsv_h(&mut self, hue_min: f32, hue_max: f32) -> Vec4 {
        self.color_hsv_full(hue_min, hue_max, 0.0, 1.0, 0.0, 1.0, 1.0, 1.0)
    }

    pub fn color_hsv_hs(&mut self, hue_min: f32, hue_max: f32, sat_min: f32, sat_max: f32) -> Vec4 {
        self.color_hsv_full(hue_min, hue_max, sat_min, sat_max, 0.0, 1.0, 1.0, 1.0)
    }

    pub fn color_hsv_hsv(
        &mut self,
        hue_min: f32,
        hue_max: f32,
        sat_min: f32,
        sat_max: f32,
        val_min: f32,
        val_max: f32,
    ) -> Vec4 {
        self.color_hsv_full(hue_min, hue_max, sat_min, sat_max, val_min, val_max, 1.0, 1.0)
    }

    /// Random.ColorHSV(8 args). Managed code (UnityEngine.CoreModule), not native:
    /// four Random.value draws in the order h, s, v, a, each through Mathf.Lerp
    /// (a + (b-a)*Clamp01(t)), then Color.HSVToRGB(h, s, v, hdr: true), then alpha.
    /// Returned as Vec4 (r, g, b, a). Evaluated in f32 (see RANDOM.md: Mono may keep
    /// intermediates wider; Juice Galaxy never calls ColorHSV).
    #[allow(clippy::too_many_arguments)]
    pub fn color_hsv_full(
        &mut self,
        hue_min: f32,
        hue_max: f32,
        sat_min: f32,
        sat_max: f32,
        val_min: f32,
        val_max: f32,
        alpha_min: f32,
        alpha_max: f32,
    ) -> Vec4 {
        let h = lerp(hue_min, hue_max, self.value());
        let s = lerp(sat_min, sat_max, self.value());
        let v = lerp(val_min, val_max, self.value());
        let mut c = hsv_to_rgb(h, s, v);
        c.w = lerp(alpha_min, alpha_max, self.value());
        c
    }
}

/// Native tail of rotation / rotationUniform: dot(q, identity) computed as
/// ((x*0 + y*0) + z*0) + w; if 0 > dot every component's sign bit is flipped.
#[inline]
fn fix_hemisphere(x: f32, y: f32, z: f32, w: f32) -> Quat {
    let dot = ((x * 0.0 + y * 0.0) + z * 0.0) + w;
    if 0.0 > dot {
        Quat::from_xyzw(-x, -y, -z, -w)
    } else {
        Quat::from_xyzw(x, y, z, w)
    }
}

#[inline]
fn lerp(a: f32, b: f32, t: f32) -> f32 {
    let t = if t < 0.0 {
        0.0
    } else if t > 1.0 {
        1.0
    } else {
        t
    };
    a + (b - a) * t
}

/// UnityEngine.Color.HSVToRGB(H, S, V, hdr: true) from UnityEngine.CoreModule.dll.
fn hsv_to_rgb(h: f32, s: f32, v: f32) -> Vec4 {
    let mut c = Vec4::new(1.0, 1.0, 1.0, 1.0);
    if s == 0.0 {
        c.x = v;
        c.y = v;
        c.z = v;
    } else if v == 0.0 {
        c.x = 0.0;
        c.y = 0.0;
        c.z = 0.0;
    } else {
        c.x = 0.0;
        c.y = 0.0;
        c.z = 0.0;
        let num = h * 6.0;
        let num2 = libm::floorf(num) as i32;
        let num3 = num - num2 as f32;
        let num4 = v * (1.0 - s);
        let num5 = v * (1.0 - s * num3);
        let num6 = v * (1.0 - s * (1.0 - num3));
        match num2 {
            0 | 6 => {
                c.x = v;
                c.y = num6;
                c.z = num4;
            }
            1 => {
                c.x = num5;
                c.y = v;
                c.z = num4;
            }
            2 => {
                c.x = num4;
                c.y = v;
                c.z = num6;
            }
            3 => {
                c.x = num4;
                c.y = num5;
                c.z = v;
            }
            4 => {
                c.x = num6;
                c.y = num4;
                c.z = v;
            }
            5 | -1 => {
                c.x = v;
                c.y = num4;
                c.z = num5;
            }
            _ => {}
        }
    }
    c
}

// ---- math: the statically linked MSVC CRT cosf / sinf / powf of UnityPlayer.dll ----
//
// The CRT picks an FMA3 code path when the CPU has FMA3 (flag at RVA 0x1BB181C, set by
// CRT startup); every PC that runs the game in practice has it, so the FMA3 paths are
// ported here, op for op, in f64 with libm::fma for each vfmadd (software fma, exact
// on every target). The SSE2 fallback path differs from the FMA3 path in 5 of 2^23
// cos inputs reachable from Random (see RANDOM.md); it is not ported.
// libm::cosf / sinf / powf are NOT bit-equal to the CRT (0.15% / 0.15% / 10% of the
// Random inputs differ), which is why these ports exist.

#[inline]
fn sqrt(x: f32) -> f32 {
    // sqrtss is correctly rounded, so is libm::sqrtf. The native code calls the CRT
    // sqrtf only for negative inputs (error path), which Random never produces.
    libm::sqrtf(x)
}

#[inline]
fn fma(a: f64, b: f64, c: f64) -> f64 {
    libm::fma(a, b, c)
}

const SIGN64: u64 = 0x8000_0000_0000_0000;
const PIO4_BITS: u64 = 0x3FE9_21FB_5444_2D18; // pi/4
const TWO_OVER_PI: f64 = f64::from_bits(0x3FE4_5F30_6DC9_C883);
const PIO2_HI: f64 = f64::from_bits(0x3FF9_21FB_5440_0000);
const PIO2_LO: f64 = f64::from_bits(0x3DD0_B461_1A62_6331);
// cos polynomial (RVA 0x1935B08..0x1935B20) and sin polynomial (RVA 0x1935B30..0x1935B48)
const C1: f64 = f64::from_bits(0x3FA5_5555_5555_5555);
const C2: f64 = f64::from_bits(0xBF56_C16C_16C1_6C16);
const C3: f64 = f64::from_bits(0x3EFA_01A0_1A01_A019);
const C4: f64 = f64::from_bits(0xBE92_7E4F_B778_9F5C);
const S1: f64 = f64::from_bits(0xBFC5_5555_5555_5555);
const S2: f64 = f64::from_bits(0x3F81_1111_1111_1111);
const S3: f64 = f64::from_bits(0xBF2A_01A0_1A01_A01A);
const S4: f64 = f64::from_bits(0x3EC7_1DE3_A556_C734);

/// Cody-Waite reduction shared by cosf/sinf FMA3 paths: n = trunc(|x|*2/pi + 0.5),
/// r = fma(-n, pi/2 hi, |x|) - n * pi/2 lo. Returns (r, n & 3).
#[inline]
fn reduce(ax: f64) -> (f64, u64) {
    let n = fma(ax, TWO_OVER_PI, 0.5) as i32;
    let dn = n as f64;
    let hi = fma(-dn, PIO2_HI, ax);
    let lo = dn * PIO2_LO;
    (hi - lo, (n as i64 as u64) & 3)
}

#[inline]
fn sin_poly(r: f64) -> f64 {
    let x2 = r * r;
    let mut p = fma(x2, S4, S3);
    p = fma(x2, p, S2);
    p = fma(x2, p, S1);
    let x3 = r * x2;
    fma(p, x3, r)
}

/// cos polynomial; `fused_head` selects sinf's variant (1 + x2*-0.5 fused) over
/// cosf's (1 - x2*0.5 with a separate multiply).
#[inline]
fn cos_poly(r: f64, fused_head: bool) -> f64 {
    let x2 = r * r;
    let t = if fused_head { fma(x2, -0.5, 1.0) } else { 1.0 - x2 * 0.5 };
    let mut p = fma(x2, C4, C3);
    p = fma(x2, p, C2);
    p = fma(x2, p, C1);
    let x4 = x2 * x2;
    fma(p, x4, t)
}

/// cosf as the native code computes it (UnityPlayer.dll RVA 0x166DB30, FMA3 path 0x166DE10).
pub fn cos(x: f32) -> f32 {
    if x.to_bits() & 0x7F80_0000 == 0x7F80_0000 {
        return x - x; // NaN / Inf: the CRT error path returns NaN
    }
    let xd = x as f64;
    let ab = xd.to_bits() & !SIGN64;
    if ab > PIO4_BITS {
        if ab >= 0x41E9_21FB_6000_0000 {
            // Huge arguments: the CRT does Payne-Hanek (not ported, unreachable from Random).
            return libm::cosf(x);
        }
        let (r, n) = reduce(f64::from_bits(ab));
        let res = if n & 1 == 1 { sin_poly(r) } else { cos_poly(r, false) };
        let sign = ((n + 1) >> 1) << 63;
        f64::from_bits(res.to_bits() ^ sign) as f32
    } else if ab >= 0x3F80_0000_0000_0000 {
        cos_poly(xd, false) as f32
    } else if ab >= 0x3F20_0000_0000_0000 {
        fma(-xd, xd * 0.5, 1.0) as f32
    } else {
        1.0
    }
}

/// sinf as the native code computes it (UnityPlayer.dll RVA 0x166EF00, FMA3 path 0x166F2A0).
pub fn sin(x: f32) -> f32 {
    if x.to_bits() & 0x7F80_0000 == 0x7F80_0000 {
        return x - x;
    }
    let xd = x as f64;
    let ab = xd.to_bits() & !SIGN64;
    if ab > PIO4_BITS {
        if ab >= 0x4170_008A_C000_0000 {
            return libm::sinf(x); // Payne-Hanek range (not ported, unreachable from Random)
        }
        let (r, n) = reduce(f64::from_bits(ab));
        let mut res = if n & 1 == 1 { cos_poly(r, true) } else { sin_poly(r) };
        // native: flip when n is not 2/3, flip again when x is not negative
        if n != 2 && n != 3 {
            res = f64::from_bits(res.to_bits() ^ SIGN64);
        }
        let xsign_inv = !xd.to_bits() & SIGN64;
        res = f64::from_bits(res.to_bits() ^ xsign_inv);
        res as f32
    } else if ab >= 0x3F80_0000_0000_0000 {
        sin_poly(xd) as f32
    } else if ab >= 0x3F20_0000_0000_0000 {
        let x3 = (xd * xd) * xd;
        fma(-x3, f64::from_bits(0x3FC5_5555_5555_5555), xd) as f32
    } else {
        x
    }
}

// powf tables (RVAs 0x1935D50 = 1/F, 0x192F320 = log(2F), 0x1935B50 = 2^(j/64)).
const POW_INV: [u64; 257] = [
    0x4000000000000000, 0x3FFFE01FE01FE020, 0x3FFFC07F01FC07F0, 0x3FFFA11CAA01FA12,
    0x3FFF81F81F81F820, 0x3FFF6310ACA0DBB5, 0x3FFF44659E4A4271, 0x3FFF25F644230AB5,
    0x3FFF07C1F07C1F08, 0x3FFEE9C7F8458E02, 0x3FFECC07B301ECC0, 0x3FFEAE807ABA01EB,
    0x3FFE9131ABF0B767, 0x3FFE741AA59750E4, 0x3FFE573AC901E574, 0x3FFE3A9179DC1A73,
    0x3FFE1E1E1E1E1E1E, 0x3FFE01E01E01E01E, 0x3FFDE5D6E3F8868A, 0x3FFDCA01DCA01DCA,
    0x3FFDAE6076B981DB, 0x3FFD92F2231E7F8A, 0x3FFD77B654B82C34, 0x3FFD5CAC807572B2,
    0x3FFD41D41D41D41D, 0x3FFD272CA3FC5B1A, 0x3FFD0CB58F6EC074, 0x3FFCF26E5C44BFC6,
    0x3FFCD85689039B0B, 0x3FFCBE6D9601CBE7, 0x3FFCA4B3055EE191, 0x3FFC8B265AFB8A42,
    0x3FFC71C71C71C71C, 0x3FFC5894D10D4986, 0x3FFC3F8F01C3F8F0, 0x3FFC26B5392EA01C,
    0x3FFC0E070381C0E0, 0x3FFBF583EE868D8B, 0x3FFBDD2B899406F7, 0x3FFBC4FD65883E7B,
    0x3FFBACF914C1BAD0, 0x3FFB951E2B18FF23, 0x3FFB7D6C3DDA338B, 0x3FFB65E2E3BEEE05,
    0x3FFB4E81B4E81B4F, 0x3FFB37484AD806CE, 0x3FFB2036406C80D9, 0x3FFB094B31D922A4,
    0x3FFAF286BCA1AF28, 0x3FFADBE87F94905E, 0x3FFAC5701AC5701B, 0x3FFAAF1D2F87EBFD,
    0x3FFA98EF606A63BE, 0x3FFA82E65130E159, 0x3FFA6D01A6D01A6D, 0x3FFA574107688A4A,
    0x3FFA41A41A41A41A, 0x3FFA2C2A87C51CA0, 0x3FFA16D3F97A4B02, 0x3FFA01A01A01A01A,
    0x3FF9EC8E951033D9, 0x3FF9D79F176B682D, 0x3FF9C2D14EE4A102, 0x3FF9AE24EA5510DA,
    0x3FF999999999999A, 0x3FF9852F0D8EC0FF, 0x3FF970E4F80CB872, 0x3FF95CBB0BE377AE,
    0x3FF948B0FCD6E9E0, 0x3FF934C67F9B2CE6, 0x3FF920FB49D0E229, 0x3FF90D4F120190D5,
    0x3FF8F9C18F9C18FA, 0x3FF8E6527AF1373F, 0x3FF8D3018D3018D3, 0x3FF8BFCE8062FF3A,
    0x3FF8ACB90F6BF3AA, 0x3FF899C0F601899C, 0x3FF886E5F0ABB04A, 0x3FF87427BCC092B9,
    0x3FF8618618618618, 0x3FF84F00C2780614, 0x3FF83C977AB2BEDD, 0x3FF82A4A0182A4A0,
    0x3FF8181818181818, 0x3FF8060180601806, 0x3FF7F405FD017F40, 0x3FF7E225515A4F1D,
    0x3FF7D05F417D05F4, 0x3FF7BEB3922E017C, 0x3FF7AD2208E0ECC3, 0x3FF79BAA6BB6398B,
    0x3FF78A4C8178A4C8, 0x3FF77908119AC60D, 0x3FF767DCE434A9B1, 0x3FF756CAC201756D,
    0x3FF745D1745D1746, 0x3FF734F0C541FE8D, 0x3FF724287F46DEBC, 0x3FF713786D9C7C09,
    0x3FF702E05C0B8170, 0x3FF6F26016F26017, 0x3FF6E1F76B4337C7, 0x3FF6D1A62681C861,
    0x3FF6C16C16C16C17, 0x3FF6B1490AA31A3D, 0x3FF6A13CD1537290, 0x3FF691473A88D0C0,
    0x3FF6816816816817, 0x3FF6719F3601671A, 0x3FF661EC6A5122F9, 0x3FF6524F853B4AA3,
    0x3FF642C8590B2164, 0x3FF63356B88AC0DE, 0x3FF623FA77016240, 0x3FF614B36831AE94,
    0x3FF6058160581606, 0x3FF5F66434292DFC, 0x3FF5E75BB8D015E7, 0x3FF5D867C3ECE2A5,
    0x3FF5C9882B931057, 0x3FF5BABCC647FA91, 0x3FF5AC056B015AC0, 0x3FF59D61F123CCAA,
    0x3FF58ED2308158ED, 0x3FF5805601580560, 0x3FF571ED3C506B3A, 0x3FF56397BA7C52E2,
    0x3FF5555555555555, 0x3FF54725E6BB82FE, 0x3FF5390948F40FEB, 0x3FF52AFF56A8054B,
    0x3FF51D07EAE2F815, 0x3FF50F22E111C4C5, 0x3FF5015015015015, 0x3FF4F38F62DD4C9B,
    0x3FF4E5E0A72F0539, 0x3FF4D843BEDC2C4C, 0x3FF4CAB88725AF6E, 0x3FF4BD3EDDA68FE1,
    0x3FF4AFD6A052BF5B, 0x3FF4A27FAD76014A, 0x3FF49539E3B2D067, 0x3FF4880522014880,
    0x3FF47AE147AE147B, 0x3FF46DCE34596066, 0x3FF460CBC7F5CF9A, 0x3FF453D9E2C776CA,
    0x3FF446F86562D9FB, 0x3FF43A2730ABEE4D, 0x3FF42D6625D51F87, 0x3FF420B5265E5951,
    0x3FF4141414141414, 0x3FF40782D10E6566, 0x3FF3FB013FB013FB, 0x3FF3EE8F42A5AF07,
    0x3FF3E22CBCE4A902, 0x3FF3D5D991AA75C6, 0x3FF3C995A47BABE7, 0x3FF3BD60D9232955,
    0x3FF3B13B13B13B14, 0x3FF3A524387AC822, 0x3FF3991C2C187F63, 0x3FF38D22D366088E,
    0x3FF3813813813814, 0x3FF3755BD1C945EE, 0x3FF3698DF3DE0748, 0x3FF35DCE5F9F2AF8,
    0x3FF3521CFB2B78C1, 0x3FF34679ACE01346, 0x3FF33AE45B57BCB2, 0x3FF32F5CED6A1DFA,
    0x3FF323E34A2B10BF, 0x3FF3187758E9EBB6, 0x3FF30D190130D190, 0x3FF301C82AC40260,
    0x3FF2F684BDA12F68, 0x3FF2EB4EA1FED14B, 0x3FF2E025C04B8097, 0x3FF2D50A012D50A0,
    0x3FF2C9FB4D812CA0, 0x3FF2BEF98E5A3711, 0x3FF2B404AD012B40, 0x3FF2A91C92F3C105,
    0x3FF29E4129E4129E, 0x3FF293725BB804A5, 0x3FF288B01288B013, 0x3FF27DFA38A1CE4D,
    0x3FF27350B8812735, 0x3FF268B37CD60127, 0x3FF25E22708092F1, 0x3FF2539D7E9177B2,
    0x3FF2492492492492, 0x3FF23EB79717605B, 0x3FF23456789ABCDF, 0x3FF22A0122A0122A,
    0x3FF21FB78121FB78, 0x3FF21579804855E6, 0x3FF20B470C67C0D9, 0x3FF2012012012012,
    0x3FF1F7047DC11F70, 0x3FF1ECF43C7FB84C, 0x3FF1E2EF3B3FB874, 0x3FF1D8F5672E4ABD,
    0x3FF1CF06ADA2811D, 0x3FF1C522FC1CE059, 0x3FF1BB4A4046ED29, 0x3FF1B17C67F2BAE3,
    0x3FF1A7B9611A7B96, 0x3FF19E0119E0119E, 0x3FF19453808CA29C, 0x3FF18AB083902BDB,
    0x3FF1811811811812, 0x3FF1778A191BD684, 0x3FF16E0689427379, 0x3FF1648D50FC3201,
    0x3FF15B1E5F75270D, 0x3FF151B9A3FDD5C9, 0x3FF1485F0E0ACD3B, 0x3FF13F0E8D344724,
    0x3FF135C81135C811, 0x3FF12C8B89EDC0AC, 0x3FF12358E75D3033, 0x3FF11A3019A74826,
    0x3FF1111111111111, 0x3FF107FBBE011080, 0x3FF0FEF010FEF011, 0x3FF0F5EDFAB325A2,
    0x3FF0ECF56BE69C90, 0x3FF0E40655826011, 0x3FF0DB20A88F4696, 0x3FF0D24456359E3A,
    0x3FF0C9714FBCDA3B, 0x3FF0C0A7868B4171, 0x3FF0B7E6EC259DC8, 0x3FF0AF2F722EECB5,
    0x3FF0A6810A6810A7, 0x3FF09DDBA6AF8360, 0x3FF0953F39010954, 0x3FF08CABB37565E2,
    0x3FF0842108421084, 0x3FF07B9F29B8EAE2, 0x3FF073260A47F7C6, 0x3FF06AB59C7912FB,
    0x3FF0624DD2F1A9FC, 0x3FF059EEA0727586, 0x3FF05197F7D73404, 0x3FF04949CC1664C5,
    0x3FF0410410410410, 0x3FF038C6B78247FC, 0x3FF03091B51F5E1A, 0x3FF02864FC7729E9,
    0x3FF0204081020408, 0x3FF0182436517A37, 0x3FF0101010101010, 0x3FF0080402010080,
    0x3FF0000000000000,
];
const POW_LOG: [u64; 257] = [
    0x0000000000000000, 0x3F6FF00AA2B10BC0, 0x3F7FE02A6B106789, 0x3F87DC475F810A77,
    0x3F8FC0A8B0FC03E4, 0x3F93CEA44346A575, 0x3F97B91B07D5B11B, 0x3F9B9FC027AF9198,
    0x3F9F829B0E783300, 0x3FA1B0D98923D980, 0x3FA39E87B9FEBD60, 0x3FA58A5BAFC8E4D5,
    0x3FA77458F632DCFC, 0x3FA95C830EC8E3EB, 0x3FAB42DD711971BF, 0x3FAD276B8ADB0B52,
    0x3FAF0A30C01162A6, 0x3FB075983598E471, 0x3FB16536EEA37AE1, 0x3FB253F62F0A1417,
    0x3FB341D7961BD1D1, 0x3FB42EDCBEA646F0, 0x3FB51B073F06183F, 0x3FB60658A93750C4,
    0x3FB6F0D28AE56B4C, 0x3FB7DA766D7B12CD, 0x3FB8C345D6319B21, 0x3FB9AB42462033AD,
    0x3FBA926D3A4AD563, 0x3FBB78C82BB0EDA1, 0x3FBC5E548F5BC743, 0x3FBD4313D66CB35D,
    0x3FBE27076E2AF2E6, 0x3FBF0A30C01162A6, 0x3FBFEC9131DBEABB, 0x3FC0671512CA596E,
    0x3FC0D77E7CD08E59, 0x3FC14785846742AC, 0x3FC1B72AD52F67A0, 0x3FC2266F190A5ACB,
    0x3FC29552F81FF523, 0x3FC303D718E47FD3, 0x3FC371FC201E8F74, 0x3FC3DFC2B0ECC62A,
    0x3FC44D2B6CCB7D1E, 0x3FC4BA36F39A55E5, 0x3FC526E5E3A1B438, 0x3FC59338D9982086,
    0x3FC5FF3070A793D4, 0x3FC66ACD4272AD51, 0x3FC6D60FE719D21D, 0x3FC740F8F54037A5,
    0x3FC7AB890210D909, 0x3FC815C0A14357EB, 0x3FC87FA06520C911, 0x3FC8E928DE886D41,
    0x3FC9525A9CF456B4, 0x3FC9BB362E7DFB83, 0x3FCA23BC1FE2B563, 0x3FCA8BECFC882F19,
    0x3FCAF3C94E80BFF3, 0x3FCB5B519E8FB5A4, 0x3FCBC286742D8CD6, 0x3FCC2968558C18C1,
    0x3FCC8FF7C79A9A22, 0x3FCCF6354E09C5DC, 0x3FCD5C216B4FBB91, 0x3FCDC1BCA0ABEC7D,
    0x3FCE27076E2AF2E6, 0x3FCE8C0252AA5A60, 0x3FCEF0ADCBDC5936, 0x3FCF550A564B7B37,
    0x3FCFB9186D5E3E2B, 0x3FD00E6C45AD501D, 0x3FD0402594B4D041, 0x3FD071B85FCD590D,
    0x3FD0A324E27390E3, 0x3FD0D46B579AB74B, 0x3FD1058BF9AE4AD5, 0x3FD136870293A8B0,
    0x3FD1675CABABA60E, 0x3FD1980D2DD4236F, 0x3FD1C898C16999FB, 0x3FD1F8FF9E48A2F3,
    0x3FD22941FBCF7966, 0x3FD2596010DF763A, 0x3FD2895A13DE86A3, 0x3FD2B9303AB89D25,
    0x3FD2E8E2BAE11D31, 0x3FD31871C9544185, 0x3FD347DD9A987D55, 0x3FD3772662BFD85B,
    0x3FD3A64C556945EA, 0x3FD3D54FA5C1F710, 0x3FD404308686A7E4, 0x3FD432EF2A04E814,
    0x3FD4618BC21C5EC2, 0x3FD49006804009D1, 0x3FD4BE5F957778A1, 0x3FD4EC973260026A,
    0x3FD51AAD872DF82D, 0x3FD548A2C3ADD263, 0x3FD5767717455A6C, 0x3FD5A42AB0F4CFE2,
    0x3FD5D1BDBF5809CA, 0x3FD5FF3070A793D4, 0x3FD62C82F2B9C795, 0x3FD659B57303E1F3,
    0x3FD686C81E9B14AF, 0x3FD6B3BB2235943E, 0x3FD6E08EAA2BA1E4, 0x3FD70D42E2789236,
    0x3FD739D7F6BBD007, 0x3FD7664E1239DBCF, 0x3FD792A55FDD47A2, 0x3FD7BEDE0A37AFC0,
    0x3FD7EAF83B82AFC3, 0x3FD816F41DA0D496, 0x3FD842D1DA1E8B17, 0x3FD86E919A330BA0,
    0x3FD89A3386C1425B, 0x3FD8C5B7C858B48B, 0x3FD8F11E873662C7, 0x3FD91C67EB45A83E,
    0x3FD947941C2116FB, 0x3FD972A341135158, 0x3FD99D958117E08B, 0x3FD9C86B02DC0863,
    0x3FD9F323ECBF984C, 0x3FDA1DC064D5B995, 0x3FDA484090E5BB0A, 0x3FDA72A4966BD9EA,
    0x3FDA9CEC9A9A084A, 0x3FDAC718C258B0E4, 0x3FDAF1293247786B, 0x3FDB1B1E0EBDFC5B,
    0x3FDB44F77BCC8F63, 0x3FDB6EB59D3CF35E, 0x3FDB9858969310FB, 0x3FDBC1E08B0DAD0A,
    0x3FDBEB4D9DA71B7C, 0x3FDC149FF115F027, 0x3FDC3DD7A7CDAD4D, 0x3FDC66F4E3FF6FF8,
    0x3FDC8FF7C79A9A22, 0x3FDCB8E0744D7ACA, 0x3FDCE1AF0B85F3EB, 0x3FDD0A63AE721E64,
    0x3FDD32FE7E00EBD5, 0x3FDD5B7F9AE2C684, 0x3FDD83E7258A2F3E, 0x3FDDAC353E2C5954,
    0x3FDDD46A04C1C4A1, 0x3FDDFC859906D5B5, 0x3FDE24881A7C6C26, 0x3FDE4C71A8687704,
    0x3FDE744261D68788, 0x3FDE9BFA659861F5, 0x3FDEC399D2468CC0, 0x3FDEEB20C640DDF4,
    0x3FDF128F5FAF06ED, 0x3FDF39E5BC811E5C, 0x3FDF6123FA7028AC, 0x3FDF884A36FE9EC2,
    0x3FDFAF588F78F31F, 0x3FDFD64F20F61572, 0x3FDFFD2E0857F498, 0x3FE011FAB125FF8A,
    0x3FE02552A5A5D0FF, 0x3FE0389EEFCE633B, 0x3FE04BDF9DA926D2, 0x3FE05F14BD26459C,
    0x3FE0723E5C1CDF40, 0x3FE0855C884B450E, 0x3FE0986F4F573521, 0x3FE0AB76BECE14D2,
    0x3FE0BE72E4252A83, 0x3FE0D163CCB9D6B8, 0x3FE0E44985D1CC8C, 0x3FE0F7241C9B497D,
    0x3FE109F39E2D4C97, 0x3FE11CB81787CCF8, 0x3FE12F719593EFBC, 0x3FE1422025243D45,
    0x3FE154C3D2F4D5EA, 0x3FE1675CABABA60E, 0x3FE179EABBD899A1, 0x3FE18C6E0FF5CF06,
    0x3FE19EE6B467C96F, 0x3FE1B154B57DA29F, 0x3FE1C3B81F713C25, 0x3FE1D610FE677003,
    0x3FE1E85F5E7040D0, 0x3FE1FAA34B87094C, 0x3FE20CDCD192AB6E, 0x3FE21F0BFC65BEEC,
    0x3FE23130D7BEBF43, 0x3FE2434B6F483934, 0x3FE2555BCE98F7CB, 0x3FE26762013430E0,
    0x3FE2795E1289B11B, 0x3FE28B500DF60783, 0x3FE29D37FEC2B08B, 0x3FE2AF15F02640AD,
    0x3FE2C0E9ED448E8C, 0x3FE2D2B4012EDC9E, 0x3FE2E47436E40268, 0x3FE2F62A99509546,
    0x3FE307D7334F10BE, 0x3FE3197A0FA7FE6A, 0x3FE32B1339121D71, 0x3FE33CA2BA328995,
    0x3FE34E289D9CE1D3, 0x3FE35FA4EDD36EA0, 0x3FE37117B54747B6, 0x3FE38280FE58797F,
    0x3FE393E0D3562A1A, 0x3FE3A5373E7EBDFA, 0x3FE3B68449FFFC23, 0x3FE3C7C7FFF73206,
    0x3FE3D9026A7156FB, 0x3FE3EA33936B2F5C, 0x3FE3FB5B84D16F42, 0x3FE40C7A4880DCE9,
    0x3FE41D8FE84672AE, 0x3FE42E9C6DDF80BF, 0x3FE43F9FE2F9CE67, 0x3FE4509A5133BB0A,
    0x3FE4618BC21C5EC2, 0x3FE472743F33AAAD, 0x3FE48353D1EA88DF, 0x3FE4942A83A2FC07,
    0x3FE4A4F85DB03EBB, 0x3FE4B5BD6956E274, 0x3FE4C679AFCCEE3A, 0x3FE4D72D3A39FD00,
    0x3FE4E7D811B75BB1, 0x3FE4F87A3F5026E9, 0x3FE50913CC01686B, 0x3FE519A4C0BA3446,
    0x3FE52A2D265BC5AB, 0x3FE53AAD05B99B7D, 0x3FE54B2467999498, 0x3FE55B9354B40BCD,
    0x3FE56BF9D5B3F399, 0x3FE57C57F336F191, 0x3FE58CADB5CD7989, 0x3FE59CFB25FAE87E,
    0x3FE5AD404C359F2D, 0x3FE5BD7D30E71C73, 0x3FE5CDB1DC6C1765, 0x3FE5DDDE57149923,
    0x3FE5EE02A9241675, 0x3FE5FE1EDAD18919, 0x3FE60E32F44788D9, 0x3FE61E3EFDA46467,
    0x3FE62E42FEFA39EF,
];
const POW_EXP: [u64; 64] = [
    0x3FF0000000000000, 0x3FF02C9A3E778061, 0x3FF059B0D3158574, 0x3FF0874518759BC8,
    0x3FF0B5586CF9890F, 0x3FF0E3EC32D3D1A2, 0x3FF11301D0125B51, 0x3FF1429AAEA92DE0,
    0x3FF172B83C7D517B, 0x3FF1A35BEB6FCB75, 0x3FF1D4873168B9AA, 0x3FF2063B88628CD6,
    0x3FF2387A6E756238, 0x3FF26B4565E27CDD, 0x3FF29E9DF51FDEE1, 0x3FF2D285A6E4030B,
    0x3FF306FE0A31B715, 0x3FF33C08B26416FF, 0x3FF371A7373AA9CB, 0x3FF3A7DB34E59FF7,
    0x3FF3DEA64C123422, 0x3FF4160A21F72E2A, 0x3FF44E086061892D, 0x3FF486A2B5C13CD0,
    0x3FF4BFDAD5362A27, 0x3FF4F9B2769D2CA7, 0x3FF5342B569D4F82, 0x3FF56F4736B527DA,
    0x3FF5AB07DD485429, 0x3FF5E76F15AD2148, 0x3FF6247EB03A5585, 0x3FF6623882552225,
    0x3FF6A09E667F3BCD, 0x3FF6DFB23C651A2F, 0x3FF71F75E8EC5F74, 0x3FF75FEB564267C9,
    0x3FF7A11473EB0187, 0x3FF7E2F336CF4E62, 0x3FF82589994CCE13, 0x3FF868D99B4492ED,
    0x3FF8ACE5422AA0DB, 0x3FF8F1AE99157736, 0x3FF93737B0CDC5E5, 0x3FF97D829FDE4E50,
    0x3FF9C49182A3F090, 0x3FFA0C667B5DE565, 0x3FFA5503B23E255D, 0x3FFA9E6B5579FDBF,
    0x3FFAE89F995AD3AD, 0x3FFB33A2B84F15FB, 0x3FFB7F76F2FB5E47, 0x3FFBCC1E904BC1D2,
    0x3FFC199BDD85529C, 0x3FFC67F12E57D14B, 0x3FFCB720DCEF9069, 0x3FFD072D4A07897C,
    0x3FFD5818DCFBA487, 0x3FFDA9E603DB3285, 0x3FFDFC97337B9B5F, 0x3FFE502EE78B3FF6,
    0x3FFEA4AFA2A490DA, 0x3FFEFA1BEE615A27, 0x3FFF50765B6E4540, 0x3FFFA7C1819E90D8,
];
const LN2: f64 = f64::from_bits(0x3FE6_2E42_FEFA_39EF);
const INV_LN2_64: f64 = f64::from_bits(0x4057_1547_652B_82FE); // 64/ln2
const LN2_64: f64 = f64::from_bits(0x3F86_2E42_FEFA_39EF); // ln2/64
const THIRD64: f64 = f64::from_bits(0x3FD5_5555_5555_5555);
const SIXTH64: f64 = f64::from_bits(0x3FC5_5555_5555_5555);
// near-1 log series (RVA 0x192F2B0 / 0x192F2B8 / 0x192F2C0 / 0x192F2C8)
const L_A1: f64 = f64::from_bits(0x3F89_9999_99BA_C6D4);
const L_B1: f64 = f64::from_bits(0x3F3C_8034_C85D_FFF0);
const L_A0: f64 = f64::from_bits(0x3FB5_5555_5555_54E6);
const L_B0: f64 = f64::from_bits(0x3F62_4923_07F1_519F);

/// Round half to even like cvtpd2dq under the default MXCSR.
#[inline]
fn rint_i32(k: f64) -> i32 {
    libm::rint(k) as i32
}

#[inline]
fn exp_scale(res: f64, n: i32) -> f64 {
    f64::from_bits(res.to_bits().wrapping_add(((n >> 6) as i64 as u64) << 52))
}

/// powf for x > 0 (or +0) and finite y with |y| not in {0, 1} handled like the CRT
/// (UnityPlayer.dll RVA 0x166E030, FMA3 path 0x166E796). Other inputs use libm (the CRT
/// special cases are not ported; Random only calls powf(v in [0,1], 1/3)).
pub fn powf(x: f32, y: f32) -> f32 {
    let xb = x.to_bits();
    let yab = y.to_bits() & 0x7FFF_FFFF;
    if (xb as i32) <= 0 || xb >= 0x7F80_0000 || yab >= 0x7F80_0000 || yab == 0 || yab == 0x3F80_0000 {
        if xb == 0 && y > 0.0 {
            return 0.0; // matches the CRT for +0 and non-integer or even y
        }
        return libm::powf(x, y);
    }
    let yd = y as f64;
    let xd = x as f64;
    let d = xd - 1.0;
    let use_main = (xb as i32) >= 0x3F88_0000 || (d.to_bits() & !SIGN64) >= 0x3FB0_0000_0000_0000;
    if use_main {
        // log via 257-entry tables, then the FMA3 exp
        let mant = xd.to_bits() & 0x000F_FFFF_FFFF_FFFF;
        let idx = ((mant >> 44) + ((mant >> 43) & 1)) as usize;
        let f = f64::from_bits(((idx as u64) | 0x3FE00) << 44);
        let m = f64::from_bits(mant | 0x3FE0_0000_0000_0000);
        let e = (((xd.to_bits() >> 52) & 0x7FF) as i64 - 0x3FF) as i32 as f64;
        let u = (f - m) * f64::from_bits(POW_INV[idx]);
        let mut p = fma(u, THIRD64, 0.5);
        p = fma(u, p, 1.0);
        let q = u * p;
        let l = (e * LN2 + f64::from_bits(POW_LOG[idx])) - q;
        let z = yd * l;
        if z > f64::from_bits(0x4056_2E43_0000_0000) || !(z > f64::from_bits(0xC059_D1DA_0000_0000)) {
            return libm::powf(x, y); // overflow / underflow handlers (not ported)
        }
        let n = rint_i32(z * INV_LN2_64);
        let dn = n as f64;
        let r = fma(-dn, LN2_64, z);
        let mut p = fma(r, SIXTH64, 0.5);
        p = fma(r, p, 1.0);
        let p = r * p;
        let t = f64::from_bits(POW_EXP[(n & 63) as usize]);
        exp_scale(fma(t, p, t), n) as f32
    } else {
        // near 1: log(1+d) via s = d/(d+2), then the SSE2 exp (the FMA3 code jumps there)
        let s = d / (d + 2.0);
        let sd = s * d;
        let t = s + s;
        let t2 = t * t;
        let a = t2 * L_A1 + L_A0;
        let b = t2 * L_B1 + L_B0;
        let t3 = t * t2;
        let t4 = t2 * t2;
        let t7 = t4 * t3;
        let sum = (t7 * b + t3 * a) - sd;
        let l = d + sum;
        let z = yd * l;
        if z > f64::from_bits(0x4056_2E43_0000_0000) || !(z > f64::from_bits(0xC059_D1DA_0000_0000)) {
            return libm::powf(x, y);
        }
        let n = rint_i32(z * INV_LN2_64);
        let dn = n as f64;
        let r = z - dn * LN2_64;
        let p = r * SIXTH64 + 0.5;
        let e = (r * r) * p + r;
        let t = f64::from_bits(POW_EXP[(n & 63) as usize]);
        exp_scale(e * t + t, n) as f32
    }
}

/// powf(v, 1/3) as insideUnitSphere uses it.
#[inline]
pub fn pow_third(v: f32) -> f32 {
    powf(v, ONE_THIRD)
}

// ---- the static UnityEngine.Random API: one generator per thread ----

thread_local! {
    // Unity seeds its scripting generator from the clock at startup; seed 0 here so runs
    // are reproducible. Every deterministic use in the game calls InitState first.
    static GLOBAL: Cell<UnityRandom> = Cell::new(UnityRandom::new(0));
}

#[inline]
fn with<R>(f: impl FnOnce(&mut UnityRandom) -> R) -> R {
    GLOBAL.with(|g| {
        let mut r = g.get();
        let out = f(&mut r);
        g.set(r);
        out
    })
}

pub fn init_state(seed: i32) {
    with(|r| r.init_state(seed))
}
pub fn value() -> f32 {
    with(|r| r.value())
}
pub fn range_f32(min: f32, max: f32) -> f32 {
    with(|r| r.range_f32(min, max))
}
pub fn range_i32(min: i32, max: i32) -> i32 {
    with(|r| r.range_i32(min, max))
}
pub fn inside_unit_sphere() -> Vec3 {
    with(|r| r.inside_unit_sphere())
}
pub fn inside_unit_circle() -> Vec2 {
    with(|r| r.inside_unit_circle())
}
pub fn on_unit_sphere() -> Vec3 {
    with(|r| r.on_unit_sphere())
}
pub fn rotation() -> Quat {
    with(|r| r.rotation())
}
pub fn rotation_uniform() -> Quat {
    with(|r| r.rotation_uniform())
}
pub fn color_hsv() -> Vec4 {
    with(|r| r.color_hsv())
}
pub fn color_hsv_h(hue_min: f32, hue_max: f32) -> Vec4 {
    with(|r| r.color_hsv_h(hue_min, hue_max))
}
pub fn color_hsv_hs(hue_min: f32, hue_max: f32, sat_min: f32, sat_max: f32) -> Vec4 {
    with(|r| r.color_hsv_hs(hue_min, hue_max, sat_min, sat_max))
}
pub fn color_hsv_hsv(h0: f32, h1: f32, s0: f32, s1: f32, v0: f32, v1: f32) -> Vec4 {
    with(|r| r.color_hsv_hsv(h0, h1, s0, s1, v0, v1))
}
#[allow(clippy::too_many_arguments)]
pub fn color_hsv_full(h0: f32, h1: f32, s0: f32, s1: f32, v0: f32, v1: f32, a0: f32, a1: f32) -> Vec4 {
    with(|r| r.color_hsv_full(h0, h1, s0, s1, v0, v1, a0, a1))
}
pub fn state() -> RandomState {
    with(|r| r.state())
}
pub fn set_state(s: RandomState) {
    with(|r| r.set_state(s))
}
/// Obsolete Random.seed getter (x word).
pub fn seed() -> i32 {
    with(|r| r.seed())
}

#[cfg(test)]
mod tests {
    use super::*;

    // Recorded from the real UnityPlayer.dll (Unity 2021.3.45f2) by calling the icalls at
    // their RVAs (harness.c in juice/wip/random/harness): per seed, InitState then the
    // calls in the order listed. Floats are bit patterns.
    const NATIVE: &str = "\
seed 0 state 00000000 00000001 6c078966 714acb3f getseed 0
value 3f158a2d 3f15866d 3f2c7181 3f4439ce 3e9c2d25 3f265e51 3f270e35 3f007835
rangef 40b9f901 3facaccf 40400000 c91bd90f
rangei 6 4 5 -1210445264 -34 168 6
insphere bf1a527e 3e42b75e 3f3e221e
incircle 3db91528 bf0c5e9f
onsphere 3f7daccd 3e09ab6a bb27fa00
rotation bee98e40 3f20ef39 3f0812dd 3ead022f
rotuni 3d8fdc71 3e3a123b 3f692ae3 3eba59b7
endstate 99d5960a 0a84dba4 18387c38 c227bea5
seed 1 state 00000001 6c078966 714acb3f dbffe6dc getseed 1
value 3f7feb56 3f463616 3f2e54f5 3eebc0ea 3f182c65 3f48e7f6 3f6a150e 3e0ca691
rangef 40c686cd 40b1f4d0 40400000 c8a08d90
rangei 7 1 5 2063271273 19 15 -1
insphere 3efd7f70 be83488a 3ec806fa
incircle bee4faa2 3f3ee4f5
onsphere bf547433 bef7b92a 3e8e3be7
rotation 3e287b84 bf3b0d18 bea8ae7d 3f132cb0
rotuni 3edf41aa be06fda2 3d4c77c6 3f638960
endstate 5e111d4e 401a8fe3 8d9a04e5 813edb67
seed 42 state 0000002a b93c8a93 49105700 f3015301 getseed 42
value 3a60d802 3ed5e3ea 3f2d24d7 3ed9726e 3e95af09 3f2478e9 3f0c7d1f 3ee9ffa2
rangef 41194f84 40c7a19c 40400000 c95dc520
rangei 6 4 5 -719773334 23 15 6
insphere bdd2c7fa bd504db7 bf5b52e4
incircle bf2d578a 3e518f85
onsphere 3e4b25b9 3e0a6f0b 3f788374
rotation 3d500d39 bee1726e 3e9e20a0 3f576d97
rotuni 3dff0824 becaee8d 3e8d0b12 3f5ded07
endstate 0c0183cf f49617cd 1486339a 88b9bb64
seed 69 state 00000045 1e08083a d72848e3 341b3c90 getseed 69
value 3e4883f2 3de871f2 3f696bdc 3f4dd280 3b91fd01 3ea31535 3ea575a1 3e8fd84d
rangef 3fc88d24 410f5eb7 40400000 c91e66a5
rangei 7 1 5 -2143829003 52 84 2
insphere 3f15b084 be6b0a62 be97dc9e
incircle 3dd628b1 bdd0a801
onsphere 3f38e236 3e68f5d6 3f273804
rotation 3f31d054 bed15474 3f177bcc 3c80f114
rotuni bf3d8716 bf0f5e85 3e88248b 3e85118e
endstate 9a3e9863 deee4dbc 1ead3176 526fc472
seed -1 state ffffffff 93f8769c 66c4478d 0695afa2 getseed -1
value 3e2d4441 3d972501 3ed6bc8e 3f6df4f2 3dcd4362 3da3fd51 3f738b42 3f2499fb
rangef 410d37ca 40298a4f 40400001 c80c6ad2
rangei 0 5 5 -24678393 35 103 -1
insphere be1fd199 3ebac716 3ebe8746
incircle bf581137 3f043b18
onsphere bddeebc0 3ea64545 3f708428
rotation 3ced3b38 3f4c8d48 bf19c065 3a2bd642
rotuni bd3e1d60 3e93e360 bf018d90 3f4fb58e
endstate a7bff740 c08af475 1b833eef 350b5c69
seed -2147483648 state 80000000 80000001 ec078966 f14acb3f getseed -2147483648
value 3f15aa2d 3f15a64d 3f2c71a1 3f4439ce 3e9c2d65 3f265f71 3f270e35 3f007815
rangef 40b83e09 3fd529cf 40400000 c9235409
rangei 2 4 5 937035296 -6 44 4
insphere bf60be2e 3e8c3908 3ea85c5c
incircle 3eb0e579 bec43642
onsphere 3f3c3259 3f2d6887 bcdcb7c0
rotation 3f3f1fa8 be987b24 bebb3bd4 3ef04221
rotuni 3de5b5d9 3f32d43e be5f0e59 3f2c1c50
endstate 14dd179f af401228 747cc1b4 07866211
seed 2147483647 state 7fffffff 13f8769c e6c4478d 8695afa2 getseed 2147483647
value 3e2dc441 3d962401 3ed6bcce 3f6df4f2 3dcd4262 3da3f451 3f738b42 3f2499db
rangef 410e524e 403df0cf 40400001 c82b4adf
rangei 2 1 5 2122802199 47 227 5
insphere be553dd9 3efb464d 3e034d29
incircle bf6bd586 3e9d9952
onsphere be0c3169 3e699263 3f76c664
rotation bf3ebce6 be95aa85 3f161b89 3dffd946
rotuni be904ef7 3f3ab106 3f0add0c 3e9d641d
endstate 2ab776d5 654e3df9 77c78363 f0aa80dd
seed 12345 state 00003039 7770877e 3459e2b7 28cb6134 getseed 12345
value 3f163bd9 3f66499a 3f0852ff 3f6a5d46 3e83f5b5 3ed9a206 3ee6e8e6 3f041165
rangef 4095bf8b 3f7f043a 40400000 c90529eb
rangei 2 6 5 -1695926883 -85 134 1
insphere bde9bc32 bdb2476b 3f00bd62
incircle 3f09307e bf188be1
onsphere be8182be 3f642bfc bec0ab54
rotation beb0a65f 3f0268b2 bf38e733 3ea1ba83
rotuni 3f18cab3 3eeb84e0 bd885181 3f276e3d
endstate 38d6b920 f048ae51 186d6072 ae8210f1
seed -1320 state fffffad8 f9238f39 493c027e 3b7469b7 getseed -1320
value 3f3afa77 3f44ce5e 3f4942fe 3f0a8fe9 3e852e49 3ede017e 3daa0261 3ed6a492
rangef c0a63732 3efac5fa 40400000 c9115917
rangei 6 1 5 447453281 91 41 5
insphere bf313d7d bd806262 3f1accd2
incircle bf516d34 be68d30c
onsphere 3db01c9b 3f4f21f2 3f14d1fc
rotation be371a80 be574048 bf109d4e 3f47138f
rotuni bc4e26af 3f268350 bf0d03aa 3f05d7e3
endstate d2817152 38362c77 594064df 2f508808
seed 1263 state 000004ef f92ed94c 62d966fd e4ce06d2 getseed 1263
value 3f5283b2 3c802c01 3f0adb67 3ea46ebd 3f40ee48 3e63787a 3f3a4455 3edce2b6
rangef 40f54e6a 3fadd983 40400000 c93ac9d7
rangei 0 5 5 -50792089 -13 225 6
insphere 3e071963 bf1c5c2a 3c9cbebc
incircle bc3a2225 3f2f3733
onsphere bf1a93aa 3f377905 3eb2a8b7
rotation bef9c03c bf497984 3badb7a9 3ec15f59
rotuni beeacf55 bd6c24ee bd56f97b 3f629d15
endstate 9e5dc4b8 2a9b58e0 2d228c2f 190134d9
";

    fn hex(s: &str) -> u32 {
        u32::from_str_radix(s, 16).unwrap()
    }

    #[test]
    fn native_sequences() {
        let mut r = UnityRandom::new(0);
        let mut blocks = 0;
        for line in NATIVE.lines() {
            let t: Vec<&str> = line.split_whitespace().collect();
            match t[0] {
                "seed" => {
                    let seed: i32 = t[1].parse().unwrap();
                    r.init_state(seed);
                    let st = r.state();
                    assert_eq!([st.s0, st.s1, st.s2, st.s3], [hex(t[3]), hex(t[4]), hex(t[5]), hex(t[6])], "{line}");
                    assert_eq!(r.seed(), t[8].parse::<i32>().unwrap());
                    blocks += 1;
                }
                "value" => {
                    for h in &t[1..] {
                        assert_eq!(r.value().to_bits(), hex(h), "{line}");
                    }
                }
                "rangef" => {
                    let got = [
                        r.range_f32(-5.5, 10.25),
                        r.range_f32(10.0, 0.0),
                        r.range_f32(3.0, 3.0),
                        r.range_f32(-1e6, 1e-3),
                    ];
                    for (g, h) in got.iter().zip(&t[1..]) {
                        assert_eq!(g.to_bits(), hex(h), "{line}");
                    }
                }
                "rangei" => {
                    let got = [
                        r.range_i32(0, 10),
                        r.range_i32(10, 0),
                        r.range_i32(5, 5),
                        r.range_i32(i32::MIN, i32::MAX),
                        r.range_i32(-100, 100),
                        r.range_i32(0, 256),
                        r.range_i32(7, -3),
                    ];
                    for (g, s) in got.iter().zip(&t[1..]) {
                        assert_eq!(*g, s.parse::<i32>().unwrap(), "{line}");
                    }
                }
                "insphere" | "onsphere" => {
                    let v = if t[0] == "insphere" { r.inside_unit_sphere() } else { r.on_unit_sphere() };
                    assert_eq!([v.x.to_bits(), v.y.to_bits(), v.z.to_bits()], [hex(t[1]), hex(t[2]), hex(t[3])], "{line}");
                }
                "incircle" => {
                    let v = r.inside_unit_circle();
                    assert_eq!([v.x.to_bits(), v.y.to_bits()], [hex(t[1]), hex(t[2])], "{line}");
                }
                "rotation" | "rotuni" => {
                    let q = if t[0] == "rotation" { r.rotation() } else { r.rotation_uniform() };
                    assert_eq!(
                        [q.x.to_bits(), q.y.to_bits(), q.z.to_bits(), q.w.to_bits()],
                        [hex(t[1]), hex(t[2]), hex(t[3]), hex(t[4])],
                        "{line}"
                    );
                }
                "endstate" => {
                    let st = r.state();
                    assert_eq!([st.s0, st.s1, st.s2, st.s3], [hex(t[1]), hex(t[2]), hex(t[3]), hex(t[4])], "{line}");
                }
                _ => panic!("bad line {line}"),
            }
        }
        assert_eq!(blocks, 10);
    }

    #[test]
    fn native_set_state() {
        // native: set_state then value, value, Range(0, 1000)
        let mut r = UnityRandom::new(0);
        r.set_state(RandomState { s0: 0x12345678, s1: 0x9abcdef0, s2: 0x0badf00d, s3: 0xdeadbeef });
        assert_eq!(r.value().to_bits(), 0x3e55a6a2);
        assert_eq!(r.value().to_bits(), 0x3eb6b2a5);
        assert_eq!(r.range_i32(0, 1000), 713);
    }

    fn fnv(h: u32, u: u32) -> u32 {
        (h ^ u).wrapping_mul(16777619)
    }

    #[test]
    fn native_long_value_run() {
        // native: InitState(421), 100000 x value, FNV-1a over the bits
        let mut r = UnityRandom::new(421);
        let mut h = 2166136261u32;
        let mut last = 0.0f32;
        for _ in 0..100_000 {
            last = r.value();
            h = fnv(h, last.to_bits());
        }
        assert_eq!(h, 0x07de469a);
        assert_eq!(last.to_bits(), 0x3dbbde81);
    }

    #[test]
    fn native_mixed_run() {
        // native: InitState(7), 2000 rounds of every API, FNV-1a over all output bits
        let mut r = UnityRandom::new(7);
        let mut h = 2166136261u32;
        for _ in 0..2000 {
            h = fnv(h, r.value().to_bits());
            h = fnv(h, r.range_f32(-3.0, 7.0).to_bits());
            h = fnv(h, r.range_i32(-50, 50) as u32);
            let v = r.inside_unit_sphere();
            for c in [v.x, v.y, v.z] {
                h = fnv(h, c.to_bits());
            }
            let c2 = r.inside_unit_circle();
            for c in [c2.x, c2.y] {
                h = fnv(h, c.to_bits());
            }
            let v = r.on_unit_sphere();
            for c in [v.x, v.y, v.z] {
                h = fnv(h, c.to_bits());
            }
            let q = r.rotation();
            for c in [q.x, q.y, q.z, q.w] {
                h = fnv(h, c.to_bits());
            }
            let q = r.rotation_uniform();
            for c in [q.x, q.y, q.z, q.w] {
                h = fnv(h, c.to_bits());
            }
        }
        assert_eq!(h, 0xf96c0d58);
        let st = r.state();
        assert_eq!([st.s0, st.s1, st.s2, st.s3], [0x6e4ca2f6, 0x81adbcb2, 0x8e589842, 0xeb5bd988]);
    }

    #[test]
    fn global_api_matches_struct() {
        init_state(1110);
        let a = [value(), range_f32(1.0, 2.0)];
        let i = range_i32(0, 7);
        let mut r = UnityRandom::new(1110);
        assert_eq!(a, [r.value(), r.range_f32(1.0, 2.0)]);
        assert_eq!(i, r.range_i32(0, 7));
        let s = state();
        set_state(RandomState { s0: 1, s1: 2, s2: 3, s3: 4 });
        assert_eq!(seed(), 1);
        set_state(s);
        assert_eq!(value(), r.value());
    }

    #[test]
    fn value_bounds_and_range_i32_edges() {
        // 0x7FFFFF * INV_23 rounds to exactly 1.0 (value is inclusive at both ends)
        assert_eq!(0x7F_FFFF as f32 * INV_23, 1.0);
        let mut r = UnityRandom::new(3);
        let before = r.state();
        assert_eq!(r.range_i32(9, 9), 9);
        assert_eq!(r.state(), before, "equal bounds must not draw");
    }

    #[test]
    fn color_hsv_draws_four_values() {
        let mut a = UnityRandom::new(5);
        let mut b = UnityRandom::new(5);
        let c = a.color_hsv();
        for _ in 0..4 {
            b.value();
        }
        assert_eq!(a.state(), b.state());
        assert!(c.w == 1.0 && c.x >= 0.0 && c.x <= 1.0);
    }
}
