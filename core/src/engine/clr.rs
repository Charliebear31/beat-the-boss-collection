//! CLR number semantics the decompiled C# relies on, in one place. Reference = the PC game's own runtime,
//! Unity's Mono (MonoBleedingEdge, the game's Managed\mscorlib.dll): see "formatting (the game's Mono)"
//! below and tools/monoprobe. (Until 2026-11-26 the reference was .NET 8; that version is kept in `net8`.)
//!
//! - Casts: C# `(int)f` / `(long)f` compile to cvttss2si / cvttsd2si: truncation toward zero, and NaN or a
//!   value out of range gives the "integer indefinite" value (int.MinValue / long.MinValue). Rust `as`
//!   saturates (NaN -> 0), so every float->int cast in ported game code goes through these. Mono's JIT
//!   gives the same results as .NET 8 here (checked under the game's runtime, tools/monoprobe).
//! - Formatting (Mono's NumberFormatter): `ToString()` = "G7" (float) / "G15" (double), scientific when the
//!   decimal exponent is >= 7 / 15 or < -4 ("1E+07", "1E-05"); "R" = 7/15 digits if they parse back, else
//!   9/17; "F<n>" and custom patterns ("0.00", "0.##", "0") round those 7/15 digits half away from zero.
//!   No minus sign on -0.0 or on a value that rounds to zero ("0.00").

/// C# `(int)v` for a float (cvttss2si).
#[inline]
pub fn f32_to_i32(v: f32) -> i32 {
    if v.is_nan() || v >= 2147483648.0 || v < -2147483648.0 { i32::MIN } else { v as i32 }
}

/// C# `(int)v` for a double (cvttsd2si).
#[inline]
pub fn f64_to_i32(v: f64) -> i32 {
    if v.is_nan() || v >= 2147483648.0 || v <= -2147483649.0 { i32::MIN } else { v as i32 }
}

/// C# `(long)v` for a float (cvttss2si, 64-bit).
#[inline]
pub fn f32_to_i64(v: f32) -> i64 {
    if v.is_nan() || v >= 9223372036854775808.0 || v < -9223372036854775808.0 { i64::MIN } else { v as i64 }
}

/// C# `(long)v` for a double (cvttsd2si, 64-bit).
#[inline]
pub fn f64_to_i64(v: f64) -> i64 {
    if v.is_nan() || v >= 9223372036854775808.0 || v < -9223372036854775808.0 { i64::MIN } else { v as i64 }
}

/// C# `Math.Max(float, float)` (.NET Core 3+): NaN wins, +0 over -0. Rust `f32::max` ignores NaN.
/// (Unity's `Mathf.Max` is `a > b ? a : b`, a different rule: umath3::mathf.)
#[inline]
pub fn math_max_f32(a: f32, b: f32) -> f32 {
    if a != b {
        if !a.is_nan() { return if b < a { a } else { b }; }
        return a;
    }
    if b.is_sign_negative() { a } else { b }
}

/// C# `Math.Min(float, float)` (.NET Core 3+): NaN wins, -0 over +0.
#[inline]
pub fn math_min_f32(a: f32, b: f32) -> f32 {
    if a != b && !a.is_nan() { return if a < b { a } else { b }; }
    if a.is_nan() { return a; }
    if a.is_sign_negative() { a } else { b }
}

/// `x.cvt_i32()` / `x.cvt_i64()`: the CLR casts as methods (ported `(int)Mathf.Floor(x)` etc. become
/// `x.floor().cvt_i32()`; bring it in with `use crate::engine::clr::ClrCast as _;`).
pub trait ClrCast {
    fn cvt_i32(self) -> i32;
    fn cvt_i64(self) -> i64;
}
impl ClrCast for f32 {
    #[inline] fn cvt_i32(self) -> i32 { f32_to_i32(self) }
    #[inline] fn cvt_i64(self) -> i64 { f32_to_i64(self) }
}
impl ClrCast for f64 {
    #[inline] fn cvt_i32(self) -> i32 { f64_to_i32(self) }
    #[inline] fn cvt_i64(self) -> i64 { f64_to_i64(self) }
}

/// The .NET 8 formatting the port used before 2026-11-26 (shortest round-trip ToString, Dragon4 "F<n>"):
/// NOT the game's runtime. Kept for comparison (core/tests/clr_vectors.rs checks it against .NET 8 vectors).
pub mod net8 {
    // ---------------------------------------------------------------- formatting

    fn special(neg: bool, v_nan: bool, v_inf: bool) -> Option<String> {
        if v_nan {
            Some("NaN".into())
        } else if v_inf {
            Some(if neg { "-Infinity".into() } else { "Infinity".into() })
        } else {
            None
        }
    }

    /// Digits and decimal exponent from Rust's `{:e}` output ("1.2345e-7" -> ("12345", -7)).
    fn split_exp(s: &str) -> (String, i32) {
        let s = s.trim_start_matches('-');
        let (m, e) = s.split_once('e').unwrap_or((s, "0"));
        let digits: String = m.chars().filter(|c| *c != '.').collect();
        (digits, e.parse().unwrap_or(0))
    }

    /// Shortest round-trip string with the CLR's "R"/"G" layout. `p` = 9 (float) or 17 (double).
    fn shortest(neg: bool, digits: &str, exp: i32, p: i32) -> String {
        let mut out = String::new();
        if neg { out.push('-'); }
        if digits == "0" {
            out.push('0');
            return out;
        }
        let scale = exp + 1; // digits before the decimal point
        if scale > p || scale < -3 {
            out.push_str(&digits[..1]);
            if digits.len() > 1 {
                out.push('.');
                out.push_str(&digits[1..]);
            }
            out.push('E');
            out.push(if exp < 0 { '-' } else { '+' });
            out.push_str(&format!("{:02}", exp.abs()));
        } else if scale <= 0 {
            out.push_str("0.");
            for _ in 0..(-scale) { out.push('0'); }
            out.push_str(digits);
        } else {
            let sc = scale as usize;
            if digits.len() <= sc {
                out.push_str(digits);
                for _ in digits.len()..sc { out.push('0'); }
            } else {
                out.push_str(&digits[..sc]);
                out.push('.');
                out.push_str(&digits[sc..]);
            }
        }
        out
    }

    /// C# `float.ToString()` (also "R" and "G").
    pub fn f32_to_string(v: f32) -> String {
        if let Some(s) = special(v < 0.0, v.is_nan(), v.is_infinite()) { return s; }
        // Shortest length from Rust; the digits of that length correctly rounded from the exact value (ties to
        // even, which is the CLR's pick when two shortest strings round-trip).
        let short = format!("{:e}", v);
        let (mut d, mut e) = split_exp(&short);
        let exact = format!("{:.*e}", d.len() - 1, v as f64);
        if exact.parse::<f32>().ok() == Some(v) { (d, e) = split_exp(&exact); }
        shortest(v.is_sign_negative(), &d, e, 9)
    }

