//! PNG -> RGBA8 texture blob, halved (box filter) until no side exceeds the size cap. Rows are stored
//! bottom row first (Unity/GL: v = 0 is the first row uploaded).

use crate::pack::W;
use crate::yaml::Y;

pub const F_MIPS: u32 = 1;
pub const F_CLAMP_U: u32 = 2;
pub const F_CLAMP_V: u32 = 4;
pub const F_SRGB: u32 = 8;
pub const F_NORMALMAP: u32 = 16;
pub const F_POINT: u32 = 32;
pub const F_CUBE: u32 = 64;
pub const F_ALPHA_TRANSPARENCY: u32 = 128;

pub struct TexInfo {
    pub w: u32,
    pub h: u32,
    pub ow: u32,
    pub oh: u32,
}

pub fn decode_png(bytes: &[u8]) -> Result<(u32, u32, Vec<u8>), String> {
    let mut dec = png::Decoder::new(std::io::Cursor::new(bytes));
    dec.set_transformations(png::Transformations::normalize_to_color8());
    let mut r = dec.read_info().map_err(|e| e.to_string())?;
    let mut buf = vec![0u8; r.output_buffer_size()];
    let info = r.next_frame(&mut buf).map_err(|e| e.to_string())?;
    let (w, h) = (info.width, info.height);
    let n = (w * h) as usize;
    let src = &buf[..info.buffer_size()];
    let mut out = vec![0u8; n * 4];
    use png::ColorType::*;
    match info.color_type {
        Rgba => out.copy_from_slice(&src[..n * 4]),
        Rgb => {
            for i in 0..n {
                out[i * 4..i * 4 + 3].copy_from_slice(&src[i * 3..i * 3 + 3]);
                out[i * 4 + 3] = 255;
            }
        }
        Grayscale => {
            for i in 0..n {
                let g = src[i];
                out[i * 4..i * 4 + 4].copy_from_slice(&[g, g, g, 255]);
            }
        }
        GrayscaleAlpha => {
            for i in 0..n {
                let g = src[i * 2];
                out[i * 4..i * 4 + 4].copy_from_slice(&[g, g, g, src[i * 2 + 1]]);
            }
        }
        Indexed => return Err("indexed png after expand".into()),
    }
    Ok((w, h, out))
}

fn halve(w: u32, h: u32, src: &[u8]) -> (u32, u32, Vec<u8>) {
    let (nw, nh) = ((w / 2).max(1), (h / 2).max(1));
    let mut out = vec![0u8; (nw * nh * 4) as usize];
    for y in 0..nh {
        for x in 0..nw {
            for c in 0..4 {
                let mut s = 0u32;
                let mut k = 0u32;
                for (dx, dy) in [(0, 0), (1, 0), (0, 1), (1, 1)] {
                    let sx = (x * 2 + dx).min(w - 1);
                    let sy = (y * 2 + dy).min(h - 1);
                    s += src[((sy * w + sx) * 4 + c) as usize] as u32;
                    k += 1;
                }
                out[((y * nw + x) * 4 + c) as usize] = ((s + k / 2) / k) as u8;
            }
        }
    }
    (nw, nh, out)
}

/// Flags from the .png.meta TextureImporter.
pub fn meta_flags(meta: Option<&Y>) -> (u32, u32) {
    let Some(ti) = meta.and_then(|m| m.get("TextureImporter")) else { return (F_MIPS | F_SRGB, 1) };
    let mut f = 0;
    if ti.get("mipmaps").map(|m| m.i("enableMipMap") != 0).unwrap_or(true) { f |= F_MIPS; }
    if ti.get("mipmaps").map(|m| m.i("sRGBTexture") != 0).unwrap_or(true) { f |= F_SRGB; }
    let ts = ti.get("textureSettings");
    if ts.map(|t| t.i("wrapU") == 1).unwrap_or(false) { f |= F_CLAMP_U; }
    if ts.map(|t| t.i("wrapV") == 1).unwrap_or(false) { f |= F_CLAMP_V; }
    if ts.map(|t| t.i("filterMode") == 0).unwrap_or(false) { f |= F_POINT; }
    if ti.i("textureType") == 1 { f |= F_NORMALMAP; }
    if ti.i("textureShape") == 2 { f |= F_CUBE; }
    if ti.i("alphaIsTransparency") != 0 { f |= F_ALPHA_TRANSPARENCY; }
    let aniso = ts.map(|t| t.i("aniso")).unwrap_or(1).max(0) as u32;
    (f, aniso)
}

