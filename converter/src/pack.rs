//! Pack writer and the generic value encoding. Format: see juice/wip/assets/PIECE.md ("Pack format").
//! Every number is written little-endian byte by byte (the core reads with from_le_bytes), so nothing
//! depends on the host's byte order.

use crate::yaml::Y;
use std::collections::HashMap;

pub const MAGIC: &[u8; 4] = b"JGPK";
pub const VERSION: u32 = 1;

pub const KIND_OBJECTS: u8 = 1;
pub const KIND_MESH: u8 = 2;
pub const KIND_TEXTURE: u8 = 3;
pub const KIND_AUDIO: u8 = 4;
pub const KIND_RAW: u8 = 5;
pub const KIND_SHADER: u8 = 6;

// Value tags
pub const T_NULL: u8 = 0;
pub const T_INT: u8 = 1;
pub const T_F32: u8 = 2;
pub const T_NUMTEXT: u8 = 3;
pub const T_STR: u8 = 4;
pub const T_MAP: u8 = 5;
pub const T_SEQ: u8 = 6;
pub const T_VEC2: u8 = 7;
pub const T_VEC3: u8 = 8;
pub const T_VEC4: u8 = 9;
pub const T_COLOR: u8 = 10;
pub const T_REF: u8 = 11;
pub const T_BADREF: u8 = 12;

#[derive(Default)]
pub struct W {
    pub b: Vec<u8>,
}

impl W {
    pub fn u8(&mut self, v: u8) { self.b.push(v) }
    pub fn u16(&mut self, v: u16) { self.b.extend_from_slice(&v.to_le_bytes()) }
    pub fn u32(&mut self, v: u32) { self.b.extend_from_slice(&v.to_le_bytes()) }
    pub fn u64(&mut self, v: u64) { self.b.extend_from_slice(&v.to_le_bytes()) }
    pub fn i64(&mut self, v: i64) { self.b.extend_from_slice(&v.to_le_bytes()) }
    pub fn f32(&mut self, v: f32) { self.b.extend_from_slice(&v.to_le_bytes()) }
    pub fn f64(&mut self, v: f64) { self.b.extend_from_slice(&v.to_le_bytes()) }
    pub fn var(&mut self, mut v: u64) {
        loop {
            let byte = (v & 0x7f) as u8;
            v >>= 7;
            if v == 0 {
                self.b.push(byte);
                break;
            }
            self.b.push(byte | 0x80);
        }
    }
    pub fn svar(&mut self, v: i64) { self.var(((v << 1) ^ (v >> 63)) as u64) }
    pub fn str(&mut self, s: &str) {
        self.u32(s.len() as u32);
        self.b.extend_from_slice(s.as_bytes());
    }
}

#[derive(Default)]
pub struct StrTab {
    map: HashMap<String, u32>,
    pub list: Vec<String>,
}

impl StrTab {
    pub fn id(&mut self, s: &str) -> u32 {
        if let Some(&i) = self.map.get(s) { return i; }
        let i = self.list.len() as u32;
        self.list.push(s.to_string());
        self.map.insert(s.to_string(), i);
        i
    }
}

/// Where a {fileID, guid} points.
pub enum Target {
    Null,
    Ref(u32, u32),
    Missing,
}

pub trait Resolver {
    /// guid None = same file.
    fn resolve(&self, guid: Option<&str>, file_id: i64) -> Target;
    fn script_name(&self, guid: &str, file_id: i64) -> Option<String>;
}

#[derive(Default)]
pub struct EncStats {
    pub refs: u64,
    pub missing: u64,
    pub missing_list: Vec<String>,
}

fn is_num(y: &Y) -> Option<f32> {
    match y {
        Y::S(s, true) => {
            let t = s.as_str();
            match t {
                "Infinity" => Some(f32::INFINITY),
                "-Infinity" => Some(f32::NEG_INFINITY),
                "NaN" => Some(f32::NAN),
                _ => t.parse::<f32>().ok(),
            }
        }
        _ => None,
    }
}

fn keys_are(m: &[(String, Y)], ks: &[&str]) -> bool { m.len() == ks.len() && m.iter().zip(ks).all(|((a, _), b)| a == b) }

pub fn encode_scalar(w: &mut W, st: &mut StrTab, s: &str, plain: bool) {
    if plain && !s.is_empty() {
        let first = s.as_bytes()[0];
        if first == b'-' || first.is_ascii_digit() || s == "Infinity" || s == "NaN" {
            if let Ok(i) = s.parse::<i64>() {
                if i.to_string() == s {
                    w.u8(T_INT);
                    w.svar(i);
                    return;
                }
            }
            let fv = match s {
                "Infinity" => Some(f64::INFINITY),
                "-Infinity" => Some(f64::NEG_INFINITY),
                "NaN" => Some(f64::NAN),
                _ => s.parse::<f64>().ok(),
            };
            if let Some(d) = fv {
                let f = d as f32;
                let f2 = s.parse::<f32>().unwrap_or(f);
                // Unity floats are f32: if the text is exactly how that f32 prints, keep just the f32.
                // Anything else (a double field, "1e-05" style text) keeps its text too.
                if format!("{}", f2) == s {
                    w.u8(T_F32);
                    w.f32(f2);
                } else {
                    w.u8(T_NUMTEXT);
                    w.f64(d);
                    w.var(st.id(s) as u64);
                }
                return;
            }
        }
    }
    w.u8(T_STR);
    w.var(st.id(s) as u64);
}