    /// C# `double.ToString()` (also "R" and "G").
    pub fn f64_to_string(v: f64) -> String {
        if let Some(s) = special(v < 0.0, v.is_nan(), v.is_infinite()) { return s; }
        let short = format!("{:e}", v);
        let (mut d, mut e) = split_exp(&short);
        let exact = format!("{:.*e}", d.len() - 1, v);
        if exact.parse::<f64>().ok() == Some(v) { (d, e) = split_exp(&exact); }
        shortest(v.is_sign_negative(), &d, e, 17)
    }

    /// C# `float.ToString("F<n>")`: the exact value rounded to n decimals (ties to even), "-0.00" kept.
    pub fn f32_fixed(v: f32, decimals: usize) -> String { f64_fixed(v as f64, decimals) }

    /// C# `double.ToString("F<n>")`.
    pub fn f64_fixed(v: f64, decimals: usize) -> String {
        if let Some(s) = special(v < 0.0, v.is_nan(), v.is_infinite()) { return s; }
        // Rust's precision formatting is exact with ties to even, like the CLR's Dragon4 path.
        let s = format!("{:.*}", decimals, v.abs());
        if v.is_sign_negative() { format!("-{s}") } else { s }
    }

    /// A numeric custom format pattern: `[#...][0...][.[0...][#...]]` (",", "%", "E" and sections are not
    /// supported; the game uses "0", "0.0", "0.00", "0.##", "0.####", "#.##", "00" and the like).
    #[derive(Clone, Copy, Debug)]
    struct Pattern {
        min_int: usize,
        min_dec: usize,
        max_dec: usize,
    }

    fn parse_pattern(fmt: &str) -> Pattern {
        let (ip, dp) = fmt.split_once('.').unwrap_or((fmt, ""));
        Pattern {
            min_int: ip.chars().filter(|c| *c == '0').count(),
            min_dec: dp.chars().filter(|c| *c == '0').count(),
            max_dec: dp.chars().filter(|c| *c == '0' || *c == '#').count(),
        }
    }

    fn custom(neg: bool, digits: &str, exp: i32, pat: Pattern) -> String {
        // value = 0.d1d2d3... * 10^(exp+1); build the integer and fraction digit lists.
        let scale = exp + 1;
        let mut int_digits: Vec<u8> = Vec::new();
        let mut frac: Vec<u8> = Vec::new();
        let ds: Vec<u8> = if digits.bytes().all(|b| b == b'0') { Vec::new() } else { digits.bytes().map(|b| b - b'0').collect() };
        if !ds.is_empty() {
            if scale > 0 {
                for i in 0..scale as usize { int_digits.push(*ds.get(i).unwrap_or(&0)); }
                if ds.len() > scale as usize { frac.extend_from_slice(&ds[scale as usize..]); }
            } else {
                for _ in 0..(-scale) { frac.push(0); }
                frac.extend_from_slice(&ds);
            }
        }
        // Round half away from zero at max_dec.
        if frac.len() > pat.max_dec {
            let up = frac[pat.max_dec] >= 5;
            frac.truncate(pat.max_dec);
            if up {
                let mut i = frac.len();
                let mut carry = true;
                while carry && i > 0 {
                    i -= 1;
                    if frac[i] == 9 { frac[i] = 0; } else { frac[i] += 1; carry = false; }
                }
                if carry {
                    let mut j = int_digits.len();
                    while carry && j > 0 {
                        j -= 1;
                        if int_digits[j] == 9 { int_digits[j] = 0; } else { int_digits[j] += 1; carry = false; }
                    }
                    if carry { int_digits.insert(0, 1); }
                }
            }
        }
        while frac.len() > pat.min_dec && frac.last() == Some(&0) { frac.pop(); }
        while frac.len() < pat.min_dec { frac.push(0); }
        while int_digits.first() == Some(&0) { int_digits.remove(0); }
        while int_digits.len() < pat.min_int { int_digits.insert(0, 0); }
        let mut out = String::new();
        if neg { out.push('-'); }
        for d in &int_digits { out.push((b'0' + d) as char); }
        if !frac.is_empty() {
            out.push('.');
            for d in &frac { out.push((b'0' + d) as char); }
        }
        if out.is_empty() || out == "-" { out.push('0'); }
        out
    }

    /// C# `float.ToString(pattern)` for a custom numeric pattern ("0.00", "0.##", "0"...).
    pub fn f32_custom(v: f32, pattern: &str) -> String {
        if let Some(s) = special(v < 0.0, v.is_nan(), v.is_infinite()) { return s; }
        let (d, e) = split_exp(&format!("{:.6e}", v as f64));
        custom(v.is_sign_negative(), &d, e, parse_pattern(pattern))
    }

    /// C# `double.ToString(pattern)` for a custom numeric pattern.
    pub fn f64_custom(v: f64, pattern: &str) -> String {
        if let Some(s) = special(v < 0.0, v.is_nan(), v.is_infinite()) { return s; }
        let (d, e) = split_exp(&format!("{:.14e}", v));
        custom(v.is_sign_negative(), &d, e, parse_pattern(pattern))
    }

    /// C# `float.ToString(format)` for the format strings the game uses: "", "R", "G", "F<n>", "N<n>" without
    /// group separators is not supported (falls back to F), and custom patterns.
    pub fn f32_fmt(v: f32, format: &str) -> String {
        match format {
            "" | "R" | "G" | "r" | "g" => f32_to_string(v),
            f if (f.starts_with('F') || f.starts_with('f')) && f[1..].bytes().all(|b| b.is_ascii_digit()) => {
                f32_fixed(v, f[1..].parse().unwrap_or(2))
            }
            f => f32_custom(v, f),
        }
    }

    /// C# `double.ToString(format)` (see f32_fmt).
    pub fn f64_fmt(v: f64, format: &str) -> String {
        match format {
            "" | "R" | "G" | "r" | "g" => f64_to_string(v),
            f if (f.starts_with('F') || f.starts_with('f')) && f[1..].bytes().all(|b| b.is_ascii_digit()) => {
                f64_fixed(v, f[1..].parse().unwrap_or(2))
            }
            f => f64_custom(v, f),
        }
    }

}

