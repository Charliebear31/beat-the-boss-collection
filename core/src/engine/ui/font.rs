//! TMP_FontAsset for the port: glyph metrics, face info and the atlas (alpha), loaded from `.jgf` files
//! that `examples/fontconv.rs` makes from the exported TMP font assets (MonoBehaviour YAML + atlas PNG +
//! material). Fonts are found by asset name under `<data>/fonts/<name>.jgf`.
//!
//! .jgf (little endian): "JGF1", u32 name length + UTF-8 name, 17 f32 face info, 6 f32 style, u32 sdf,
//! 13 f32 material, u32 n chars x (u32 unicode, 10 f32), u32 n kerning pairs x (2 u32, 5 f32), u32 atlas
//! w, u32 atlas h, u32 format (0 = alpha8), w*h bytes, rows bottom-up (Unity's texture order).

use crate::engine::gc::Gc;
use crate::engine::render::Texture;
use std::cell::RefCell;
use std::collections::HashMap;

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct Glyph {
    pub width: f32,
    pub height: f32,
    pub bearing_x: f32,
    pub bearing_y: f32,
    pub advance: f32,
    /// Atlas rect in pixels, y from the bottom (TMP GlyphRect).
    pub rx: f32,
    pub ry: f32,
    pub rw: f32,
    pub rh: f32,
    /// Glyph scale * character scale.
    pub scale: f32,
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct FaceInfo {
    pub point_size: f32,
    pub scale: f32,
    pub line_height: f32,
    pub ascent_line: f32,
    pub cap_line: f32,
    pub mean_line: f32,
    pub baseline: f32,
    pub descent_line: f32,
    pub superscript_offset: f32,
    pub superscript_size: f32,
    pub subscript_offset: f32,
    pub subscript_size: f32,
    pub underline_offset: f32,
    pub underline_thickness: f32,
    pub strikethrough_offset: f32,
    pub strikethrough_thickness: f32,
    pub tab_width: f32,
}

impl FaceInfo {
    fn to_arr(self) -> [f32; 17] {
        [
            self.point_size, self.scale, self.line_height, self.ascent_line, self.cap_line, self.mean_line, self.baseline,
            self.descent_line, self.superscript_offset, self.superscript_size, self.subscript_offset, self.subscript_size,
            self.underline_offset, self.underline_thickness, self.strikethrough_offset, self.strikethrough_thickness, self.tab_width,
        ]
    }
    fn from_arr(a: &[f32]) -> FaceInfo {
        FaceInfo {
            point_size: a[0], scale: a[1], line_height: a[2], ascent_line: a[3], cap_line: a[4], mean_line: a[5], baseline: a[6],
            descent_line: a[7], superscript_offset: a[8], superscript_size: a[9], subscript_offset: a[10], subscript_size: a[11],
            underline_offset: a[12], underline_thickness: a[13], strikethrough_offset: a[14], strikethrough_thickness: a[15], tab_width: a[16],
        }
    }
}

/// The material values the text shaders and TMP's padding use.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct FontMaterial {
    pub gradient_scale: f32,
    pub weight_normal: f32,
    pub weight_bold: f32,
    pub scale_ratio_a: f32,
    pub sharpness: f32,
    pub face_dilate: f32,
    pub outline_width: f32,
    pub outline_softness: f32,
    pub outline_color: [f32; 4],
    /// Bitmap shaders' _Padding.
    pub padding: f32,
}

impl Default for FontMaterial {
    fn default() -> Self {
        FontMaterial {
            gradient_scale: 5.0, weight_normal: 0.0, weight_bold: 0.75, scale_ratio_a: 1.0, sharpness: 0.0, face_dilate: 0.0,
            outline_width: 0.0, outline_softness: 0.0, outline_color: [0.0, 0.0, 0.0, 1.0], padding: 0.0,
        }
    }
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct KernPair {
    pub first_x_placement: f32,
    pub first_y_placement: f32,
    pub first_x_advance: f32,
    pub second_x_placement: f32,
    pub second_y_placement: f32,
}

/// TMP_FontAsset.
pub struct FontAsset {
    pub name: String,
    pub face: FaceInfo,
    pub normal_style: f32,
    pub normal_spacing_offset: f32,
    pub bold_style: f32,
    pub bold_spacing: f32,
    pub italic_style: f32,
    pub tab_size: f32,
    /// SDF atlas (TMP_SDF shaders) or bitmap (TMP_Bitmap).
    pub sdf: bool,
    pub material: FontMaterial,
    pub chars: HashMap<u32, Glyph>,
    pub kerning: HashMap<(u32, u32), KernPair>,
    pub atlas_w: u32,
    pub atlas_h: u32,
    pub atlas_padding: f32,
    /// Alpha atlas uploaded as white RGB + alpha.
    pub texture: Option<Gc<Texture>>,
    pub fallbacks: Vec<Gc<FontAsset>>,
}

impl FontAsset {
    pub fn glyph(&self, c: u32) -> Option<&Glyph> { self.chars.get(&c) }
    pub fn texture_id(&self) -> u32 { self.texture.as_ref().map(|t| t.host_id).unwrap_or(0) }

