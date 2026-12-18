//! Reads TMP font assets (TMP_FontAsset MonoBehaviour YAML, AssetRipper export) and their materials into
//! a FontAsset. Used by the converter (examples/fontconv.rs, which also reads the atlas PNG) and by the
//! tests; the game itself loads the converted .jgf files (font.rs).

use super::font::{FaceInfo, FontAsset, FontMaterial, Glyph, KernPair};
use std::collections::HashMap;

/// What the converter needs besides the FontAsset: the atlas texture and material GUIDs.
pub struct Imported {
    pub font: FontAsset,
    pub atlas_guid: String,
    pub material_guid: String,
}

fn val<'a>(line: &'a str, key: &str) -> Option<&'a str> {
    let t = line.trim_start().trim_start_matches("- ");
    let rest = t.strip_prefix(key)?;
    rest.strip_prefix(": ").or_else(|| if rest == ":" { Some("") } else { None })
}

fn num(s: &str) -> f32 { s.trim().parse().unwrap_or(0.0) }

fn guid_of(s: &str) -> String {
    s.split("guid: ").nth(1).map(|g| g.split(|c: char| c == ',' || c == '}').next().unwrap_or("").trim().to_string()).unwrap_or_default()
}

fn indent(l: &str) -> usize { l.len() - l.trim_start().len() }