// ---------------------------------------------------------------- formatting (the game's Mono)
//
// The PC game's runtime is Unity's Mono (MonoBleedingEdge). Its mscorlib (the game's Managed\mscorlib.dll,
// decompiled with ilspycmd: System.Double.ToString -> System.Number.FormatDouble) formats floats with the
// CoreFX 2.x code: DoubleToNumber = the C runtime's _ecvt_s with 15 (double) / 7 (float) significant
// digits (17 / 9 for "R" fallbacks, "G16+", "E15+"), then NumberToString ("F", "G", "N", "E") or
// NumberToStringFormat (custom patterns), RoundNumber rounding the digit string half up. "R" keeps the
// 15 / 7 digits when Number.NumberToDouble (its own lossy 64-bit parser, ported below with its tables)
// gives the value back. This is a line-by-line port of those functions.
// Checked against the game's runtime itself: core/tests/data/clr_format_mono.txt (and the ~190k-line
// out\monoprobe\out_big.txt), written by tools/monoprobe/run.ps1 hosting the game's mono-2.0-bdwgc.dll.
// What differs from .NET 8 (the old reference, kept in `net8` above): ToString() is "G7" / "G15" instead of
// the shortest round-trip string ("1.005" not "1.0049999", "1E+07" not "10000000", 0.1+0.2 = "0.3");
// "F<n>" and custom patterns round those 7/15 digits half up (0.125 -> "0.13", 2.675f -> "2.68"); a value
// that rounds to zero, and -0.0, print without a minus sign.

/// System.Number.NumberBuffer: digits (no terminator), scale = decimal exponent of "0.d1d2...", sign.
#[derive(Clone)]
struct NumberBuffer {
    digits: Vec<u8>,
    scale: i32,
    sign: bool,
    precision: i32,
}

/// Digits and decimal exponent of Rust's `{:.*e}` output ("1.25e-3" -> ([1,2,5], -3)).
fn sci_digits(s: &str) -> (Vec<u8>, i32) {
    let (m, e) = s.split_once('e').unwrap_or((s, "0"));
    (m.bytes().filter(|b| b.is_ascii_digit()).map(|b| b - b'0').collect(), e.parse::<i32>().unwrap_or(0))
}

/// DoubleToNumber(value, precision): `_ecvt_s` (Mono's RuntimeImports icall -> the C runtime) = the exact
/// value rounded to `precision` significant digits, an exact tie rounded away from zero (the game's
/// runtime prints -73.0332794189453125 with 17 digits as ...313; Rust's `{:e}` would round the tie to
/// even, so ties are found and redone here).
fn double_to_number(value: f64, precision: i32) -> NumberBuffer {
    let mut n = NumberBuffer { digits: Vec::new(), scale: 0, sign: value.is_sign_negative(), precision };
    if !value.is_finite() {
        n.scale = if value.is_nan() { i32::MIN } else { i32::MAX };
        return n;
    }
    if value == 0.0 {
        // _ecvt_s gives "000..." (copied as an empty digit string) and scale 0.
        return n;
    }
    let a = value.abs();
    let p = precision as usize;
    let (mut digits, mut exp) = sci_digits(&format!("{:.*e}", p - 1, a));
    // A tie needs digit p+1 of the exact value to be 5 with nothing after it: check with one digit more,
    // then exactly (767 significant digits cover every double's whole decimal expansion).
    let (d1, e1) = sci_digits(&format!("{:.*e}", p, a));
    if d1.last() == Some(&5) {
        let (dx, ex) = sci_digits(&format!("{:.*e}", 770, a));
        if ex == e1 && dx[..=p] == d1[..] && dx[p + 1..].iter().all(|&d| d == 0) {
            // Exact tie: round the first p digits up.
            let mut t: Vec<u8> = dx[..p].to_vec();
            let mut i = t.len();
            let mut carry = true;
            while carry && i > 0 {
                i -= 1;
                if t[i] == 9 { t[i] = 0; } else { t[i] += 1; carry = false; }
            }
            let mut e2 = ex;
            if carry {
                t.insert(0, 1);
                t.truncate(p);
                e2 += 1;
            }
            digits = t;
            exp = e2;
        }
    }
    n.digits = digits;
    n.scale = exp + 1;
    n
}

/// RoundNumber(ref number, pos): keep `pos` digits, half up on the next one, drop trailing zeros; an
/// all-zero result gets scale 0 and no sign.
fn round_number(n: &mut NumberBuffer, pos: i32) {
    let mut i: usize = 0;
    while (i as i32) < pos && i < n.digits.len() { i += 1; }
    if (i as i32) == pos && i < n.digits.len() && n.digits[i] >= 5 {
        while i > 0 && n.digits[i - 1] == 9 { i -= 1; }
        if i > 0 {
            n.digits[i - 1] += 1;
        } else {
            n.scale += 1;
            if n.digits.is_empty() { n.digits.push(1); } else { n.digits[0] = 1; }
            i = 1;
        }
    } else {
        while i > 0 && n.digits[i - 1] == 0 { i -= 1; }
    }
    if i == 0 {
        n.scale = 0;
        n.sign = false;
    }
    n.digits.truncate(i);
}

// Number.NumberToDouble's tables (s_rgval64Power10, s_rgexp64Power10, s_rgval64Power10By16,
// s_rgexp64Power10By16), copied from the decompiled mscorlib.
const RGVAL64_POWER10: [u64; 30] = [
    11529215046068469760, 14411518807585587200, 18014398509481984000, 11258999068426240000, 14073748835532800000,
    17592186044416000000, 10995116277760000000, 13743895347200000000, 17179869184000000000, 10737418240000000000,
    13421772800000000000, 16777216000000000000, 10485760000000000000, 13107200000000000000, 16384000000000000000,
    14757395258967641293, 11805916207174113035, 9444732965739290428, 15111572745182864686, 12089258196146291749,
    9671406556917033399, 15474250491067253438, 12379400392853802751, 9903520314283042201, 15845632502852867522,
    12676506002282294018, 10141204801825835215, 16225927682921336344, 12980742146337069075, 10384593717069655260,
];
const RGEXP64_POWER10: [i32; 15] = [4, 7, 10, 14, 17, 20, 24, 27, 30, 34, 37, 40, 44, 47, 50];
const RGVAL64_POWER10_BY16: [u64; 42] = [
    10240000000000000000, 11368683772161602974, 12621774483536188886, 14012984643248170708, 15557538194652854266,
    17272337110188889248, 9588073174409622172, 10644899600020376798, 11818212630765741798, 13120851772591970216,
    14567071740625403792, 16172698447808779622, 17955302187076837696, 9967194951097567532, 11065809325636130658,
    12285516299433008778, 13639663065038175358, 15143067982934716296, 16812182738118149112, 9332636185032188787,
    10361307573072618722, 16615349947311448416, 14965776766268445891, 13479973333575319909, 12141680576410806707,
    10936253623915059637, 9850501549098619819, 17745086042373215136, 15983352577617880260, 14396524142538228461,
    12967236152753103031, 11679847981112819795, 10520271803096747049, 9475818434452569218, 17070116948172427008,
    15375394465392026135, 13848924157002783096, 12474001934591998882, 11235582092889474480, 10120112665365530972,
    18230774251475056952, 16420821625123739930,
];
const RGEXP64_POWER10_BY16: [i32; 21] = [54, 107, 160, 213, 266, 319, 373, 426, 479, 532, 585, 638, 691, 745, 798, 851, 904, 957, 1010, 1064, 1117];