    /// TMP ShaderUtilities.GetPadding for this font's material (texels), without extra padding.
    pub fn material_padding(&self) -> f32 {
        if !self.sdf { return self.material.padding + 1.0; }
        let m = &self.material;
        let uniform = (m.outline_width + m.outline_softness + m.face_dilate) * m.scale_ratio_a;
        (uniform * m.gradient_scale).min(m.gradient_scale) + 1.25
    }
    /// TMP's style padding (normalStyle / boldStyle) in texels; 0 for bitmap fonts.
    pub fn style_padding(&self, bold: bool) -> f32 {
        if !self.sdf { return 0.0; }
        let s = if bold { self.bold_style } else { self.normal_style };
        s / 4.0 * self.material.gradient_scale * self.material.scale_ratio_a
    }

    pub fn write_jgf(&self, alpha: &[u8]) -> Vec<u8> {
        let mut o = Vec::new();
        let f = |o: &mut Vec<u8>, v: f32| o.extend_from_slice(&v.to_le_bytes());
        let u = |o: &mut Vec<u8>, v: u32| o.extend_from_slice(&v.to_le_bytes());
        o.extend_from_slice(b"JGF1");
        u(&mut o, self.name.len() as u32);
        o.extend_from_slice(self.name.as_bytes());
        for v in self.face.to_arr() { f(&mut o, v); }
        for v in [self.normal_style, self.normal_spacing_offset, self.bold_style, self.bold_spacing, self.italic_style, self.tab_size] { f(&mut o, v); }
        u(&mut o, self.sdf as u32);
        let m = &self.material;
        for v in [m.gradient_scale, m.weight_normal, m.weight_bold, m.scale_ratio_a, m.sharpness, m.face_dilate, m.outline_width, m.outline_softness] { f(&mut o, v); }
        for v in m.outline_color { f(&mut o, v); }
        f(&mut o, m.padding);
        let mut keys: Vec<&u32> = self.chars.keys().collect();
        keys.sort();
        u(&mut o, keys.len() as u32);
        for k in keys {
            let g = &self.chars[k];
            u(&mut o, *k);
            for v in [g.width, g.height, g.bearing_x, g.bearing_y, g.advance, g.rx, g.ry, g.rw, g.rh, g.scale] { f(&mut o, v); }
        }
        let mut kk: Vec<&(u32, u32)> = self.kerning.keys().collect();
        kk.sort();
        u(&mut o, kk.len() as u32);
        for k in kk {
            let p = &self.kerning[k];
            u(&mut o, k.0);
            u(&mut o, k.1);
            for v in [p.first_x_placement, p.first_y_placement, p.first_x_advance, p.second_x_placement, p.second_y_placement] { f(&mut o, v); }
        }
        u(&mut o, self.atlas_w);
        u(&mut o, self.atlas_h);
        u(&mut o, 0);
        f(&mut o, self.atlas_padding);
        o.extend_from_slice(alpha);
        o
    }

