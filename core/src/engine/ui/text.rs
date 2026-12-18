//! TextMeshPro: TMP_Text layout (TMP_Text.GenerateTextMesh, simplified but with TMP's metrics), the
//! TextMeshProUGUI graphic and the TextMeshPro (3D) component.
//!
//! Supported: SDF and bitmap fonts with fallbacks; alignment (all horizontal/vertical options, justified
//! drawn as left); word wrapping (word, then character breaks); auto size; character/word/line/paragraph
//! spacing; margins; font styles bold/italic/underline/strikethrough/upper/lower case; rich text tags
//! <b> <i> <u> <s> <color> <alpha> <size> <align> <cspace> <voffset> <sup> <sub> <br> <noparse>
//! <uppercase>/<lowercase> (unknown tags are drawn as text, like TMP); overflow Overflow / Truncate /
//! Ellipsis (others draw like Overflow); maxVisibleCharacters / maxVisibleLines / firstVisibleCharacter;
//! textInfo (characters, lines), bounds, textBounds, renderedWidth/Height, preferredWidth/Height;
//! outline (SDF material).
//!
//! The text colour is `TmpText::color` (TMP's m_fontColor, which TMP_Text.color returns), not the
//! Graphic's m_Color.

use super::canvas::fresh_base;
use super::draw::{UiPrim, UiVert};
use super::font::{self, FontAsset};
use super::graphic::GraphicBase;
use super::rect::{Rect, RectTransformExt};
use crate::engine::gc::Gc;
use crate::engine::render::shader;
use crate::engine::scene::{Base, Component};
use glam::{Vec2, Vec3, Vec4};
use std::rc::Rc;

/// TextAlignmentOptions (horizontal | vertical bits).
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct TextAlignment(pub u32);

impl TextAlignment {
    pub const TOP_LEFT: TextAlignment = TextAlignment(257);
    pub const TOP: TextAlignment = TextAlignment(258);
    pub const TOP_RIGHT: TextAlignment = TextAlignment(260);
    pub const TOP_JUSTIFIED: TextAlignment = TextAlignment(264);
    pub const LEFT: TextAlignment = TextAlignment(513);
    pub const CENTER: TextAlignment = TextAlignment(514);
    pub const RIGHT: TextAlignment = TextAlignment(516);
    pub const JUSTIFIED: TextAlignment = TextAlignment(520);
    pub const BOTTOM_LEFT: TextAlignment = TextAlignment(1025);
    pub const BOTTOM: TextAlignment = TextAlignment(1026);
    pub const BOTTOM_RIGHT: TextAlignment = TextAlignment(1028);
    pub const BASELINE_LEFT: TextAlignment = TextAlignment(2049);
    pub const BASELINE: TextAlignment = TextAlignment(2050);
    pub const MIDLINE_LEFT: TextAlignment = TextAlignment(4097);
    pub const MIDLINE: TextAlignment = TextAlignment(4098);
    pub const MIDLINE_RIGHT: TextAlignment = TextAlignment(4100);
    pub const CAPLINE_LEFT: TextAlignment = TextAlignment(8193);
    pub const CAPLINE: TextAlignment = TextAlignment(8194);
    pub const CAPLINE_RIGHT: TextAlignment = TextAlignment(8196);
    pub fn horizontal(self) -> u32 { self.0 & 0xFF }
    pub fn vertical(self) -> u32 { self.0 & 0xFF00 }
    pub fn with_horizontal(self, h: u32) -> TextAlignment { TextAlignment(self.vertical() | h) }
    pub fn with_vertical(self, v: u32) -> TextAlignment { TextAlignment(self.horizontal() | v) }
    /// From the serialized fields: m_textAlignment unless it is 65535 (Converted), else H | V.
    pub fn from_serialized(text_alignment: u32, h: u32, v: u32) -> TextAlignment {
        if text_alignment != 65535 && text_alignment != 0 { TextAlignment(text_alignment) } else { TextAlignment(h | v) }
    }
}

pub mod halign {
    pub const LEFT: u32 = 1;
    pub const CENTER: u32 = 2;
    pub const RIGHT: u32 = 4;
    pub const JUSTIFIED: u32 = 8;
    pub const FLUSH: u32 = 16;
    pub const GEOMETRY: u32 = 32;
}
pub mod valign {
    pub const TOP: u32 = 256;
    pub const MIDDLE: u32 = 512;
    pub const BOTTOM: u32 = 1024;
    pub const BASELINE: u32 = 2048;
    pub const GEOMETRY: u32 = 4096;
    pub const CAPLINE: u32 = 8192;
}

/// FontStyles flags.
pub mod style {
    pub const BOLD: u32 = 1;
    pub const ITALIC: u32 = 2;
    pub const UNDERLINE: u32 = 4;
    pub const LOWER_CASE: u32 = 8;
    pub const UPPER_CASE: u32 = 16;
    pub const SMALL_CAPS: u32 = 32;
    pub const STRIKETHROUGH: u32 = 64;
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Default)]
pub enum Overflow {
    #[default]
    Overflow = 0,
    Ellipsis = 1,
    Masking = 2,
    Truncate = 3,
    ScrollRect = 4,
    Page = 5,
    Linked = 6,
}

impl Overflow {
    pub fn from_i32(v: i32) -> Overflow {
        match v { 1 => Overflow::Ellipsis, 2 => Overflow::Masking, 3 => Overflow::Truncate, 4 => Overflow::ScrollRect, 5 => Overflow::Page, 6 => Overflow::Linked, _ => Overflow::Overflow }
    }
}

/// TMP_CharacterInfo (the fields the game can use).
#[derive(Clone, Debug)]
pub struct CharInfo {
    pub character: char,
    /// Index in the source string (bytes).
    pub index: usize,
    pub is_visible: bool,
    pub line_number: usize,
    pub bottom_left: Vec2,
    pub top_right: Vec2,
    pub origin: f32,
    pub x_advance: f32,
    pub base_line: f32,
    pub ascender: f32,
    pub descender: f32,
    pub point_size: f32,
    pub scale: f32,
    pub color: Vec4,
    pub style: u32,
}

/// TMP_LineInfo.
#[derive(Clone, Debug, Default)]
pub struct LineInfo {
    pub first_character_index: usize,
    pub last_character_index: usize,
    pub first_visible_character_index: usize,
    pub last_visible_character_index: usize,
    pub character_count: usize,
    pub visible_character_count: usize,
    /// lineInfo.maxAdvance (the pen after the last visible character).
    pub width: f32,
    pub ascender: f32,
    pub baseline: f32,
    pub descender: f32,
    pub line_height: f32,
    pub alignment: u32,
}

/// A visible glyph quad (local space of the text's RectTransform).
#[derive(Clone)]
pub struct PlacedGlyph {
    pub font: Gc<FontAsset>,
    /// bottom-left, top-left, top-right, bottom-right.
    pub quad: [Vec2; 4],
    pub uv_min: Vec2,
    pub uv_max: Vec2,
    pub color: Vec4,
    pub sdf_scale: f32,
    pub weight: f32,
    pub char_index: usize,
}

/// The result of laying out a text: TMP's textInfo plus the quads.
#[derive(Clone, Default)]
pub struct TextLayout {
    pub glyphs: Vec<PlacedGlyph>,
    pub characters: Vec<CharInfo>,
    pub lines: Vec<LineInfo>,
    /// Bounds of the mesh (quads with padding): TMP_Text.bounds.
    pub mesh_min: Vec2,
    pub mesh_max: Vec2,
    /// Bounds of the glyph metrics: TMP_Text.textBounds.
    pub text_min: Vec2,
    pub text_max: Vec2,
    pub font_size: f32,
    pub is_overflowing: bool,
}