fn mul64_lossy(a: u64, b: u64, pexp: &mut i32) -> u64 {
    let m = |x: u64, y: u64| (x as u32 as u64) * (y as u32 as u64);
    let mut num = m(a >> 32, b >> 32).wrapping_add(m(a >> 32, b & 0xFFFF_FFFF) >> 32).wrapping_add(m(a & 0xFFFF_FFFF, b >> 32) >> 32);
    if num & 0x8000_0000_0000_0000 == 0 {
        num <<= 1;
        *pexp -= 1;
    }
    num
}

/// Number.NumberToDouble (the parser behind "R"'s round-trip check): at most 18 digits, scaled with two
/// lossy 64-bit multiplications, rounded by hand.
fn number_to_double(n: &NumberBuffer) -> f64 {
    let digits = &n.digits;
    let num = digits.len() as i32;
    let mut p = 0usize;
    let mut num2 = num;
    while p < digits.len() && digits[p] == 0 { p += 1; num2 -= 1; }
    if num2 == 0 { return 0.0; }
    let to_int = |from: usize, count: i32| -> u64 {
        let mut v: u64 = 0;
        for k in 0..count as usize { v = v * 10 + digits[from + k] as u64; }
        v
    };
    let mut num3 = num2.min(9);
    num2 -= num3;
    let mut num4: u64 = to_int(p, num3);
    if num2 > 0 {
        num3 = num2.min(9);
        num2 -= num3;
        let b = (RGVAL64_POWER10[(num3 - 1) as usize] >> (64 - RGEXP64_POWER10[(num3 - 1) as usize])) as u32 as u64;
        num4 = ((num4 as u32 as u64) * b).wrapping_add(to_int(p + 9, num3));
    }
    let num5 = n.scale - (num - num2);
    let num6 = num5.abs();
    if num6 >= 352 {
        let mut bits: u64 = if num5 > 0 { 0x7FF0_0000_0000_0000 } else { 0 };
        if n.sign { bits |= 0x8000_0000_0000_0000; }
        return f64::from_bits(bits);
    }
    let mut pexp: i32 = 64;
    if num4 & 0xFFFF_FFFF_0000_0000 == 0 { num4 <<= 32; pexp -= 32; }
    if num4 & 0xFFFF_0000_0000_0000 == 0 { num4 <<= 16; pexp -= 16; }
    if num4 & 0xFF00_0000_0000_0000 == 0 { num4 <<= 8; pexp -= 8; }
    if num4 & 0xF000_0000_0000_0000 == 0 { num4 <<= 4; pexp -= 4; }
    if num4 & 0xC000_0000_0000_0000 == 0 { num4 <<= 2; pexp -= 2; }
    if num4 & 0x8000_0000_0000_0000 == 0 { num4 <<= 1; pexp -= 1; }
    let mut num8 = num6 & 0xF;
    if num8 != 0 {
        let num9 = RGEXP64_POWER10[(num8 - 1) as usize];
        pexp += if num5 < 0 { -num9 + 1 } else { num9 };
        let b2 = RGVAL64_POWER10[(num8 + if num5 < 0 { 15 } else { 0 } - 1) as usize];
        num4 = mul64_lossy(num4, b2, &mut pexp);
    }
    num8 = num6 >> 4;
    if num8 != 0 {
        let num10 = RGEXP64_POWER10_BY16[(num8 - 1) as usize];
        pexp += if num5 < 0 { -num10 + 1 } else { num10 };
        let b3 = RGVAL64_POWER10_BY16[(num8 + if num5 < 0 { 21 } else { 0 } - 1) as usize];
        num4 = mul64_lossy(num4, b3, &mut pexp);
    }
    if (num4 as u32) & 0x400 != 0 {
        let num11 = num4.wrapping_add(1023).wrapping_add((((num4 as u32 as i32) >> 11) & 1) as u64);
        let num11 = if num11 < num4 {
            pexp += 1;
            (num11 >> 1) | 0x8000_0000_0000_0000
        } else {
            num11
        };
        num4 = num11;
    }
    pexp += 1022;
    num4 = if pexp <= 0 {
        if pexp == -52 && num4 >= 9223372036854775896 {
            1
        } else if pexp > -52 {
            num4 >> (-pexp + 11 + 1)
        } else {
            0
        }
    } else if pexp < 2047 {
        ((pexp as u64) << 52).wrapping_add((num4 >> 11) & 0xF_FFFF_FFFF_FFFF)
    } else {
        0x7FF0_0000_0000_0000
    };
    if n.sign { num4 |= 0x8000_0000_0000_0000; }
    f64::from_bits(num4)
}

/// Number.ParseFormatSpecifier: the standard specifier letter and its digit count, or '\0' for a custom
/// pattern ('G' for an empty format).
fn parse_format_specifier(format: &str) -> (u8, i32) {
    let f = format.as_bytes();
    if !f.is_empty() {
        let c = f[0];
        if c.is_ascii_alphabetic() {
            if f.len() == 1 { return (c, -1); }
            if f.len() == 2 && f[1].is_ascii_digit() { return (c, (f[1] - b'0') as i32); }
            if f.len() == 3 && f[1].is_ascii_digit() && f[2].is_ascii_digit() { return (c, ((f[1] - b'0') * 10 + (f[2] - b'0')) as i32); }
            let mut num4: i32 = 0;
            let mut k = 1;
            while k < f.len() && f[k].is_ascii_digit() && num4 < 10 {
                num4 = num4 * 10 + (f[k] - b'0') as i32;
                k += 1;
            }
            if k == f.len() { return (c, num4); }
        }
        return (0, -1);
    }
    (b'G', -1)
}

fn push_digit(sb: &mut String, d: Option<&u8>) { sb.push(match d { Some(d) => (b'0' + d) as char, None => '0' }); }