/// Parses a TMP_FontAsset .asset (YAML). None if it is not a font asset.
pub fn parse_font_asset(yaml: &str) -> Option<Imported> {
    if !yaml.contains("m_GlyphTable:") { return None; }
    let lines: Vec<&str> = yaml.lines().collect();
    let mut face = FaceInfo::default();
    let mut name = String::new();
    let mut glyphs: HashMap<u32, Glyph> = HashMap::new();
    let mut chars: Vec<(u32, u32, f32)> = Vec::new();
    let mut pairs: Vec<(u32, u32, KernPair)> = Vec::new();
    let (mut aw, mut ah, mut pad, mut mode) = (512u32, 512u32, 5.0f32, 0u32);
    let (mut normal_style, mut normal_spacing, mut bold_style, mut bold_spacing, mut italic_style, mut tab_size) = (0.0, 0.0, 0.75, 7.0, 35.0, 10.0);
    let mut atlas_guid = String::new();
    let mut material_guid = String::new();
    let mut section = "";
    let mut i = 0;
    while i < lines.len() {
        let l = lines[i];
        let ind = indent(l);
        if ind == 2 && !l.trim_start().starts_with('-') {
            let key = l.trim().split(':').next().unwrap_or("");
            section = match key {
                "m_FaceInfo" => "face",
                "m_GlyphTable" => "glyphs",
                "m_CharacterTable" => "chars",
                "m_AtlasTextures" => "atlas",
                "m_FontFeatureTable" => "features",
                _ => "",
            };
            if let Some(v) = val(l, "m_Name") { name = v.trim().to_string(); }
            if let Some(v) = val(l, "material") { material_guid = guid_of(v); }
            if let Some(v) = val(l, "m_AtlasWidth") { aw = num(v) as u32; }
            if let Some(v) = val(l, "m_AtlasHeight") { ah = num(v) as u32; }
            if let Some(v) = val(l, "m_AtlasPadding") { pad = num(v); }
            if let Some(v) = val(l, "m_AtlasRenderMode") { mode = num(v) as u32; }
            if let Some(v) = val(l, "normalStyle") { normal_style = num(v); }
            if let Some(v) = val(l, "normalSpacingOffset") { normal_spacing = num(v); }
            if let Some(v) = val(l, "boldStyle") { bold_style = num(v); }
            if let Some(v) = val(l, "boldSpacing") { bold_spacing = num(v); }
            if let Some(v) = val(l, "italicStyle") { italic_style = num(v); }
            if let Some(v) = val(l, "tabSize") { tab_size = num(v); }
            i += 1;
            continue;
        }
        match section {
            "face" => {
                let t = l.trim();
                if let Some((k, v)) = t.split_once(": ") {
                    let f = num(v);
                    match k {
                        "m_PointSize" => face.point_size = f,
                        "m_Scale" => face.scale = f,
                        "m_LineHeight" => face.line_height = f,
                        "m_AscentLine" => face.ascent_line = f,
                        "m_CapLine" => face.cap_line = f,
                        "m_MeanLine" => face.mean_line = f,
                        "m_Baseline" => face.baseline = f,
                        "m_DescentLine" => face.descent_line = f,
                        "m_SuperscriptOffset" => face.superscript_offset = f,
                        "m_SuperscriptSize" => face.superscript_size = f,
                        "m_SubscriptOffset" => face.subscript_offset = f,
                        "m_SubscriptSize" => face.subscript_size = f,
                        "m_UnderlineOffset" => face.underline_offset = f,
                        "m_UnderlineThickness" => face.underline_thickness = f,
                        "m_StrikethroughOffset" => face.strikethrough_offset = f,
                        "m_StrikethroughThickness" => face.strikethrough_thickness = f,
                        "m_TabWidth" => face.tab_width = f,
                        _ => {}
                    }
                }
            }
            "glyphs" => {
                if let Some(v) = val(l, "m_Index").filter(|_| l.trim_start().starts_with('-')) {
                    let idx = num(v) as u32;
                    let mut g = Glyph { scale: 1.0, ..Default::default() };
                    let mut sub = "";
                    let mut j = i + 1;
                    while j < lines.len() && indent(lines[j]) > ind && !lines[j].trim_start().starts_with('-') {
                        let t = lines[j].trim();
                        if t == "m_Metrics:" { sub = "m"; } else if t == "m_GlyphRect:" { sub = "r"; }
                        if let Some((k, v)) = t.split_once(": ") {
                            let f = num(v);
                            match (sub, k) {
                                ("m", "m_Width") => g.width = f,
                                ("m", "m_Height") => g.height = f,
                                ("m", "m_HorizontalBearingX") => g.bearing_x = f,
                                ("m", "m_HorizontalBearingY") => g.bearing_y = f,
                                ("m", "m_HorizontalAdvance") => g.advance = f,
                                ("r", "m_X") => g.rx = f,
                                ("r", "m_Y") => g.ry = f,
                                ("r", "m_Width") => g.rw = f,
                                ("r", "m_Height") => g.rh = f,
                                (_, "m_Scale") => g.scale = f,
                                _ => {}
                            }
                        }
                        j += 1;
                    }
                    glyphs.insert(idx, g);
                    i = j;
                    continue;
                }
            }
            "chars" => {
                if l.trim_start().starts_with("- m_ElementType") {
                    let (mut u, mut gi, mut sc) = (0u32, 0u32, 1.0f32);
                    let mut j = i + 1;
                    while j < lines.len() && indent(lines[j]) > ind && !lines[j].trim_start().starts_with('-') {
                        if let Some(v) = val(lines[j], "m_Unicode") { u = num(v) as u32; }
                        if let Some(v) = val(lines[j], "m_GlyphIndex") { gi = num(v) as u32; }
                        if let Some(v) = val(lines[j], "m_Scale") { sc = num(v); }
                        j += 1;
                    }
                    chars.push((u, gi, sc));
                    i = j;
                    continue;
                }
            }
            "atlas" => {
                if atlas_guid.is_empty() && l.contains("guid:") { atlas_guid = guid_of(l); }
            }
            "features" => {
                if l.trim_start().starts_with("- m_FirstAdjustmentRecord") {
                    let mut vals: Vec<(String, f32)> = Vec::new();
                    let mut which = 0;
                    let mut j = i + 1;
                    while j < lines.len() && indent(lines[j]) > ind {
                        let t = lines[j].trim();
                        if t.starts_with("m_SecondAdjustmentRecord") { which = 1; }
                        if let Some((k, v)) = t.split_once(": ") { vals.push((format!("{which}{k}"), num(v))); }
                        j += 1;
                    }
                    let get = |k: &str| vals.iter().find(|(a, _)| a == k).map(|x| x.1).unwrap_or(0.0);
                    pairs.push((get("0m_GlyphIndex") as u32, get("1m_GlyphIndex") as u32, KernPair {
                        first_x_placement: get("0m_XPlacement"),
                        first_y_placement: get("0m_YPlacement"),
                        first_x_advance: get("0m_XAdvance"),
                        second_x_placement: get("1m_XPlacement"),
                        second_y_placement: get("1m_YPlacement"),
                    }));
                    i = j;
                    continue;
                }
            }
            _ => {}
        }
        i += 1;
    }
    let mut map = HashMap::new();
    let mut glyph_to_char: HashMap<u32, Vec<u32>> = HashMap::new();
    for (u, gi, sc) in &chars {
        if let Some(g) = glyphs.get(gi) {
            let mut g = *g;
            g.scale *= sc;
            map.insert(*u, g);
            glyph_to_char.entry(*gi).or_default().push(*u);
        }
    }
    let mut kerning = HashMap::new();
    for (a, b, p) in pairs {
        for ca in glyph_to_char.get(&a).cloned().unwrap_or_default() {
            for cb in glyph_to_char.get(&b).cloned().unwrap_or_default() { kerning.insert((ca, cb), p); }
        }
    }
    // GlyphRenderMode = GlyphRasterModes flags: 0x10 bitmap, 0x20 SDF, 0x40 SDFAA, 0x100/0x200 MSDF(A)
    // (the game: 4118 raster for Charybdis/5tall, 4138/4165 for the SDF fonts).
    let sdf = mode & (0x20 | 0x40 | 0x100 | 0x200) != 0;
    let font = FontAsset {
        name,
        face,
        normal_style,
        normal_spacing_offset: normal_spacing,
        bold_style,
        bold_spacing,
        italic_style,
        tab_size,
        sdf,
        material: FontMaterial { gradient_scale: pad + 1.0, ..Default::default() },
        chars: map,
        kerning,
        atlas_w: aw,
        atlas_h: ah,
        atlas_padding: pad,
        texture: None,
        fallbacks: Vec::new(),
    };
    Some(Imported { font, atlas_guid, material_guid })
}