    /// Parses a .jgf; `upload` makes the atlas texture (false in pure layout tests).
    pub fn read_jgf(b: &[u8], upload: bool) -> Option<FontAsset> {
        struct R<'a> { b: &'a [u8], p: usize }
        impl<'a> R<'a> {
            fn take(&mut self, n: usize) -> Option<&'a [u8]> { let s = self.b.get(self.p..self.p + n)?; self.p += n; Some(s) }
            fn u(&mut self) -> Option<u32> { let s = self.take(4)?; Some(u32::from_le_bytes([s[0], s[1], s[2], s[3]])) }
            fn fs(&mut self, n: usize) -> Option<Vec<f32>> {
                let s = self.take(n * 4)?;
                Some(s.chunks_exact(4).map(|c| f32::from_le_bytes([c[0], c[1], c[2], c[3]])).collect())
            }
        }
        let mut r = R { b, p: 0 };
        if r.take(4)? != b"JGF1" { return None; }
        let nl = r.u()? as usize;
        let name = String::from_utf8_lossy(r.take(nl)?).into_owned();
        let face = FaceInfo::from_arr(&r.fs(17)?);
        let st = r.fs(6)?;
        let sdf = r.u()? != 0;
        let m = r.fs(13)?;
        let material = FontMaterial {
            gradient_scale: m[0], weight_normal: m[1], weight_bold: m[2], scale_ratio_a: m[3], sharpness: m[4], face_dilate: m[5],
            outline_width: m[6], outline_softness: m[7], outline_color: [m[8], m[9], m[10], m[11]], padding: m[12],
        };
        let n = r.u()? as usize;
        let mut chars = HashMap::with_capacity(n);
        for _ in 0..n {
            let c = r.u()?;
            let g = r.fs(10)?;
            chars.insert(c, Glyph { width: g[0], height: g[1], bearing_x: g[2], bearing_y: g[3], advance: g[4], rx: g[5], ry: g[6], rw: g[7], rh: g[8], scale: g[9] });
        }
        let nk = r.u()? as usize;
        let mut kerning = HashMap::with_capacity(nk);
        for _ in 0..nk {
            let a = r.u()?;
            let c = r.u()?;
            let k = r.fs(5)?;
            kerning.insert((a, c), KernPair { first_x_placement: k[0], first_y_placement: k[1], first_x_advance: k[2], second_x_placement: k[3], second_y_placement: k[4] });
        }
        let aw = r.u()?;
        let ah = r.u()?;
        let _fmt = r.u()?;
        let pad = r.fs(1)?[0];
        let alpha = r.take((aw * ah) as usize)?;
        let texture = if upload {
            let mut rgba = vec![255u8; (aw * ah * 4) as usize];
            for (i, a) in alpha.iter().enumerate() { rgba[i * 4 + 3] = *a; }
            // The game's bitmap (pixel) font atlases use point filtering, the SDF ones bilinear.
            Some(if sdf { Texture::from_rgba(&name, aw, ah, &rgba, false, true) } else { Texture::from_rgba_point(&name, aw, ah, &rgba, true) })
        } else {
            None
        };
        Some(FontAsset {
            name,
            face,
            normal_style: st[0],
            normal_spacing_offset: st[1],
            bold_style: st[2],
            bold_spacing: st[3],
            italic_style: st[4],
            tab_size: st[5],
            sdf,
            material,
            chars,
            kerning,
            atlas_w: aw,
            atlas_h: ah,
            atlas_padding: pad,
            texture,
            fallbacks: Vec::new(),
        })
    }
}

thread_local! {
    static FONTS: RefCell<HashMap<String, Option<Gc<FontAsset>>>> = RefCell::new(HashMap::new());
    static ROOT: RefCell<String> = RefCell::new(String::from("/data"));
    static DEFAULT_FONT: RefCell<String> = RefCell::new(String::from("LiberationSans SDF"));
    static GLOBAL_FALLBACK: RefCell<Vec<String>> = RefCell::new(vec![String::from("LiberationSans SDF - Fallback")]);
}

/// Where `fonts/<name>.jgf` live (wasm: "/data", the host's data folder).
pub fn set_data_root(p: &str) { ROOT.with(|r| *r.borrow_mut() = p.to_string()); }
pub fn data_root() -> String { ROOT.with(|r| r.borrow().clone()) }

/// TMP_Settings.defaultFontAsset name.
pub fn set_default_font(name: &str) { DEFAULT_FONT.with(|r| *r.borrow_mut() = name.to_string()); }

/// A font asset by its TMP asset name (e.g. "Avdira_hint SDF", "5tall", "Charybdis"), loaded once.
pub fn get(name: &str) -> Option<Gc<FontAsset>> {
    if let Some(f) = FONTS.with(|f| f.borrow().get(name).cloned()) { return f; }
    let path = format!("{}/fonts/{}.jgf", data_root(), name);
    let f = match std::fs::read(&path) {
        Ok(b) => FontAsset::read_jgf(&b, true).map(Gc::new),
        Err(_) => None,
    };
    if f.is_none() { crate::warn!("font {name}: cannot load {path}"); }
    FONTS.with(|m| m.borrow_mut().insert(name.to_string(), f.clone()));
    f
}

/// Registers an already-built font (tests, generated fonts).
pub fn register(f: Gc<FontAsset>) { FONTS.with(|m| m.borrow_mut().insert(f.name.clone(), Some(f))); }

pub fn default_font() -> Option<Gc<FontAsset>> { get(&DEFAULT_FONT.with(|d| d.borrow().clone())) }

/// TMP_Settings.fallbackFontAssets.
pub fn global_fallbacks() -> Vec<Gc<FontAsset>> {
    GLOBAL_FALLBACK.with(|g| g.borrow().clone()).iter().filter_map(|n| get(n)).collect()
}

/// The font (this, its fallbacks, the global fallbacks, the default font) that has `c`.
pub fn find_glyph(font: &Gc<FontAsset>, c: u32) -> Option<(Gc<FontAsset>, Glyph)> {
    if let Some(g) = font.glyph(c) { return Some((font.clone(), *g)); }
    for f in &font.fallbacks { if let Some(g) = f.glyph(c) { return Some((f.clone(), *g)); } }
    for f in global_fallbacks() { if let Some(g) = f.glyph(c) { return Some((f.clone(), *g)); } }
    if let Some(f) = default_font() { if let Some(g) = f.glyph(c).copied() { return Some((f, g)); } }
    None
}