/// FormatExponent(sb, info, value, expChar, minDigits, positiveSign).
fn format_exponent(sb: &mut String, value: i32, exp_char: char, min_digits: usize, positive_sign: bool) {
    sb.push(exp_char);
    let mut v = value;
    if v < 0 {
        sb.push('-');
        v = -v;
    } else if positive_sign {
        sb.push('+');
    }
    let s = v.to_string();
    for _ in s.len()..min_digits { sb.push('0'); }
    sb.push_str(&s);
}

/// FormatFixed (no grouping when `group` is false; invariant group size 3, separator ",").
fn format_fixed(sb: &mut String, n: &NumberBuffer, mut n_max_digits: i32, group: bool) {
    let mut num = n.scale;
    let mut p = 0usize;
    if num > 0 {
        if group {
            let len = n.digits.len() as i32;
            let num8 = num.min(len);
            let mut int = String::new();
            for k in 0..num { push_digit(&mut int, if k < num8 { n.digits.get(k as usize) } else { None }); }
            let cnt = int.len();
            for (i, ch) in int.chars().enumerate() {
                if i > 0 && (cnt - i) % 3 == 0 { sb.push(','); }
                sb.push(ch);
            }
            p = num8 as usize;
        } else {
            loop {
                push_digit(sb, n.digits.get(p));
                if p < n.digits.len() { p += 1; }
                num -= 1;
                if num <= 0 { break; }
            }
        }
    } else {
        sb.push('0');
    }
    if n_max_digits > 0 {
        sb.push('.');
        if num < 0 && n_max_digits > 0 {
            let num11 = (-num).min(n_max_digits);
            for _ in 0..num11 { sb.push('0'); }
            num += num11;
            n_max_digits -= num11;
        }
        let _ = num;
        while n_max_digits > 0 {
            push_digit(sb, n.digits.get(p));
            if p < n.digits.len() { p += 1; }
            n_max_digits -= 1;
        }
    }
}

/// FormatGeneral(sb, number, nMinDigits, nMaxDigits, info, expChar, bSuppressScientific).
fn format_general(sb: &mut String, n: &NumberBuffer, n_max_digits: i32, exp_char: char) {
    let mut i = n.scale;
    let mut flag = false;
    if i > n_max_digits || i < -3 {
        i = 1;
        flag = true;
    }
    let mut p = 0usize;
    if i > 0 {
        loop {
            push_digit(sb, n.digits.get(p));
            if p < n.digits.len() { p += 1; }
            i -= 1;
            if i <= 0 { break; }
        }
    } else {
        sb.push('0');
    }
    if p < n.digits.len() || i < 0 {
        sb.push('.');
        while i < 0 { sb.push('0'); i += 1; }
        while p < n.digits.len() { push_digit(sb, n.digits.get(p)); p += 1; }
    }
    if flag { format_exponent(sb, n.scale - 1, exp_char, 2, true); }
}

/// NumberToString(sb, number, format, nMaxDigits, info, isDecimal: false).
fn number_to_string(sb: &mut String, n: &mut NumberBuffer, format: u8, mut n_max_digits: i32) {
    match format {
        b'F' | b'f' => {
            if n_max_digits < 0 { n_max_digits = 2; }
            let pos = n.scale + n_max_digits;
            round_number(n, pos);
            if n.sign { sb.push('-'); }
            format_fixed(sb, n, n_max_digits, false);
        }
        b'N' | b'n' => {
            if n_max_digits < 0 { n_max_digits = 2; }
            let pos = n.scale + n_max_digits;
            round_number(n, pos);
            if n.sign { sb.push('-'); }
            format_fixed(sb, n, n_max_digits, true);
        }
        b'E' | b'e' => {
            if n_max_digits < 0 { n_max_digits = 6; }
            n_max_digits += 1;
            round_number(n, n_max_digits);
            if n.sign { sb.push('-'); }
            let mut p = 0usize;
            push_digit(sb, n.digits.get(p));
            if p < n.digits.len() { p += 1; }
            if n_max_digits != 1 { sb.push('.'); }
            let mut k = n_max_digits;
            while { k -= 1; k > 0 } {
                push_digit(sb, n.digits.get(p));
                if p < n.digits.len() { p += 1; }
            }
            let v = if n.digits.is_empty() { 0 } else { n.scale - 1 };
            format_exponent(sb, v, format as char, 3, true);
        }
        b'G' | b'g' => {
            if n_max_digits < 1 { n_max_digits = n.precision; }
            round_number(n, n_max_digits);
            if n.sign { sb.push('-'); }
            format_general(sb, n, n_max_digits, (format - 2) as char);
        }
        // PORT: "C" (currency) and "P" (percent) are not used on floats by the game; they print like "G".
        _ => {
            let p = n.precision;
            round_number(n, p);
            if n.sign { sb.push('-'); }
            format_general(sb, n, p, 'E');
        }
    }
}

/// FindSection(format, section): the start of section 0/1/2 of a ';'-separated pattern (0 if missing).
fn find_section(f: &[char], section: i32) -> usize {
    if section == 0 { return 0; }
    let mut num = 0usize;
    let mut sec = section;
    loop {
        if num >= f.len() { return 0; }
        let c = f[num];
        num += 1;
        match c {
            '\0' => return 0,
            '"' | '\'' => {
                while num < f.len() && f[num] != '\0' && f[num] != c { num += 1; }
                if num < f.len() && f[num] != '\0' { num += 1; }
            }
            '\\' => { if num < f.len() && f[num] != '\0' { num += 1; } }
            ';' => {
                sec -= 1;
                if sec == 0 {
                    if num < f.len() && f[num] != '\0' && f[num] != ';' { return num; }
                    return 0;
                }
            }
            _ => {}
        }
    }
}