pub fn convert(bytes: &[u8], flags: u32, aniso: u32, max: u32) -> Result<(Vec<u8>, TexInfo), String> {
    let (ow, oh, mut px) = decode_png(bytes)?;
    let (mut w, mut h) = (ow, oh);
    // Cubemaps are exported as a strip of 6 faces: cap the face (short side), at 256 to save memory.
    let cube = flags & F_CUBE != 0;
    let side = |w: u32, h: u32| if cube { w.min(h) } else { w.max(h) };
    let cap = if cube { max.min(256) } else { max };
    while side(w, h) > cap {
        let r = halve(w, h, &px);
        w = r.0;
        h = r.1;
        px = r.2;
    }
    let mut b = W::default();
    b.u32(w);
    b.u32(h);
    b.u32(ow);
    b.u32(oh);
    b.u32(flags);
    b.u32(aniso);
    b.u32(0);
    b.b.reserve(px.len());
    let row = (w * 4) as usize;
    for y in (0..h as usize).rev() { b.b.extend_from_slice(&px[y * row..y * row + row]); }
    Ok((b.b, TexInfo { w, h, ow, oh }))
}

/// A Texture2D read out of Unity's "unity default resources" file (the game's own copy, assets/bin/Data), by
/// name: Unity 4 layout m_Name, m_Width, m_Height, m_CompleteImageSize, m_TextureFormat, ... image data. Top mip
/// only. Formats: 1 Alpha8, 4 RGBA32, 5 ARGB32. Unity stores rows bottom-up, the pak layout too.
pub fn from_unity_defaults(file: &[u8], name: &str, flags: u32) -> Option<Vec<u8>> {
    let rd = |o: usize| file.get(o..o + 4).map(|s| i32::from_le_bytes([s[0], s[1], s[2], s[3]]));
    let pat = name.as_bytes();
    let mut i = 4;
    while i + pat.len() <= file.len() {
        if &file[i..i + pat.len()] == pat && rd(i - 4) == Some(pat.len() as i32) {
            let mut o = i + pat.len();
            while o % 4 != 0 { o += 1; }
            let (w, h, size, fmt) = (rd(o)?, rd(o + 4)?, rd(o + 8)?, rd(o + 12)?);
            let bpp = match fmt { 1 => 1, 4 | 5 => 4, _ => 0 };
            if w > 0 && h > 0 && w <= 4096 && h <= 4096 && bpp > 0 && size >= w * h * bpp {
                // The image data follows the settings: its byte count equals m_CompleteImageSize.
                let d = (o + 16..o + 128).step_by(4).find(|&k| rd(k) == Some(size))? + 4;
                let n = (w * h) as usize;
                let src = file.get(d..d + n * bpp as usize)?;
                let mut b = W::default();
                for v in [w as u32, h as u32, w as u32, h as u32, flags, 1, 0] { b.u32(v) }
                for p in 0..n {
                    let px = match fmt {
                        1 => [255, 255, 255, src[p]],
                        4 => [src[p * 4], src[p * 4 + 1], src[p * 4 + 2], src[p * 4 + 3]],
                        _ => [src[p * 4 + 1], src[p * 4 + 2], src[p * 4 + 3], src[p * 4]],
                    };
                    b.b.extend_from_slice(&px);
                }
                return Some(b.b);
            }
        }
        i += 1;
    }
    None
}

/// A 4x4 white texture (built-in sprites / cookies stand-in).
pub fn white(name_flags: u32) -> Vec<u8> {
    let mut b = W::default();
    for v in [4u32, 4, 4, 4, name_flags, 1, 0] { b.u32(v) }
    b.b.extend(std::iter::repeat(255u8).take(64));
    b.b
}