impl TextLayout {
    pub fn character_count(&self) -> usize { self.characters.len() }
    pub fn line_count(&self) -> usize { self.lines.len() }
    /// TMP_Text.bounds (center, extents).
    pub fn bounds(&self) -> (Vec3, Vec3) {
        let c = (self.mesh_min + self.mesh_max) * 0.5;
        let e = (self.mesh_max - self.mesh_min) * 0.5;
        (c.extend(0.0), e.extend(0.0))
    }
    pub fn text_bounds(&self) -> (Vec3, Vec3) {
        let c = (self.text_min + self.text_max) * 0.5;
        let e = (self.text_max - self.text_min) * 0.5;
        (c.extend(0.0), e.extend(0.0))
    }
    pub fn rendered_width(&self) -> f32 { (self.text_max.x - self.text_min.x).max(0.0) }
    pub fn rendered_height(&self) -> f32 { (self.text_max.y - self.text_min.y).max(0.0) }
}

/// Everything TMP_Text serializes that layout reads (shared by TextMeshProUGUI and TextMeshPro).
#[derive(Clone)]
pub struct TmpText {
    pub text: String,
    pub font: Option<Gc<FontAsset>>,
    pub font_size: f32,
    pub auto_size: bool,
    pub font_size_min: f32,
    pub font_size_max: f32,
    pub font_style: u32,
    pub alignment: TextAlignment,
    pub word_wrapping: bool,
    pub overflow: Overflow,
    pub character_spacing: f32,
    pub word_spacing: f32,
    pub line_spacing: f32,
    pub paragraph_spacing: f32,
    /// Left, top, right, bottom.
    pub margin: Vec4,
    pub rich_text: bool,
    pub max_visible_characters: i32,
    pub max_visible_lines: i32,
    pub first_visible_character: i32,
    /// m_fontColor (TMP_Text.color).
    pub color: Vec4,
    /// UGUI texts are orthographic (scale 1); 3D TextMeshPro uses 0.1.
    pub is_orthographic: bool,
    /// Material instance overrides (fontMaterial); negative = the font's material.
    pub outline_width: f32,
    pub outline_color: Vec4,
    pub face_dilate: f32,
    pub extra_padding: bool,
    /// m_enableVertexGradient + m_fontColorGradient: each glyph's corner colours are multiplied by the
    /// gradient's corners (TMP_Text SaveGlyphVertexInfo), in quad order bottom-left, top-left, top-right,
    /// bottom-right. None = off.
    pub vertex_gradient: Option<[Vec4; 4]>,
    pub(crate) cache: Option<(u64, Rc<TextLayout>)>,
}

impl Default for TmpText {
    fn default() -> Self {
        TmpText {
            text: String::new(),
            font: None,
            font_size: 36.0,
            auto_size: false,
            font_size_min: 18.0,
            font_size_max: 72.0,
            font_style: 0,
            alignment: TextAlignment::TOP_LEFT,
            word_wrapping: true,
            overflow: Overflow::Overflow,
            character_spacing: 0.0,
            word_spacing: 0.0,
            line_spacing: 0.0,
            paragraph_spacing: 0.0,
            margin: Vec4::ZERO,
            rich_text: true,
            max_visible_characters: 99999,
            max_visible_lines: 99999,
            first_visible_character: 0,
            color: Vec4::ONE,
            is_orthographic: true,
            outline_width: -1.0,
            outline_color: Vec4::new(0.0, 0.0, 0.0, 1.0),
            face_dilate: -1.0,
            extra_padding: false,
            vertex_gradient: None,
            cache: None,
        }
    }
}

// ---------------------------------------------------------------- rich text

#[derive(Clone, Copy, Debug)]
struct Style {
    size: f32,
    color: Vec4,
    flags: u32,
    align: Option<u32>,
    cspace: f32,
    voffset: f32,
    script: i8,
}

#[derive(Clone, Copy, Debug)]
struct RChar {
    ch: char,
    src: usize,
    st: Style,
}

fn parse_size(v: &str, base: f32, cur: f32) -> Option<f32> {
    let v = v.trim().trim_matches('"');
    if let Some(p) = v.strip_suffix('%') { return p.parse::<f32>().ok().map(|x| base * x / 100.0); }
    if let Some(p) = v.strip_suffix("em") { return p.parse::<f32>().ok().map(|x| base * x); }
    let px = v.strip_suffix("px").unwrap_or(v);
    if px.starts_with('+') || px.starts_with('-') { return px.parse::<f32>().ok().map(|x| cur + x); }
    px.parse::<f32>().ok()
}

fn parse_len(v: &str, em: f32) -> Option<f32> {
    let v = v.trim().trim_matches('"');
    if let Some(p) = v.strip_suffix("em") { return p.parse::<f32>().ok().map(|x| x * em); }
    if let Some(p) = v.strip_suffix('%') { return p.parse::<f32>().ok().map(|x| x * em / 100.0); }
    v.strip_suffix("px").unwrap_or(v).parse::<f32>().ok()
}

fn parse_rich(t: &TmpText, size: f32) -> Vec<RChar> {
    let base = Style { size, color: t.color, flags: t.font_style, align: None, cspace: 0.0, voffset: 0.0, script: 0 };
    let mut out = Vec::new();
    let mut st = base;
    let mut colors: Vec<Vec4> = Vec::new();
    let mut sizes: Vec<f32> = Vec::new();
    let mut bold = 0i32;
    let mut italic = 0i32;
    let mut noparse = false;
    let s = &t.text;
    let mut i = 0;
    while i < s.len() {
        let ch = s[i..].chars().next().unwrap();
        if t.rich_text && ch == '<' {
            if let Some(end) = s[i..].find('>') {
                let tag = &s[i + 1..i + end];
                let (name, val) = match tag.split_once('=') { Some((a, b)) => (a.trim(), Some(b.trim())), None => (tag.trim(), None) };
                let lname = name.to_ascii_lowercase();
                let mut ok = true;
                if noparse {
                    ok = lname == "/noparse";
                    if ok { noparse = false; }
                } else {
                    match (lname.as_str(), val) {
                        ("b", None) => { bold += 1; st.flags |= style::BOLD; }
                        ("/b", None) => { bold -= 1; if bold <= 0 && base.flags & style::BOLD == 0 { st.flags &= !style::BOLD; } }
                        ("i", None) => { italic += 1; st.flags |= style::ITALIC; }
                        ("/i", None) => { italic -= 1; if italic <= 0 && base.flags & style::ITALIC == 0 { st.flags &= !style::ITALIC; } }
                        ("u", None) => st.flags |= style::UNDERLINE,
                        ("/u", None) => st.flags &= !style::UNDERLINE | (base.flags & style::UNDERLINE),
                        ("s", None) => st.flags |= style::STRIKETHROUGH,
                        ("/s", None) => st.flags &= !style::STRIKETHROUGH | (base.flags & style::STRIKETHROUGH),
                        ("uppercase", None) | ("allcaps", None) => st.flags |= style::UPPER_CASE,
                        ("/uppercase", None) | ("/allcaps", None) => st.flags &= !style::UPPER_CASE,
                        ("lowercase", None) => st.flags |= style::LOWER_CASE,
                        ("/lowercase", None) => st.flags &= !style::LOWER_CASE,
                        ("color", Some(v)) => {
                            let v = v.trim_matches('"');
                            match super::parse_hex_color(v).or_else(|| super::named_color(v)) {
                                Some(c) => { colors.push(st.color); st.color = c; }
                                None => ok = false,
                            }
                        }
                        ("/color", None) => st.color = colors.pop().unwrap_or(base.color),
                        ("alpha", Some(v)) => {
                            let v = v.trim_matches('"').trim_start_matches('#');
                            match u8::from_str_radix(v, 16) { Ok(a) => st.color.w = a as f32 / 255.0, Err(_) => ok = false }
                        }
                        ("size", Some(v)) => match parse_size(v, base.size, st.size) {
                            Some(x) => { sizes.push(st.size); st.size = x; }
                            None => ok = false,
                        },
                        ("/size", None) => st.size = sizes.pop().unwrap_or(base.size),
                        ("align", Some(v)) => {
                            st.align = match v.trim_matches('"').to_ascii_lowercase().as_str() {
                                "left" => Some(halign::LEFT),
                                "center" => Some(halign::CENTER),
                                "right" => Some(halign::RIGHT),
                                "justified" => Some(halign::JUSTIFIED),
                                "flush" => Some(halign::FLUSH),
                                _ => { ok = false; None }
                            }
                        }
                        ("/align", None) => st.align = None,
                        ("cspace", Some(v)) => match parse_len(v, st.size) { Some(x) => st.cspace = x, None => ok = false },
                        ("/cspace", None) => st.cspace = 0.0,
                        ("voffset", Some(v)) => match parse_len(v, st.size) { Some(x) => st.voffset = x, None => ok = false },
                        ("/voffset", None) => st.voffset = 0.0,
                        ("sup", None) => st.script = 1,
                        ("sub", None) => st.script = -1,
                        ("/sup", None) | ("/sub", None) => st.script = 0,
                        ("br", None) => out.push(RChar { ch: '\n', src: i, st }),
                        ("noparse", None) => noparse = true,
                        _ => ok = false,
                    }
                }
                if ok {
                    i += end + 1;
                    continue;
                }
            }
        }
        let mut c = ch;
        if st.flags & style::UPPER_CASE != 0 { c = c.to_uppercase().next().unwrap_or(c); }
        if st.flags & style::LOWER_CASE != 0 { c = c.to_lowercase().next().unwrap_or(c); }
        out.push(RChar { ch: c, src: i, st });
        i += ch.len_utf8();
    }
    out
}