/// NumberToStringFormat(sb, number, format, info): custom numeric patterns (sections, '#', '0', '.', ',',
/// '%', permille, exponents, quoted and escaped literals), invariant culture.
fn number_to_string_format(sb: &mut String, n: &mut NumberBuffer, format: &str) {
    let f: Vec<char> = format.chars().collect();
    let mut num: i32 = 0;
    let mut num2 = find_section(&f, if n.digits.is_empty() { 2 } else if n.sign { 1 } else { 0 });
    let (mut num3, mut num4, mut flag, mut flag2, mut num5, mut num6);
    loop {
        num3 = 0i32;
        num4 = -1i32;
        num5 = i32::MAX;
        num6 = 0i32;
        flag = false;
        let mut num7: i32 = -1;
        flag2 = false;
        let mut num8: i32 = 0;
        let mut num9 = num2;
        while num9 < f.len() {
            let c = f[num9];
            num9 += 1;
            if c == '\0' || c == ';' { break; }
            match c {
                '#' => num3 += 1,
                '0' => {
                    if num5 == i32::MAX { num5 = num3; }
                    num3 += 1;
                    num6 = num3;
                }
                '.' => { if num4 < 0 { num4 = num3; } }
                ',' => {
                    if num3 > 0 && num4 < 0 {
                        if num7 >= 0 {
                            if num7 == num3 {
                                num += 1;
                                continue;
                            }
                            flag2 = true;
                        }
                        num7 = num3;
                        num = 1;
                    }
                }
                '%' => num8 += 2,
                '\u{2030}' => num8 += 3,
                '"' | '\'' => {
                    while num9 < f.len() && f[num9] != '\0' {
                        let x = f[num9];
                        num9 += 1;
                        if x == c { break; }
                    }
                }
                '\\' => { if num9 < f.len() && f[num9] != '\0' { num9 += 1; } }
                'E' | 'e' => {
                    if (num9 < f.len() && f[num9] == '0') || (num9 + 1 < f.len() && (f[num9] == '+' || f[num9] == '-') && f[num9 + 1] == '0') {
                        loop {
                            num9 += 1;
                            if !(num9 < f.len() && f[num9] == '0') { break; }
                        }
                        flag = true;
                    }
                }
                _ => {}
            }
        }
        if num4 < 0 { num4 = num3; }
        if num7 >= 0 {
            if num7 == num4 { num8 -= num * 3; } else { flag2 = true; }
        }
        if !n.digits.is_empty() {
            n.scale += num8;
            let pos = if flag { num3 } else { n.scale + num3 - num4 };
            round_number(n, pos);
            if !n.digits.is_empty() { break; }
            num9 = find_section(&f, 2);
            if num9 == num2 { break; }
            num2 = num9;
            continue;
        }
        n.sign = false;
        n.scale = 0;
        break;
    }
    num5 = if num5 < num4 { num4 - num5 } else { 0 };
    num6 = if num6 > num4 { num4 - num6 } else { 0 };
    let (mut num10, mut num11);
    if flag {
        num10 = num4;
        num11 = 0;
    } else {
        num10 = if n.scale > num4 { n.scale } else { num4 };
        num11 = n.scale - num4;
    }
    let mut num9 = num2;
    // Group separator positions (invariant: groups of 3, ",").
    let mut groups: Vec<i32> = Vec::new();
    if flag2 {
        let mut i = 3;
        let num16 = num10 + if num11 < 0 { num11 } else { 0 };
        let lim = if num5 > num16 { num5 } else { num16 };
        while lim > i {
            groups.push(i);
            i += 3;
        }
    }
    let mut num12: i32 = groups.len() as i32 - 1;
    if n.sign && num2 == 0 { sb.push('-'); }
    let mut flag3 = false;
    let mut p = 0usize;
    let digits = n.digits.clone();
    let next = |p: &mut usize| -> Option<char> {
        if *p < digits.len() { let d = digits[*p]; *p += 1; Some((b'0' + d) as char) } else { None }
    };
    while num9 < f.len() {
        let mut c = f[num9];
        num9 += 1;
        if c == '\0' || c == ';' { break; }
        if num11 > 0 && (c == '#' || c == '.' || c == '0') {
            while num11 > 0 {
                sb.push(next(&mut p).unwrap_or('0'));
                if flag2 && num10 > 1 && num12 >= 0 && num10 == groups[num12 as usize] + 1 {
                    sb.push(',');
                    num12 -= 1;
                }
                num10 -= 1;
                num11 -= 1;
            }
        }
        match c {
            '#' | '0' => {
                let out: Option<char> = if num11 < 0 {
                    num11 += 1;
                    if num10 <= num5 { Some('0') } else { None }
                } else {
                    match next(&mut p) {
                        Some(d) => Some(d),
                        None => if num10 > num6 { Some('0') } else { None },
                    }
                };
                if let Some(o) = out {
                    sb.push(o);
                    if flag2 && num10 > 1 && num12 >= 0 && num10 == groups[num12 as usize] + 1 {
                        sb.push(',');
                        num12 -= 1;
                    }
                }
                num10 -= 1;
                c = '#';
                let _ = c;
            }
            '.' => {
                if !(num10 != 0 || flag3) && (num6 < 0 || (num4 < num3 && p < digits.len())) {
                    sb.push('.');
                    flag3 = true;
                }
            }
            '\u{2030}' => sb.push('\u{2030}'),
            '%' => sb.push('%'),
            '"' | '\'' => {
                while num9 < f.len() && f[num9] != '\0' && f[num9] != c {
                    sb.push(f[num9]);
                    num9 += 1;
                }
                if num9 < f.len() && f[num9] != '\0' { num9 += 1; }
            }
            '\\' => {
                if num9 < f.len() && f[num9] != '\0' {
                    sb.push(f[num9]);
                    num9 += 1;
                }
            }
            'E' | 'e' => {
                let mut positive_sign = false;
                let mut num18 = 0usize;
                if flag {
                    if num9 < f.len() && f[num9] == '0' {
                        num18 += 1;
                    } else if num9 + 1 < f.len() && f[num9] == '+' && f[num9 + 1] == '0' {
                        positive_sign = true;
                    } else if num9 + 1 >= f.len() || f[num9] != '-' || f[num9 + 1] != '0' {
                        sb.push(c);
                        continue;
                    }
                    loop {
                        num9 += 1;
                        if !(num9 < f.len() && f[num9] == '0') { break; }
                        num18 += 1;
                    }
                    if num18 > 10 { num18 = 10; }
                    let value = if !n.digits.is_empty() { n.scale - num4 } else { 0 };
                    format_exponent(sb, value, c, num18, positive_sign);
                    flag = false;
                } else {
                    sb.push(c);
                    if num9 < f.len() {
                        if f[num9] == '+' || f[num9] == '-' {
                            sb.push(f[num9]);
                            num9 += 1;
                        }
                        while num9 < f.len() && f[num9] == '0' {
                            sb.push(f[num9]);
                            num9 += 1;
                        }
                    }
                }
            }
            ',' => {}
            _ => sb.push(c),
        }
    }
}

/// C# `double.ToString(format)` on the game's Mono (Number.FormatDouble, invariant culture).
pub fn f64_fmt(value: f64, format: &str) -> String {
    let (c, digits) = parse_format_specifier(format);
    let mut precision = 15;
    let mut sb = String::new();
    match c {
        b'R' | b'r' => {
            let mut n = double_to_number(value, 15);
            if let Some(s) = special_of(&n) { return s; }
            if number_to_double(&n) == value {
                number_to_string(&mut sb, &mut n, b'G', 15);
            } else {
                let mut n = double_to_number(value, 17);
                number_to_string(&mut sb, &mut n, b'G', 17);
            }
            return sb;
        }
        b'E' | b'e' => { if digits > 14 { precision = 17; } }
        b'G' | b'g' => { if digits > 15 { precision = 17; } }
        _ => {}
    }
    let mut n = double_to_number(value, precision);
    if let Some(s) = special_of(&n) { return s; }
    if c != 0 { number_to_string(&mut sb, &mut n, c, digits); } else { number_to_string_format(&mut sb, &mut n, format); }
    sb
}