/// Applies a TMP material (.mat YAML): _GradientScale, weights, scale ratio, outline...
pub fn apply_material(font: &mut FontAsset, mat_yaml: &str) {
    let m = &mut font.material;
    for l in mat_yaml.lines() {
        let t = l.trim();
        let Some((k, v)) = t.split_once(": ") else { continue };
        let f = num(v);
        match k {
            "_GradientScale" => m.gradient_scale = f,
            "_WeightNormal" => m.weight_normal = f,
            "_WeightBold" => m.weight_bold = f,
            "_ScaleRatioA" => m.scale_ratio_a = f,
            "_Sharpness" => m.sharpness = f,
            "_FaceDilate" => m.face_dilate = f,
            "_OutlineWidth" => m.outline_width = f,
            "_OutlineSoftness" => m.outline_softness = f,
            "_Padding" => m.padding = f,
            "_OutlineColor" => {
                let c = |n: &str| v.split(&format!("{n}: ")).nth(1).map(|x| num(x.split([',', '}']).next().unwrap_or("0"))).unwrap_or(0.0);
                m.outline_color = [c("r"), c("g"), c("b"), c("a")];
            }
            _ => {}
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    fn read(name: &str) -> Option<String> {
        let dir = export_assets()?.join("Resources/fonts");
        std::fs::read_to_string(dir.join(name)).ok()
    }

    /// juice/work/export/ExportedProject/Assets, found by walking up from the crate (juice/core or a
    /// work copy juice/wip/<piece>/core).
    pub fn export_assets() -> Option<std::path::PathBuf> {
        let mut d = std::path::PathBuf::from(env!("CARGO_MANIFEST_DIR"));
        loop {
            let c = d.join("work/export/ExportedProject/Assets");
            if c.is_dir() { return Some(c); }
            if !d.pop() { return None; }
        }
    }

    #[test]
    fn imports_game_fonts() {
        let Some(y) = read("Avdira_hint SDF.asset") else { eprintln!("export not found, skipped"); return };
        let mut im = parse_font_asset(&y).unwrap();
        assert_eq!(im.font.name, "Avdira_hint SDF");
        assert!(im.font.sdf);
        assert_eq!(im.font.face.point_size, 72.0);
        assert_eq!(im.font.atlas_padding, 5.0);
        assert_eq!(im.atlas_guid, "01460d81bae78ba409e9866eb0c8b7a8");
        assert!(im.font.chars.len() >= 95, "{}", im.font.chars.len());
        assert!(im.font.glyph('A' as u32).unwrap().advance > 0.0);
        assert_eq!(im.font.bold_style, 1.75);
        if let Some(m) = read("Avdira_hint SDF Material.mat") {
            apply_material(&mut im.font, &m);
            assert_eq!(im.font.material.gradient_scale, 6.0);
            assert_eq!(im.font.material.weight_bold, 1.75);
        }
        let y = read("5tall.asset").unwrap();
        let im = parse_font_asset(&y).unwrap();
        assert!(!im.font.sdf);
        let g = im.font.glyph('!' as u32).unwrap();
        assert_eq!((g.width, g.height, g.advance, g.rx, g.ry), (12.0, 60.0, 24.0, 397.0, 215.0));
        let c = parse_font_asset(&read("Charybdis.asset").unwrap()).unwrap();
        assert!(!c.font.sdf);
        assert_eq!(c.font.face.point_size, 101.0);
    }

    #[test]
    fn jgf_roundtrip() {
        let Some(y) = read("5tall.asset") else { return };
        let im = parse_font_asset(&y).unwrap();
        let alpha = vec![7u8; (im.font.atlas_w * im.font.atlas_h) as usize];
        let b = im.font.write_jgf(&alpha);
        let f = FontAsset::read_jgf(&b, false).unwrap();
        assert_eq!(f.name, im.font.name);
        assert_eq!(f.face, im.font.face);
        assert_eq!(f.chars, im.font.chars);
        assert_eq!(f.atlas_padding, im.font.atlas_padding);
    }
}