// ---------------------------------------------------------------- layout

struct Placed {
    rc: RChar,
    font: Option<(Gc<FontAsset>, font::Glyph)>,
    x: f32,
    adv: f32,
    elem_scale: f32,
    font_scale: f32,
    line: usize,
}

struct LineAcc {
    first: usize,
    asc: f32,
    desc: f32,
    gap: f32,
    em: f32,
    newline: bool,
}

fn is_space(c: char) -> bool { c == ' ' || c == '\t' || c == '\u{A0}' || c == '\u{200B}' || c == '\u{3000}' }

/// One layout pass at `size` (no alignment yet). Returns placed chars, lines and whether a word had to
/// be broken.
fn place(t: &TmpText, f: &Gc<FontAsset>, size: f32, wrap: Option<f32>) -> (Vec<Placed>, Vec<LineAcc>, bool) {
    let rich = parse_rich(t, size);
    let ortho = if t.is_orthographic { 1.0 } else { 0.1 };
    let mut placed: Vec<Placed> = Vec::with_capacity(rich.len());
    let mut lines: Vec<LineAcc> = Vec::new();
    let mut forced = false;
    let new_line = |lines: &mut Vec<LineAcc>, first: usize| lines.push(LineAcc { first, asc: f32::MIN, desc: f32::MAX, gap: 0.0, em: 0.0, newline: false });
    new_line(&mut lines, 0);
    let mut pen = 0.0f32;
    let mut last_space: Option<usize> = None;
    let mut i = 0;
    let mut prev_char: Option<(u32, usize)> = None;
    while i < rich.len() {
        let rc = rich[i];
        let st = rc.st;
        let mut sz = st.size;
        let mut yoff = st.voffset;
        let fs0 = f.face.point_size.max(1.0);
        if st.script != 0 {
            let (k, off) = if st.script > 0 { (f.face.superscript_size, f.face.superscript_offset) } else { (f.face.subscript_size, f.face.subscript_offset) };
            yoff += off * sz / fs0 * f.face.scale * ortho;
            sz *= if k > 0.0 { k } else { 0.5 };
        }
        let em = sz * 0.01 * ortho;
        let line = lines.len() - 1;
        if rc.ch == '\n' {
            {
                let l = lines.last_mut().unwrap();
                let fsc = sz / fs0 * f.face.scale * ortho;
                l.asc = l.asc.max(f.face.ascent_line * fsc);
                l.desc = l.desc.min(f.face.descent_line * fsc);
                l.gap = (f.face.line_height - (f.face.ascent_line - f.face.descent_line)) * fsc;
                l.em = em;
                l.newline = true;
            }
            placed.push(Placed { rc, font: None, x: pen, adv: 0.0, elem_scale: 0.0, font_scale: 0.0, line, });
            new_line(&mut lines, placed.len());
            pen = 0.0;
            last_space = None;
            prev_char = None;
            i += 1;
            continue;
        }
        if rc.ch == '\r' { i += 1; continue; }
        let code = rc.ch as u32;
        let found = font::find_glyph(f, code).or_else(|| if is_space(rc.ch) { font::find_glyph(f, 32) } else { None });
        let (gf, g) = match found {
            Some(x) => x,
            None => match font::find_glyph(f, 0x25A1).or_else(|| font::find_glyph(f, '?' as u32)) {
                Some(x) => x,
                None => { i += 1; continue; }
            },
        };
        let fsc = sz / gf.face.point_size.max(1.0) * gf.face.scale * ortho;
        let es = fsc * g.scale;
        let bold = st.flags & style::BOLD != 0;
        let bold_sp = if bold { gf.bold_spacing } else { 0.0 };
        let mut adv = g.advance * es + (gf.normal_spacing_offset + t.character_spacing + bold_sp) * em + st.cspace;
        if rc.ch == ' ' { adv += t.word_spacing * em; }
        let mut kern_x = 0.0;
        if let Some((pc, pi)) = prev_char {
            if let Some(k) = gf.kerning.get(&(pc, code)) {
                kern_x = k.second_x_placement * es;
                if let Some(p) = placed.get_mut(pi) { p.adv += k.first_x_advance * es; pen += k.first_x_advance * es; }
            }
        }
        if rc.ch == '\t' {
            let tab = gf.face.tab_width * gf.tab_size * es;
            if tab > 0.0 { adv = tab - pen.rem_euclid(tab); }
        }
        // Word wrap (TMP: the pen plus this glyph's advance past the width).
        if let Some(w) = wrap {
            if !is_space(rc.ch) && pen + g.advance * es > w + 0.001 && placed.len() > lines.last().unwrap().first {
                match last_space {
                    Some(s) => {
                        i = rich_index_after(&rich, &placed, s);
                        placed.truncate(s + 1);
                    }
                    None => { forced = true; }
                }
                {
                    let l = lines.last_mut().unwrap();
                    l.gap = (gf.face.line_height - (gf.face.ascent_line - gf.face.descent_line)) * fsc;
                    l.em = em;
                }
                new_line(&mut lines, placed.len());
                // Recompute line metrics of the finished line from what stayed on it.
                recompute_line(&placed, &mut lines, f);
                pen = 0.0;
                last_space = None;
                prev_char = None;
                continue;
            }
        }
        {
            let l = lines.last_mut().unwrap();
            l.asc = l.asc.max(gf.face.ascent_line * fsc + yoff);
            l.desc = l.desc.min(gf.face.descent_line * fsc + yoff);
            l.gap = (gf.face.line_height - (gf.face.ascent_line - gf.face.descent_line)) * fsc;
            l.em = em;
        }
        let mut rc2 = rc;
        rc2.st.voffset = yoff;
        placed.push(Placed { rc: rc2, font: Some((gf.clone(), g)), x: pen + kern_x, adv, elem_scale: es, font_scale: fsc, line });
        if is_space(rc.ch) { last_space = Some(placed.len() - 1); }
        prev_char = Some((code, placed.len() - 1));
        pen += adv;
        i += 1;
    }
    // Empty last line metrics.
    let fsc = t.font_size_for(size) / f.face.point_size.max(1.0) * f.face.scale * ortho;
    for l in lines.iter_mut() {
        if l.asc == f32::MIN { l.asc = f.face.ascent_line * fsc; l.desc = f.face.descent_line * fsc; l.gap = (f.face.line_height - (f.face.ascent_line - f.face.descent_line)) * fsc; l.em = size * 0.01 * ortho; }
    }
    (placed, lines, forced)
}