/// C# `float.ToString(format)` on the game's Mono (Number.FormatSingle: the float widened to double, 7
/// digits; "R" checks `(float)NumberToDouble(...) == value`).
pub fn f32_fmt(value: f32, format: &str) -> String {
    let (c, digits) = parse_format_specifier(format);
    let mut precision = 7;
    let mut sb = String::new();
    let v = value as f64;
    match c {
        b'R' | b'r' => {
            let mut n = double_to_number(v, 7);
            if let Some(s) = special_of(&n) { return s; }
            if number_to_double(&n) as f32 == value {
                number_to_string(&mut sb, &mut n, b'G', 7);
            } else {
                let mut n = double_to_number(v, 9);
                number_to_string(&mut sb, &mut n, b'G', 9);
            }
            return sb;
        }
        b'E' | b'e' => { if digits > 6 { precision = 9; } }
        b'G' | b'g' => { if digits > 7 { precision = 9; } }
        _ => {}
    }
    let mut n = double_to_number(v, precision);
    if let Some(s) = special_of(&n) { return s; }
    if c != 0 { number_to_string(&mut sb, &mut n, c, digits); } else { number_to_string_format(&mut sb, &mut n, format); }
    sb
}

/// NaN / Infinity in the invariant culture (scale int.MinValue / int.MaxValue in the NumberBuffer).
fn special_of(n: &NumberBuffer) -> Option<String> {
    if n.scale == i32::MIN { return Some("NaN".into()); }
    if n.scale == i32::MAX { return Some(if n.sign { "-Infinity".into() } else { "Infinity".into() }); }
    None
}

/// C# `float.ToString()` (= "G": 7 significant digits).
pub fn f32_to_string(v: f32) -> String { f32_fmt(v, "") }
/// C# `double.ToString()` (= "G": 15 significant digits).
pub fn f64_to_string(v: f64) -> String { f64_fmt(v, "") }
/// C# `float.ToString("F<n>")`.
pub fn f32_fixed(v: f32, decimals: usize) -> String { f32_fmt(v, &format!("F{decimals}")) }
/// C# `double.ToString("F<n>")`.
pub fn f64_fixed(v: f64, decimals: usize) -> String { f64_fmt(v, &format!("F{decimals}")) }
/// C# `float.ToString(pattern)` for a custom numeric pattern ("0.00", "0.##", "0"...).
pub fn f32_custom(v: f32, pattern: &str) -> String { f32_fmt(v, pattern) }
/// C# `double.ToString(pattern)` for a custom numeric pattern.
pub fn f64_custom(v: f64, pattern: &str) -> String { f64_fmt(v, pattern) }

// ---------------------------------------------------------------- parsing (the game's Mono)

fn is_white(c: char) -> bool { c == ' ' || ('\u{9}'..='\u{d}').contains(&c) }

/// Number.ParseNumber for NumberStyles.Float | AllowThousands (double/float Parse and TryParse defaults),
/// invariant culture. None = not a number (TryStringToNumber false).
fn parse_number(s: &str) -> Option<NumberBuffer> {
    let ch: Vec<char> = s.chars().collect();
    let at = |i: usize| -> char { ch.get(i).copied().unwrap_or('\0') };
    let mut n = NumberBuffer { digits: Vec::new(), scale: 0, sign: false, precision: 0 };
    let mut state: u32 = 0;
    let mut p = 0usize;
    let mut c = at(p);
    // leading white and sign (no white after the sign: NumberNegativePattern 1)
    loop {
        if !is_white(c) || (state & 1 != 0) {
            if state & 1 == 0 && (c == '+' || c == '-') {
                state |= 1;
                if c == '-' { n.sign = true; }
            } else {
                break;
            }
        }
        p += 1;
        c = at(p);
    }
    let mut num2: usize = 0;
    let mut num3: usize = 0;
    let mut stored: Vec<u8> = Vec::new();
    loop {
        if c.is_ascii_digit() {
            state |= 4;
            if c != '0' || state & 8 != 0 {
                if num2 < 50 {
                    stored.push(c as u8 - b'0');
                    num2 += 1;
                    if c != '0' { num3 = num2; }
                }
                if state & 0x10 == 0 { n.scale += 1; }
                state |= 8;
            } else if state & 0x10 != 0 {
                n.scale -= 1;
            }
        } else if state & 0x10 == 0 && c == '.' {
            state |= 0x10;
        } else if state & 4 != 0 && state & 0x10 == 0 && c == ',' {
            // group separator: skipped
        } else {
            break;
        }
        p += 1;
        c = at(p);
    }
    stored.truncate(num3);
    n.digits = stored;
    n.precision = num3 as i32;
    if state & 4 == 0 { return None; }
    if c == 'E' || c == 'e' {
        let back = p;
        p += 1;
        c = at(p);
        let mut neg = false;
        if c == '+' { p += 1; c = at(p); } else if c == '-' { p += 1; c = at(p); neg = true; }
        if c.is_ascii_digit() {
            let mut num4: i32 = 0;
            loop {
                num4 = num4 * 10 + (c as i32 - '0' as i32);
                p += 1;
                c = at(p);
                if num4 > 1000 {
                    num4 = 9999;
                    while c.is_ascii_digit() { p += 1; c = at(p); }
                }
                if !c.is_ascii_digit() { break; }
            }
            n.scale += if neg { -num4 } else { num4 };
        } else {
            p = back;
            c = at(p);
        }
    }
    // trailing white
    while is_white(c) { p += 1; c = at(p); }
    // the rest must be empty (or NULs)
    if ch[p.min(ch.len())..].iter().any(|&x| x != '\0') { return None; }
    if state & 8 == 0 {
        n.scale = 0;
        if state & 0x10 == 0 { n.sign = false; }
    }
    Some(n)
}

/// C# `double.TryParse(s, out v)` on the game's Mono (Float | AllowThousands, invariant): its own lossy
/// digit-to-double conversion (NumberToDouble), -0 parsed as +0, overflow = false (not Infinity), and
/// the "Infinity" / "-Infinity" / "NaN" words.
pub fn try_parse_f64(s: &str) -> Option<f64> {
    if let Some(n) = parse_number(s) {
        let v = number_to_double(&n);
        if v.is_finite() { return Some(if v == 0.0 { 0.0 } else { v }); }
        return None;
    }
    match s.trim() {
        "Infinity" => Some(f64::INFINITY),
        "-Infinity" => Some(f64::NEG_INFINITY),
        "NaN" => Some(f64::NAN),
        _ => None,
    }
}