pub fn encode_ref(w: &mut W, st: &mut StrTab, m: &[(String, Y)], r: &dyn Resolver, stats: &mut EncStats) {
    let fid = m.iter().find(|(k, _)| k == "fileID").map(|(_, v)| v.text().parse::<i64>().unwrap_or(0)).unwrap_or(0);
    let guid = m.iter().find(|(k, _)| k == "guid").map(|(_, v)| v.text());
    if fid == 0 {
        w.u8(T_NULL);
        return;
    }
    stats.refs += 1;
    match r.resolve(guid, fid) {
        Target::Null => w.u8(T_NULL),
        Target::Ref(e, o) => {
            w.u8(T_REF);
            w.var(e as u64);
            w.var(o as u64);
        }
        Target::Missing => {
            stats.missing += 1;
            if stats.missing_list.len() < 2000 { stats.missing_list.push(format!("{} {}", guid.unwrap_or("(local)"), fid)); }
            w.u8(T_BADREF);
            w.svar(fid);
            w.var(st.id(guid.unwrap_or("")) as u64);
        }
    }
}

pub fn encode_value(w: &mut W, st: &mut StrTab, y: &Y, r: &dyn Resolver, stats: &mut EncStats) {
    match y {
        Y::S(s, plain) => encode_scalar(w, st, s, *plain),
        Y::L(l) => {
            w.u8(T_SEQ);
            w.var(l.len() as u64);
            for v in l { encode_value(w, st, v, r, stats); }
        }
        Y::M(m) => {
            if !m.is_empty() && m[0].0 == "fileID" && m.len() <= 3 && m.iter().all(|(k, _)| k == "fileID" || k == "guid" || k == "type") {
                encode_ref(w, st, m, r, stats);
                return;
            }
            let vec_kind = if keys_are(m, &["x", "y"]) {
                Some((T_VEC2, 2))
            } else if keys_are(m, &["x", "y", "z"]) {
                Some((T_VEC3, 3))
            } else if keys_are(m, &["x", "y", "z", "w"]) {
                Some((T_VEC4, 4))
            } else if keys_are(m, &["r", "g", "b", "a"]) {
                Some((T_COLOR, 4))
            } else {
                None
            };
            if let Some((tag, n)) = vec_kind {
                let nums: Vec<Option<f32>> = m.iter().map(|(_, v)| is_num(v)).collect();
                if nums.iter().all(|x| x.is_some()) {
                    w.u8(tag);
                    for x in nums.iter().take(n) { w.f32(x.unwrap()); }
                    return;
                }
            }
            w.u8(T_MAP);
            w.var(m.len() as u64);
            for (k, v) in m {
                w.var(st.id(k) as u64);
                encode_value(w, st, v, r, stats);
            }
        }
    }
}

pub struct Entry {
    pub kind: u8,
    pub class_id: u16,
    pub path: String,
    pub name: String,
    pub guid: String,
    pub data: Vec<u8>,
    pub deflate: bool,
}

pub fn write_pack(path: &std::path::Path, entries: &[Entry], scenes: &[u32]) -> std::io::Result<(u64, u64)> {
    use std::io::Write;
    let mut f = std::io::BufWriter::new(std::fs::File::create(path)?);
    let mut head = W::default();
    head.b.extend_from_slice(MAGIC);
    head.u32(VERSION);
    head.u32(entries.len() as u32);
    head.u32(0);
    head.u64(0); // index offset (patched)
    head.u32(0); // index stored size
    head.u32(0); // index raw size
    f.write_all(&head.b)?;
    let mut off = head.b.len() as u64;
    let mut idx = W::default();
    let mut raw_total = 0u64;
    for e in entries {
        let stored: Vec<u8> = if e.deflate { miniz_oxide::deflate::compress_to_vec(&e.data, 6) } else { e.data.clone() };
        let use_deflate = e.deflate && stored.len() < e.data.len();
        let bytes: &[u8] = if use_deflate { &stored } else { &e.data };
        // 4-byte align each blob.
        while off % 4 != 0 {
            f.write_all(&[0])?;
            off += 1;
        }
        idx.u8(e.kind);
        idx.u8(use_deflate as u8);
        idx.u16(e.class_id);
        idx.str(&e.path);
        idx.str(&e.name);
        idx.str(&e.guid);
        idx.u64(off);
        idx.u32(bytes.len() as u32);
        idx.u32(e.data.len() as u32);
        f.write_all(bytes)?;
        off += bytes.len() as u64;
        raw_total += e.data.len() as u64;
    }
    idx.u32(scenes.len() as u32);
    for s in scenes { idx.u32(*s); }
    let ci = miniz_oxide::deflate::compress_to_vec(&idx.b, 6);
    while off % 4 != 0 {
        f.write_all(&[0])?;
        off += 1;
    }
    let index_off = off;
    f.write_all(&ci)?;
    off += ci.len() as u64;
    f.flush()?;
    drop(f);
    // Patch header.
    use std::io::{Seek, SeekFrom};
    let mut f = std::fs::OpenOptions::new().write(true).open(path)?;
    f.seek(SeekFrom::Start(16))?;
    let mut p = W::default();
    p.u64(index_off);
    p.u32(ci.len() as u32);
    p.u32(idx.b.len() as u32);
    f.write_all(&p.b)?;
    Ok((off, raw_total))
}