/// Index in `rich` of the char after placed[s] (placed keeps source order).
fn rich_index_after(rich: &[RChar], placed: &[Placed], s: usize) -> usize {
    let src = placed[s].rc.src;
    rich.iter().position(|r| r.src > src).unwrap_or(rich.len())
}

fn recompute_line(placed: &[Placed], lines: &mut [LineAcc], _f: &Gc<FontAsset>) {
    let n = lines.len();
    if n < 2 { return; }
    let (first, end) = (lines[n - 2].first, lines[n - 1].first);
    let mut asc = f32::MIN;
    let mut desc = f32::MAX;
    for p in &placed[first..end] {
        if let Some((gf, _)) = &p.font {
            asc = asc.max(gf.face.ascent_line * p.font_scale + p.rc.st.voffset);
            desc = desc.min(gf.face.descent_line * p.font_scale + p.rc.st.voffset);
        }
    }
    if asc != f32::MIN { lines[n - 2].asc = asc; lines[n - 2].desc = desc; }
}

impl TmpText {
    fn font_size_for(&self, s: f32) -> f32 { s }

    pub fn resolved_font(&self) -> Option<Gc<FontAsset>> { self.font.clone().or_else(font::default_font) }

    fn key(&self, rect: Rect) -> u64 {
        let mut h: u64 = 0xcbf29ce484222325;
        let mut mix = |w: u64| { h ^= w; h = h.wrapping_mul(0x100000001b3); };
        for b in self.text.bytes() { mix(b as u64); }
        mix(self.font.as_ref().map(|f| f.addr() as u64).unwrap_or(0));
        for f in [
            self.font_size, self.font_size_min, self.font_size_max, self.character_spacing, self.word_spacing, self.line_spacing,
            self.paragraph_spacing, self.margin.x, self.margin.y, self.margin.z, self.margin.w, self.color.x, self.color.y, self.color.z,
            self.color.w, rect.x, rect.y, rect.width, rect.height, self.outline_width, self.face_dilate,
        ] { mix(f.to_bits() as u64); }
        mix(self.auto_size as u64 | (self.word_wrapping as u64) << 1 | (self.rich_text as u64) << 2 | (self.is_orthographic as u64) << 3);
        mix(self.font_style as u64);
        mix(self.alignment.0 as u64);
        mix(self.overflow as u64);
        mix(self.max_visible_characters as i64 as u64);
        mix(self.max_visible_lines as i64 as u64);
        mix(self.first_visible_character as i64 as u64);
        h
    }

    fn area(&self, rect: Rect) -> (f32, f32, f32, f32) {
        let m = self.margin;
        (rect.x + m.x, rect.x_max() - m.z, rect.y + m.w, rect.y_max() - m.y)
    }

    /// Laid out text for a rect (cached until something changes).
    pub fn layout(&mut self, rect: Rect) -> Rc<TextLayout> {
        let k = self.key(rect);
        if let Some((ck, l)) = &self.cache { if *ck == k { return l.clone(); } }
        let l = Rc::new(self.compute(rect));
        self.cache = Some((k, l.clone()));
        l
    }

    /// Height of all lines (top ascender to bottom descender) and max line width.
    fn measure(&self, f: &Gc<FontAsset>, size: f32, wrap: Option<f32>) -> (f32, f32, bool, usize) {
        let (placed, lines, forced) = place(self, f, size, wrap);
        let (offs, _) = line_offsets(&lines, self);
        let mut maxw = 0.0f32;
        for (li, _) in lines.iter().enumerate() { maxw = maxw.max(line_width(&placed, &lines, li, self)); }
        let last = lines.len() - 1;
        let h = lines[0].asc - (offs[last] + lines[last].desc);
        (h, maxw, forced, lines.len())
    }

    /// TMP_Text.preferredWidth (no wrapping, max size when auto sizing, with margins).
    pub fn preferred_width(&self) -> f32 {
        let Some(f) = self.resolved_font() else { return 0.0 };
        let size = if self.auto_size { self.font_size_max } else { self.font_size };
        self.measure(&f, size, None).1 + self.margin.x + self.margin.z
    }
    /// TMP_Text.preferredHeight at a width (wrapping), with margins.
    pub fn preferred_height_for(&self, width: f32) -> f32 {
        let Some(f) = self.resolved_font() else { return 0.0 };
        let size = if self.auto_size { self.font_size_max } else { self.font_size };
        let w = width - self.margin.x - self.margin.z;
        let wrap = if self.word_wrapping { Some(w) } else { None };
        self.measure(&f, size, wrap).0 + self.margin.y + self.margin.w
    }