/// C# `float.TryParse(s, out v)` on the game's Mono: the double result narrowed; infinite = false.
pub fn try_parse_f32(s: &str) -> Option<f32> {
    if let Some(n) = parse_number(s) {
        let v = number_to_double(&n);
        if !v.is_finite() { return None; }
        let f = (if v == 0.0 { 0.0 } else { v }) as f32;
        if f.is_infinite() { return None; }
        return Some(f);
    }
    match s.trim() {
        "Infinity" => Some(f32::INFINITY),
        "-Infinity" => Some(f32::NEG_INFINITY),
        "NaN" => Some(f32::NAN),
        _ => None,
    }
}

/// `(double)(decimal)v` on the game's Mono: new Decimal(float) = mono_decimal_from_float (the OLE
/// VarDecFromR4 algorithm: 7 significant digits rounded half to even in double arithmetic, at most 28
/// decimal places) and Decimal.ToDouble = mono_decimal_to_double ((lo64 + hi32 * 2^64) / 10^scale).
/// FullSerializer's fsPrimitiveConverter stores every float this way. None = OverflowException
/// (|v| > 7.9e28).
pub fn float_decimal_double(input: f32) -> Option<f64> {
    const POW10: [f64; 29] = [1e0, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15, 1e16, 1e17, 1e18, 1e19, 1e20, 1e21, 1e22, 1e23, 1e24, 1e25, 1e26, 1e27, 1e28];
    let bits = input.to_bits();
    let exp = ((bits >> 23) & 0xFF) as i32 - 126;
    if exp < -94 { return Some(0.0); }
    if exp > 96 { return None; }
    let neg = bits >> 31 != 0;
    let mut dbl = (input as f64).abs();
    let mut power = 6 - ((exp * 19728) >> 16);
    if power >= 0 {
        if power > 28 { power = 28; }
        dbl *= POW10[power as usize];
    } else if power != -1 || dbl >= 1e7 {
        dbl /= POW10[(-power) as usize];
    } else {
        power = 0;
    }
    if dbl < 1e6 && power < 28 {
        dbl *= 10.0;
        power += 1;
    }
    let mut mant = dbl as i32 as u32;
    dbl -= mant as i32 as f64;
    if dbl > 0.5 || (dbl == 0.5 && mant & 1 != 0) { mant += 1; }
    if mant == 0 { return Some(0.0); }
    let (lo64, hi32, scale): (u64, u32, i32);
    if power < 0 {
        let v = (mant as u128) * 10u128.pow((-power) as u32);
        if v >> 96 != 0 { return None; }
        lo64 = v as u64;
        hi32 = (v >> 64) as u32;
        scale = 0;
    } else {
        let mut lmax = power.min(6);
        let mut cur = 4;
        while cur > 0 {
            if cur <= lmax {
                let d = 10u32.pow(cur as u32);
                if mant % d == 0 {
                    mant /= d;
                    power -= cur;
                    lmax -= cur;
                }
            }
            cur >>= 1;
        }
        lo64 = mant as u64;
        hi32 = 0;
        scale = power;
    }
    let mut d = (lo64 as f64 + hi32 as f64 * 18446744073709551616.0) / POW10[scale as usize];
    if neg { d = -d; }
    Some(d)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn casts_like_cvtt() {
        assert_eq!(f32_to_i32(f32::NAN), i32::MIN);
        assert_eq!(f32_to_i32(2147483648.0), i32::MIN);
        assert_eq!(f32_to_i32(-2147483648.0), i32::MIN);
        assert_eq!(f32_to_i32(-1.9), -1);
        assert_eq!(f32_to_i64(f32::INFINITY), i64::MIN);
        assert_eq!(f32_to_i64(2147483648.0), 2147483648);
        assert_eq!(f64_to_i32(-2147483648.9), -2147483648);
        assert_eq!(f64_to_i32(-2147483649.0), i32::MIN);
    }

    /// Values printed by the PC game's Mono (tools/monoprobe, core/tests/data/clr_format_mono.txt).
    #[test]
    fn formats_from_mono() {
        assert_eq!(f32_to_string(-0.0), "0");
        assert_eq!(f32_to_string(1.005), "1.005");
        assert_eq!(f32_to_string(1e7), "1E+07");
        assert_eq!(f32_fmt(f32::from_bits(0x3f80a3d6), "R"), "1.00499988");
        assert_eq!(f32_to_string(f32::from_bits(0x3f80a3d6)), "1.005");
        assert_eq!(f64_fmt(-73.0332794189453125, "R"), "-73.033279418945313");
        assert_eq!(f64_to_string(0.005f32 as f64), "0.00499999988824129");
        assert_eq!(f64_fmt(2.674999952316284, "R"), "2.6749999523162842");
        assert_eq!(f64_fixed(0.125, 2), "0.13");
        assert_eq!(f32_fixed(0.005, 2), "0.01");
        assert_eq!(f32_fixed(2.675, 2), "2.68");
        assert_eq!(f32_custom(-0.001, "0.00"), "0.00");
        assert_eq!(f32_fixed(1234567808.0, 3), "1234568000.000");
        assert_eq!(f32_custom(0.5, "#.##"), ".5");
    }

    #[test]
    fn formats_from_net8() {
        use super::net8::*;
        assert_eq!(f32_custom(0.005, "0.00"), "0.01");
        assert_eq!(f32_fixed(0.005, 2), "0.00");
        assert_eq!(f32_custom(2.675, "0.00"), "2.68");
        assert_eq!(f32_fixed(2.675, 2), "2.67");
        assert_eq!(f32_custom(-0.001, "0.00"), "-0.00");
        assert_eq!(f32_custom(-0.001, "0.##"), "-0");
        assert_eq!(f32_fixed(-0.0, 2), "-0.00");
        assert_eq!(f32_fixed(2.5, 0), "2");
        assert_eq!(f32_custom(2.5, "0"), "3");
        assert_eq!(f32_to_string(1.2345678e9), "1.2345678E+09");
        assert_eq!(f32_to_string(1e8), "100000000");
        assert_eq!(f32_to_string(1e-5), "1E-05");
        assert_eq!(f32_to_string(-0.0), "-0");
        assert_eq!(f64_to_string(1e16), "10000000000000000");
        assert_eq!(f32_custom(123456.789, "0.00"), "123456.80");
    }
}