    fn compute(&self, rect: Rect) -> TextLayout {
        let Some(f) = self.resolved_font() else { return TextLayout::default() };
        let (left, right, bottom, top) = self.area(rect);
        let width = (right - left).max(0.0);
        let height = (top - bottom).max(0.0);
        let wrap = if self.word_wrapping { Some(width) } else { None };
        let mut size = self.font_size;
        if self.auto_size {
            let fits = |s: f32| {
                let (h, w, forced, _) = self.measure(&f, s, wrap);
                h <= height + 0.01 && (self.word_wrapping && !forced || w <= width + 0.01)
            };
            let (mut lo, mut hi) = (self.font_size_min, self.font_size_max.max(self.font_size_min));
            if fits(hi) { size = hi; } else if !fits(lo) { size = lo; } else {
                for _ in 0..12 {
                    let mid = (lo + hi) * 0.5;
                    if fits(mid) { lo = mid; } else { hi = mid; }
                }
                size = (lo * 100.0).floor() / 100.0;
            }
        }
        let (placed, lines, _) = place(self, &f, size, wrap);
        let (offs, _) = line_offsets(&lines, self);
        let last = lines.len() - 1;
        let text_top = lines[0].asc;
        let text_bottom = offs[last] + lines[last].desc;
        let cy = (top + bottom) * 0.5;
        // Geometry extents (glyph quads, baseline-0 space) for the Geometry/Midline alignment.
        let mut gmin = f32::MAX;
        let mut gmax = f32::MIN;
        for p in &placed {
            if let Some((_, g)) = &p.font {
                if is_space(p.rc.ch) || g.width == 0.0 { continue; }
                let b = offs[p.line] + p.rc.st.voffset;
                gmax = gmax.max(b + g.bearing_y * p.elem_scale);
                gmin = gmin.min(b + (g.bearing_y - g.height) * p.elem_scale);
            }
        }
        if gmin > gmax { gmin = 0.0; gmax = 0.0; }
        let y0 = match self.alignment.vertical() {
            valign::TOP => top - text_top,
            valign::BOTTOM => bottom - text_bottom,
            valign::BASELINE => cy,
            valign::GEOMETRY => cy - (gmax + gmin) * 0.5,
            valign::CAPLINE => cy - f.face.cap_line * size / f.face.point_size.max(1.0) * f.face.scale * 0.5,
            _ => cy - (text_top + text_bottom) * 0.5,
        };
        let mut out = TextLayout { font_size: size, ..Default::default() };
        out.is_overflowing = text_top - text_bottom > height + 0.01;
        let (mut mmin, mut mmax) = (Vec2::splat(f32::MAX), Vec2::splat(f32::MIN));
        let (mut tmin, mut tmax) = (Vec2::splat(f32::MAX), Vec2::splat(f32::MIN));
        let truncating = matches!(self.overflow, Overflow::Truncate | Overflow::Ellipsis);
        let mut last_drawn_line: Option<usize> = None;
        for (li, l) in lines.iter().enumerate() {
            let baseline = y0 + offs[li];
            let end = if li + 1 < lines.len() { lines[li + 1].first } else { placed.len() };
            let lw = line_width(&placed, &lines, li, self);
            let h = placed.get(l.first).and_then(|p| p.rc.st.align).unwrap_or(self.alignment.horizontal());
            let x0 = match h {
                halign::CENTER => (left + right) * 0.5 - lw * 0.5,
                halign::RIGHT => right - lw,
                halign::GEOMETRY => {
                    let (mut a, mut b) = (f32::MAX, f32::MIN);
                    for p in &placed[l.first..end] {
                        if let Some((_, g)) = &p.font { if !is_space(p.rc.ch) { a = a.min(p.x + g.bearing_x * p.elem_scale); b = b.max(p.x + (g.bearing_x + g.width) * p.elem_scale); } }
                    }
                    if a > b { left } else { (left + right) * 0.5 - (a + b) * 0.5 }
                }
                _ => left,
            };
            let mut info = LineInfo {
                first_character_index: out.characters.len(),
                last_character_index: out.characters.len(),
                first_visible_character_index: usize::MAX,
                last_visible_character_index: 0,
                width: lw,
                ascender: baseline + l.asc,
                baseline,
                descender: baseline + l.desc,
                line_height: l.asc - l.desc + l.gap,
                alignment: h,
                ..Default::default()
            };
            let line_hidden = li as i32 >= self.max_visible_lines || truncating && (baseline + l.desc < bottom - 0.01) && li > 0;
            if !line_hidden { last_drawn_line = Some(li); }
            for p in &placed[l.first..end] {
                let ci = out.characters.len();
                let (asc, desc) = p.font.as_ref().map(|(gf, _)| (gf.face.ascent_line * p.font_scale, gf.face.descent_line * p.font_scale)).unwrap_or((l.asc, l.desc));
                let b = baseline + p.rc.st.voffset;
                let mut ch = CharInfo {
                    character: p.rc.ch,
                    index: p.rc.src,
                    is_visible: false,
                    line_number: li,
                    bottom_left: Vec2::new(x0 + p.x, b + desc),
                    top_right: Vec2::new(x0 + p.x + p.adv, b + asc),
                    origin: x0 + p.x,
                    x_advance: x0 + p.x + p.adv,
                    base_line: b,
                    ascender: b + asc,
                    descender: b + desc,
                    point_size: p.rc.st.size,
                    scale: p.elem_scale,
                    color: p.rc.st.color,
                    style: p.rc.st.flags,
                };
                if let Some((gf, g)) = &p.font {
                    if !is_space(p.rc.ch) && g.width > 0.0 && p.rc.ch != '\n' {
                        ch.is_visible = true;
                        let es = p.elem_scale;
                        let bold = p.rc.st.flags & style::BOLD != 0;
                        let mut pad = gf.material_padding() + if self.extra_padding { 4.0 } else { 0.0 };
                        let sp = gf.style_padding(bold);
                        if gf.sdf && sp + pad > gf.material.gradient_scale { pad = gf.material.gradient_scale - sp; }
                        let pp = pad + sp;
                        let ox = x0 + p.x;
                        let tl = Vec2::new(ox + (g.bearing_x - pp) * es, b + (g.bearing_y + pp) * es);
                        let br = Vec2::new(ox + (g.bearing_x + g.width + pp) * es, b + (g.bearing_y - g.height - pp) * es);
                        let mut quad = [Vec2::new(tl.x, br.y), tl, Vec2::new(br.x, tl.y), br];
                        if p.rc.st.flags & style::ITALIC != 0 {
                            let shear = gf.italic_style * 0.01;
                            let top_s = shear * ((g.bearing_y + pp) * es);
                            let bot_s = shear * ((g.bearing_y - g.height - pp) * es);
                            quad[1].x += top_s; quad[2].x += top_s; quad[0].x += bot_s; quad[3].x += bot_s;
                        }
                        let (aw, ah) = (gf.atlas_w.max(1) as f32, gf.atlas_h.max(1) as f32);
                        let uv_min = Vec2::new((g.rx - pp) / aw, (g.ry - pp) / ah);
                        let uv_max = Vec2::new((g.rx + g.rw + pp) / aw, (g.ry + g.rh + pp) / ah);
                        let m = &gf.material;
                        let dil = if self.face_dilate >= 0.0 { self.face_dilate } else { m.face_dilate };
                        let wgt = ((if bold { m.weight_bold } else { m.weight_normal }) / 4.0 + dil) * m.scale_ratio_a * 0.5;
                        let gt = Vec2::new(ox + g.bearing_x * es, b + g.bearing_y * es);
                        let gb = Vec2::new(ox + (g.bearing_x + g.width) * es, b + (g.bearing_y - g.height) * es);
                        tmin = tmin.min(Vec2::new(gt.x, gb.y));
                        tmax = tmax.max(Vec2::new(gb.x, gt.y));
                        for q in quad { mmin = mmin.min(q); mmax = mmax.max(q); }
                        let shown = !line_hidden && (ci as i32) < self.max_visible_characters && ci as i32 >= self.first_visible_character;
                        if shown {
                            out.glyphs.push(PlacedGlyph {
                                font: gf.clone(),
                                quad,
                                uv_min,
                                uv_max,
                                color: p.rc.st.color,
                                sdf_scale: if gf.sdf { m.gradient_scale * (m.sharpness + 1.0) * es } else { 0.0 },
                                weight: wgt,
                                char_index: ci,
                            });
                        }
                        if info.first_visible_character_index == usize::MAX { info.first_visible_character_index = ci; }
                        info.last_visible_character_index = ci;
                        info.visible_character_count += 1;
                    }
                }
                info.character_count += 1;
                info.last_character_index = ci;
                out.characters.push(ch);
            }
            if info.first_visible_character_index == usize::MAX { info.first_visible_character_index = info.first_character_index; }
            out.lines.push(info);
        }
        if truncating {
            // Lines wider than the rect (no wrapping): Ellipsis replaces the end, Truncate cuts it.
            for li in 0..out.lines.len() {
                if out.lines[li].width <= width + 0.01 || self.word_wrapping { continue; }
                if self.overflow == Overflow::Ellipsis {
                    self.apply_ellipsis(&f, &mut out, li, right);
                } else {
                    let chars = &out.characters;
                    out.glyphs.retain(|g| { let c = &chars[g.char_index]; c.line_number != li || c.x_advance <= right + 0.01 });
                }
            }
            if self.overflow == Overflow::Ellipsis && out.is_overflowing {
                if let Some(ll) = last_drawn_line {
                    let chars = &out.characters;
                    out.glyphs.retain(|g| chars[g.char_index].line_number <= ll);
                    self.apply_ellipsis(&f, &mut out, ll, right);
                }
            }
        }
        self.decorations(&f, &mut out);
        if mmin.x > mmax.x { mmin = Vec2::ZERO; mmax = Vec2::ZERO; }
        if tmin.x > tmax.x { tmin = Vec2::ZERO; tmax = Vec2::ZERO; }
        out.mesh_min = mmin;
        out.mesh_max = mmax;
        out.text_min = tmin;
        out.text_max = tmax;
        out
    }

    /// Replaces the end of line `li` with an ellipsis (U+2026, else '.') that fits before `right`.
    fn apply_ellipsis(&self, f: &Gc<FontAsset>, out: &mut TextLayout, li: usize, right: f32) {
        let Some((gf, g)) = font::find_glyph(f, 0x2026).or_else(|| font::find_glyph(f, '.' as u32)) else { return };
        let on_line: Vec<usize> = (0..out.glyphs.len()).filter(|&i| out.characters[out.glyphs[i].char_index].line_number == li).collect();
        let Some(&last) = on_line.last() else { return };
        let scale = out.characters[out.glyphs[last].char_index].scale;
        let ew = g.advance * scale;
        // Drop glyphs from the end of the line until the ellipsis fits after the last kept one.
        let mut keep = on_line.len();
        while keep > 1 && out.characters[out.glyphs[on_line[keep - 1]].char_index].x_advance + ew > right { keep -= 1; }
        let anchor = out.characters[out.glyphs[on_line[keep - 1]].char_index].clone();
        let anchor_idx = out.glyphs[on_line[keep - 1]].char_index;
        let drop: Vec<usize> = on_line[keep..].to_vec();
        let mut i = 0;
        out.glyphs.retain(|_| { let d = drop.contains(&i); i += 1; !d });
        let pp = gf.material_padding() + gf.style_padding(false);
        let ox = anchor.x_advance;
        let b = anchor.base_line;
        let tl = Vec2::new(ox + (g.bearing_x - pp) * scale, b + (g.bearing_y + pp) * scale);
        let br = Vec2::new(ox + (g.bearing_x + g.width + pp) * scale, b + (g.bearing_y - g.height - pp) * scale);
        let (aw, ah) = (gf.atlas_w.max(1) as f32, gf.atlas_h.max(1) as f32);
        let m = gf.material;
        out.glyphs.push(PlacedGlyph {
            font: gf.clone(),
            quad: [Vec2::new(tl.x, br.y), tl, Vec2::new(br.x, tl.y), br],
            uv_min: Vec2::new((g.rx - pp) / aw, (g.ry - pp) / ah),
            uv_max: Vec2::new((g.rx + g.rw + pp) / aw, (g.ry + g.rh + pp) / ah),
            color: anchor.color,
            sdf_scale: if gf.sdf { m.gradient_scale * (m.sharpness + 1.0) * scale } else { 0.0 },
            weight: (m.weight_normal / 4.0 + m.face_dilate) * m.scale_ratio_a * 0.5,
            char_index: anchor_idx,
        });
    }
    /// Underline and strikethrough: the '_' glyph (with its padding) stretched along the run, its middle
    /// column sampled, centred on the font's underline / strikethrough line (TMP draws them the same way).
    fn decorations(&self, f: &Gc<FontAsset>, out: &mut TextLayout) {
        let Some((uf, ug)) = font::find_glyph(f, '_' as u32) else { return };
        let (aw, ah) = (uf.atlas_w.max(1) as f32, uf.atlas_h.max(1) as f32);
        let pad = uf.material_padding() + uf.style_padding(false);
        let ux = (ug.rx + ug.rw * 0.5) / aw;
        let (v0, v1) = ((ug.ry - pad) / ah, (ug.ry + ug.rh + pad) / ah);
        let half = (ug.rh * 0.5 + pad).max(0.5);
        let mut extra = Vec::new();
        // (line, x0, x1, centre y, scale, colour, bold)
        type Run = (usize, f32, f32, f32, f32, Vec4, bool);
        for flag in [style::UNDERLINE, style::STRIKETHROUGH] {
            let mut run: Option<Run> = None;
            let flush = |run: &mut Option<Run>, extra: &mut Vec<PlacedGlyph>| {
                if let Some((_, a, b, y, sc, c, bold)) = run.take() {
                    let m = uf.material;
                    let h = half * sc;
                    extra.push(PlacedGlyph {
                        font: uf.clone(),
                        quad: [Vec2::new(a, y - h), Vec2::new(a, y + h), Vec2::new(b, y + h), Vec2::new(b, y - h)],
                        uv_min: Vec2::new(ux, v0),
                        uv_max: Vec2::new(ux, v1),
                        color: c,
                        sdf_scale: if uf.sdf { m.gradient_scale * (m.sharpness + 1.0) * sc } else { 0.0 },
                        weight: ((if bold { m.weight_bold } else { m.weight_normal }) / 4.0 + m.face_dilate) * m.scale_ratio_a * 0.5,
                        char_index: 0,
                    });
                }
            };
            for ch in &out.characters {
                let on = ch.style & flag != 0 && ch.character != '\n';
                match (&mut run, on) {
                    (Some(r), true) if r.0 == ch.line_number => { r.2 = ch.x_advance; }
                    (_, true) => {
                        flush(&mut run, &mut extra);
                        let sc = ch.scale;
                        let off = if flag == style::UNDERLINE { uf.face.underline_offset } else { uf.face.strikethrough_offset };
                        // The '_' glyph's own centre sits at bearing_y - height / 2; move it onto the line.
                        let centre = ch.base_line + off * sc;
                        run = Some((ch.line_number, ch.origin, ch.x_advance, centre, sc, ch.color, ch.style & style::BOLD != 0));
                    }
                    (_, false) => flush(&mut run, &mut extra),
                }
            }
            flush(&mut run, &mut extra);
        }
        out.glyphs.extend(extra);
    }
    /// The prims for a layout (one per font texture).
    pub fn emit(&self, l: &TextLayout, out: &mut Vec<UiPrim>) {
        let mut prims: Vec<UiPrim> = Vec::new();
        for g in &l.glyphs {
            let tex = g.font.texture_id();
            let sh = if g.font.sdf { shader::UI_SDF } else { shader::UI };
            let idx = match prims.iter().position(|p| p.tex == tex && p.shader == sh) {
                Some(i) => i,
                None => {
                    let mut p = UiPrim::new(tex, sh);
                    if g.font.sdf {
                        let m = g.font.material;
                        let (ow, oc) = if self.outline_width >= 0.0 { (self.outline_width, self.outline_color.to_array()) } else { (m.outline_width, m.outline_color) };
                        p.p2 = oc;
                        p.p3 = [ow * m.scale_ratio_a * 0.5, m.outline_softness * m.scale_ratio_a, 0.0, 0.0];
                    }
                    prims.push(p);
                    prims.len() - 1
                }
            };
            let p = &mut prims[idx];
            let i0 = p.verts.len() as u32;
            let uvs = [Vec2::new(g.uv_min.x, g.uv_min.y), Vec2::new(g.uv_min.x, g.uv_max.y), Vec2::new(g.uv_max.x, g.uv_max.y), Vec2::new(g.uv_max.x, g.uv_min.y)];
            for k in 0..4 {
                let color = match &self.vertex_gradient { Some(vg) => g.color * vg[k], None => g.color };
                p.verts.push(UiVert { pos: g.quad[k].extend(0.0), uv: uvs[k].to_array(), color, extra: [g.sdf_scale, g.weight, 0.0] });
            }
            p.idx.extend_from_slice(&[i0, i0 + 1, i0 + 2, i0 + 2, i0 + 3, i0]);
        }
        out.extend(prims);
    }
}


/// Baseline offset of each line from line 0 (negative going down) and the total.
fn line_offsets(lines: &[LineAcc], t: &TmpText) -> (Vec<f32>, f32) {
    let mut offs = Vec::with_capacity(lines.len());
    let mut y = 0.0;
    for (i, l) in lines.iter().enumerate() {
        if i > 0 {
            let p = &lines[i - 1];
            let sp = t.line_spacing + if p.newline { t.paragraph_spacing } else { 0.0 };
            y -= -p.desc + l.asc + p.gap + sp * p.em;
        }
        offs.push(y);
    }
    (offs, y)
}

/// lineInfo.maxAdvance: pen after the last visible character, minus its trailing spacing.
fn line_width(placed: &[Placed], lines: &[LineAcc], li: usize, t: &TmpText) -> f32 {
    let first = lines[li].first;
    let end = if li + 1 < lines.len() { lines[li + 1].first } else { placed.len() };
    let mut w = 0.0f32;
    for p in &placed[first..end] {
        if let Some((gf, _)) = &p.font {
            if !is_space(p.rc.ch) && p.rc.ch != '\n' {
                let em = p.rc.st.size * 0.01 * if t.is_orthographic { 1.0 } else { 0.1 };
                let bold_sp = if p.rc.st.flags & style::BOLD != 0 { gf.bold_spacing } else { 0.0 };
                w = w.max(p.x + p.adv - (t.character_spacing + gf.normal_spacing_offset + bold_sp) * em - p.rc.st.cspace);
            }
        }
    }
    w
}

// ---------------------------------------------------------------- components

/// TMPro.TextMeshProUGUI.
#[derive(Clone)]
pub struct TextMeshProUgui {
    pub base: Base,
    pub g: GraphicBase,
    pub t: TmpText,
}

impl Default for TextMeshProUgui {
    fn default() -> Self { TextMeshProUgui { base: Base::default(), g: GraphicBase::default(), t: TmpText::default() } }
}

impl Component for TextMeshProUgui {
    crate::component_base!(TextMeshProUgui, 0);
    fn awake(self: Gc<Self>) { super::rect::make_rect(&self.base.game_object()); }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(TextMeshProUgui { base: fresh_base(&self.base), ..self.clone() })) }
}

impl TextMeshProUgui {
    pub fn new(text: &str, font: Option<Gc<FontAsset>>, size: f32, color: Vec4, alignment: TextAlignment) -> TextMeshProUgui {
        TextMeshProUgui { t: TmpText { text: text.into(), font, font_size: size, color, alignment, ..Default::default() }, ..Default::default() }
    }
    fn rect(&self) -> Rect { self.base.transform().rect() }
    /// TMP_Text.text / SetText.
    pub fn set_text(self: &Gc<Self>, s: &str) { let m = self.m(); if m.t.text != s { m.t.text = s.to_string(); } }
    pub fn text(&self) -> &str { &self.t.text }
    /// ForceMeshUpdate (layout now) and textInfo.
    pub fn force_mesh_update(self: &Gc<Self>) -> Rc<TextLayout> { let r = self.rect(); self.m().t.layout(r) }
    pub fn text_info(self: &Gc<Self>) -> Rc<TextLayout> { self.force_mesh_update() }
    pub fn bounds(self: &Gc<Self>) -> (Vec3, Vec3) { self.force_mesh_update().bounds() }
    pub fn text_bounds(self: &Gc<Self>) -> (Vec3, Vec3) { self.force_mesh_update().text_bounds() }
    pub fn rendered_width(self: &Gc<Self>) -> f32 { self.force_mesh_update().rendered_width() }
    pub fn rendered_height(self: &Gc<Self>) -> f32 { self.force_mesh_update().rendered_height() }
    pub fn is_text_overflowing(self: &Gc<Self>) -> bool { self.force_mesh_update().is_overflowing }
    pub fn preferred_width(&self) -> f32 { self.t.preferred_width() }
    pub fn preferred_height(&self) -> f32 { self.t.preferred_height_for(self.rect().width) }
    /// GetPreferredValues(width, height).
    pub fn get_preferred_values(&self, width: f32, _height: f32) -> Vec2 {
        let mut t = self.t.clone();
        t.word_wrapping = self.t.word_wrapping;
        Vec2::new(self.t.preferred_width().min(width.max(0.0)), t.preferred_height_for(width))
    }
    pub fn populate(self: &Gc<Self>, out: &mut Vec<UiPrim>) {
        let s = self.m();
        let r = s.rect();
        let lay = s.t.layout(r);
        s.t.emit(&lay, out);
    }
}

/// TMPro.TextMeshPro (3D text, drawn in the camera pass; is_orthographic = false so 0.1 scale).
#[derive(Clone)]
pub struct TextMeshPro {
    pub base: Base,
    pub t: TmpText,
}

impl Default for TextMeshPro {
    fn default() -> Self { TextMeshPro { base: Base::default(), t: TmpText { is_orthographic: false, ..Default::default() } } }
}

impl Component for TextMeshPro {
    crate::component_base!(TextMeshPro, 0);
    fn awake(self: Gc<Self>) {
        // TextMeshPro's default RectTransform is 20 x 5.
        let go = self.base.game_object();
        let mut t = go.transform.clone();
        if t.rect.is_none() {
            t.rect = Some(Box::new(super::RectData { size_delta: Vec2::new(20.0, 5.0), ..Default::default() }));
        }
    }
    fn clone_box(&self) -> Option<Box<dyn Component>> { Some(Box::new(TextMeshPro { base: fresh_base(&self.base), ..self.clone() })) }
}

impl TextMeshPro {
    fn rect(&self) -> Rect { self.base.transform().rect() }
    pub fn set_text(self: &Gc<Self>, s: &str) { let m = self.m(); if m.t.text != s { m.t.text = s.to_string(); } }
    pub fn force_mesh_update(self: &Gc<Self>) -> Rc<TextLayout> { let r = self.rect(); self.m().t.layout(r) }
    pub fn bounds(self: &Gc<Self>) -> (Vec3, Vec3) { self.force_mesh_update().bounds() }
    pub fn populate(self: &Gc<Self>, out: &mut Vec<UiPrim>) {
        let s = self.m();
        let r = s.rect();
        let lay = s.t.layout(r);
        s.t.emit(&lay, out);
    }
}

#[cfg(test)]
pub(crate) mod tests {
    use super::*;
    use crate::engine::ui::font::{FaceInfo, FontMaterial, Glyph};
    use std::collections::HashMap;

    /// A monospace test font: every glyph 10 wide (advance 12) at point size 10, ascent 8, descent -2.
    pub fn mono_font() -> Gc<FontAsset> {
        let mut chars = HashMap::new();
        for c in 32u32..127 {
            let w = if c == 32 { 0.0 } else { 10.0 };
            chars.insert(c, Glyph { width: w, height: 10.0, bearing_x: 1.0, bearing_y: 8.0, advance: 12.0, rx: 0.0, ry: 0.0, rw: w, rh: 10.0, scale: 1.0 });
        }
        Gc::new(FontAsset {
            name: "mono".into(),
            face: FaceInfo { point_size: 10.0, scale: 1.0, line_height: 12.0, ascent_line: 8.0, descent_line: -2.0, cap_line: 7.0, underline_offset: -1.0, underline_thickness: 1.0, tab_width: 12.0, ..Default::default() },
            normal_style: 0.0,
            normal_spacing_offset: 0.0,
            bold_style: 0.75,
            bold_spacing: 0.0,
            italic_style: 35.0,
            tab_size: 4.0,
            sdf: false,
            material: FontMaterial::default(),
            chars,
            kerning: HashMap::new(),
            atlas_w: 256,
            atlas_h: 256,
            atlas_padding: 0.0,
            texture: None,
            fallbacks: Vec::new(),
        })
    }

    fn txt(s: &str, size: f32, al: TextAlignment) -> TmpText {
        TmpText { text: s.into(), font: Some(mono_font()), font_size: size, alignment: al, ..Default::default() }
    }

    #[test]
    fn single_line_alignment() {
        let mut t = txt("abc", 10.0, TextAlignment::TOP_LEFT);
        let r = Rect::new(-50.0, -20.0, 100.0, 40.0);
        let l = t.layout(r);
        assert_eq!(l.lines.len(), 1);
        assert_eq!(l.characters.len(), 3);
        // Top-left: baseline = top - ascender.
        assert_eq!(l.lines[0].baseline, 20.0 - 8.0);
        assert_eq!(l.characters[0].origin, -50.0);
        assert_eq!(l.lines[0].width, 36.0);
        t.alignment = TextAlignment::CENTER;
        let l = t.layout(r);
        assert_eq!(l.characters[0].origin, -18.0);
        // Middle: ascender..descender centred: baseline = 0 - (8 + -2)/2.
        assert_eq!(l.lines[0].baseline, -3.0);
        t.alignment = TextAlignment::BOTTOM_RIGHT;
        let l = t.layout(r);
        assert_eq!(l.characters[2].x_advance, 50.0);
        assert_eq!(l.lines[0].baseline, -20.0 + 2.0);
    }

    #[test]
    fn wraps_at_spaces_then_characters() {
        let mut t = txt("aa bb cc", 10.0, TextAlignment::TOP_LEFT);
        // 5 glyphs fit in 60 (advance 12).
        let l = t.layout(Rect::new(0.0, 0.0, 60.0, 100.0));
        assert_eq!(l.lines.len(), 2);
        let line1: String = l.characters.iter().filter(|c| c.line_number == 1).map(|c| c.character).collect();
        assert_eq!(line1, "cc");
        assert_eq!(l.lines[1].baseline - l.lines[0].baseline, -12.0);
        let mut t = txt("abcdefghij", 10.0, TextAlignment::TOP_LEFT);
        let l = t.layout(Rect::new(0.0, 0.0, 40.0, 100.0));
        assert_eq!(l.lines.len(), 4);
        t.word_wrapping = false;
        let l = t.layout(Rect::new(0.0, 0.0, 40.0, 100.0));
        assert_eq!(l.lines.len(), 1);
        assert_eq!(t.preferred_width(), 120.0);
    }

    #[test]
    fn rich_text_tags() {
        let mut t = txt("a<color=#FF0000>b</color><b>c</b><size=20>d</size><foo>", 10.0, TextAlignment::TOP_LEFT);
        let l = t.layout(Rect::new(0.0, 0.0, 500.0, 100.0));
        let s: String = l.characters.iter().map(|c| c.character).collect();
        assert_eq!(s, "abcd<foo>");
        assert_eq!(l.characters[1].color, Vec4::new(1.0, 0.0, 0.0, 1.0));
        assert_eq!(l.characters[0].color, Vec4::ONE);
        assert_ne!(l.characters[2].style & style::BOLD, 0);
        assert_eq!(l.characters[3].point_size, 20.0);
        // The bigger glyph raises the line's ascender.
        assert_eq!(l.lines[0].ascender - l.lines[0].baseline, 16.0);
        let mut t = txt("x<br>y", 10.0, TextAlignment::TOP_LEFT);
        assert_eq!(t.layout(Rect::new(0.0, 0.0, 500.0, 100.0)).lines.len(), 2);
    }

    #[test]
    fn auto_size_fits() {
        let mut t = txt("abcdefghij", 10.0, TextAlignment::TOP_LEFT);
        t.auto_size = true;
        t.font_size_min = 1.0;
        t.font_size_max = 50.0;
        t.word_wrapping = false;
        let l = t.layout(Rect::new(0.0, 0.0, 60.0, 100.0));
        // 10 glyphs at 1.2 per point -> 5 points fit 60 wide.
        assert!((l.font_size - 5.0).abs() < 0.05, "{}", l.font_size);
    }

    #[test]
    fn max_visible_characters_and_bounds() {
        let mut t = txt("abcd", 10.0, TextAlignment::TOP_LEFT);
        t.max_visible_characters = 2;
        let l = t.layout(Rect::new(0.0, 0.0, 500.0, 100.0));
        assert_eq!(l.glyphs.len(), 2);
        assert_eq!(l.characters.len(), 4);
        // Bounds cover every character even when only some are shown (TMP: the mesh is sized once).
        let (_, e) = l.text_bounds();
        assert_eq!(e.x, (12.0 * 3.0 + 10.0) * 0.5);
        assert_eq!(e.y, 5.0);
    }

    #[test]
    fn ellipsis_and_truncate_without_wrapping() {
        let mut t = txt("abcdefghij", 10.0, TextAlignment::TOP_LEFT);
        t.word_wrapping = false;
        t.overflow = Overflow::Ellipsis;
        let l = t.layout(Rect::new(0.0, 0.0, 60.0, 100.0));
        // a..d (x_advance 48) + the ellipsis ('.' here) fit in 60.
        assert_eq!(l.glyphs.len(), 5);
        t.overflow = Overflow::Truncate;
        let l = t.layout(Rect::new(0.0, 0.0, 60.0, 100.0));
        assert_eq!(l.glyphs.len(), 5);
    }

    #[test]
    fn underline_adds_a_quad() {
        let mut t = txt("<u>ab</u>", 10.0, TextAlignment::TOP_LEFT);
        let l = t.layout(Rect::new(0.0, 0.0, 500.0, 100.0));
        assert_eq!(l.glyphs.len(), 3);
    }
}

#[cfg(test)]
mod tests_3d {
    use super::tests::mono_font;
    use super::*;
    use crate::engine::{add_component, GameObject};

    #[test]
    fn text_mesh_pro_3d_uses_tenth_scale() {
        let go = GameObject::new("3d text");
        let t = add_component(&go, TextMeshPro::default());
        {
            let m = t.m();
            m.t.font = Some(mono_font());
            m.t.font_size = 10.0;
            m.t.text = "ab".into();
            m.t.alignment = TextAlignment::CENTER;
        }
        // Default 3D rect 20 x 5; glyph advance 12 at point size 10 -> 1.2 world units at 0.1 scale.
        assert_eq!(go.transform.rect().size(), Vec2::new(20.0, 5.0));
        let l = t.force_mesh_update();
        assert_eq!(l.lines[0].width, 2.4);
        let mut prims = Vec::new();
        t.populate(&mut prims);
        assert_eq!(prims.len(), 1);
        assert_eq!(prims[0].verts.len(), 8);
    }
}
