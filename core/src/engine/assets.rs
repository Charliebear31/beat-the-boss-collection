//! Converted game data (data/juice.pak, made by juice/wip/assets/converter) and the Unity loading API on top:
//! `load_scene` (SceneManager.LoadScene), `instantiate` (Object.Instantiate of a prefab), asset lookups
//! (meshes, materials, textures, audio clips, raw text), and the script registry that turns a serialized
//! MonoBehaviour into a ported Rust component.
//!
//! Pack format: juice/wip/assets/PIECE.md. All numbers little-endian, read byte by byte.
//!
//! Loading a scene/prefab file: (1) one GameObject per GameObject doc, Transform/RectTransform values and the
//! parent/children lists (m_Children order); (2) every component is created empty through its factory (script
//! registry by class name, built-in table by class id) and attached; (3) each factory's `load` reads its
//! serialized fields (all objects of the file exist now, so references resolve); (4) Awake/OnEnable run per
//! component like Unity (inactive objects wait for SetActive).

use super::builtin;
use super::gc::Gc;
use super::render::{self, shader, Blend, Material, Mesh, Texture};
use super::scene::{self, Base, CompSlot, Component, GameObject, Transform};
use glam::{Mat4, Quat, Vec2, Vec3, Vec4};
use std::any::Any;
use std::cell::RefCell;
use std::collections::HashMap;
use std::io::{Read, Seek, SeekFrom};
use std::rc::{Rc, Weak};

pub const KIND_OBJECTS: u8 = 1;
pub const KIND_MESH: u8 = 2;
pub const KIND_TEXTURE: u8 = 3;
pub const KIND_AUDIO: u8 = 4;
pub const KIND_RAW: u8 = 5;
pub const KIND_SHADER: u8 = 6;

// ---------------------------------------------------------------- values

/// A reference to an object in the pack: entry (file) + object index in it. Stable for one pack build.
#[derive(Clone, Copy, PartialEq, Eq, Hash, Debug)]
pub struct ObjRef {
    pub entry: u32,
    pub obj: u32,
}

/// A serialized field value (Unity YAML, typed by the converter).
#[derive(Clone, Debug, Default)]
pub enum Value {
    #[default]
    Null,
    Int(i64),
    F32(f32),
    /// A number whose text does not round-trip through f32 (kept for string fields / doubles).
    Num(f64, Rc<str>),
    Str(Rc<str>),
    Map(Vec<(Rc<str>, Value)>),
    Seq(Vec<Value>),
    Vec2(Vec2),
    Vec3(Vec3),
    Vec4(Vec4),
    Color(Vec4),
    Ref(ObjRef),
    /// A reference the converter could not resolve (fileID, guid).
    BadRef(i64, Rc<str>),
}

thread_local! {
    static NULLV: &'static Value = Box::leak(Box::new(Value::Null));
}
fn null() -> &'static Value { NULLV.with(|n| *n) }

/// One m_Component entry of a GameObject: `- component: {fileID: n}` (Unity 5.5+) or, in Unity 4 files
/// (BTB1/BTB2), `- <classID>: {fileID: n}` (a one-key map whose key is the component's class id).
pub fn component_ref(c: &Value) -> Option<ObjRef> {
    if let Some(r) = c.get("component").obj_ref() { return Some(r); }
    c.map().first().and_then(|(_, v)| v.obj_ref())
}

impl Value {
    /// Map field (Null when absent or not a map).
    pub fn get(&self, k: &str) -> &Value {
        match self {
            Value::Map(m) => m.iter().find(|(a, _)| &**a == k).map(|(_, v)| v).unwrap_or_else(|| null()),
            _ => null(),
        }
    }
    pub fn has(&self, k: &str) -> bool { matches!(self, Value::Map(m) if m.iter().any(|(a, _)| &**a == k)) }
    pub fn is_null(&self) -> bool { matches!(self, Value::Null) }
    pub fn f64(&self) -> f64 {
        match self {
            Value::Int(i) => *i as f64,
            Value::F32(f) => *f as f64,
            Value::Num(d, _) => *d,
            Value::Str(s) => s.parse().unwrap_or(0.0),
            _ => 0.0,
        }
    }
    pub fn f32(&self) -> f32 { self.f64() as f32 }
    pub fn i64(&self) -> i64 {
        match self {
            Value::Int(i) => *i,
            Value::F32(f) => *f as i64,
            Value::Num(d, _) => *d as i64,
            Value::Str(s) => s.parse().unwrap_or(0),
            _ => 0,
        }
    }
    pub fn i32(&self) -> i32 { self.i64() as i32 }
    pub fn u32(&self) -> u32 { self.i64() as u32 }
    pub fn bool(&self) -> bool { self.i64() != 0 }
    /// Text of a string field (numbers give their YAML text, so `m_text: 0` reads "0").
    pub fn str(&self) -> String {
        match self {
            Value::Str(s) => s.to_string(),
            Value::Num(_, t) => t.to_string(),
            Value::Int(i) => i.to_string(),
            Value::F32(f) => f.to_string(),
            _ => String::new(),
        }
    }
    pub fn seq(&self) -> &[Value] {
        match self {
            Value::Seq(v) => v,
            _ => &[],
        }
    }
    pub fn map(&self) -> &[(Rc<str>, Value)] {
        match self {
            Value::Map(v) => v,
            _ => &[],
        }
    }
    pub fn vec2(&self) -> Vec2 {
        match self {
            Value::Vec2(v) => *v,
            Value::Vec3(v) => v.truncate(),
            Value::Vec4(v) | Value::Color(v) => v.truncate().truncate(),
            _ => Vec2::new(self.get("x").f32(), self.get("y").f32()),
        }
    }
    pub fn vec3(&self) -> Vec3 {
        match self {
            Value::Vec3(v) => *v,
            Value::Vec2(v) => v.extend(0.0),
            Value::Vec4(v) | Value::Color(v) => v.truncate(),
            _ => Vec3::new(self.get("x").f32(), self.get("y").f32(), self.get("z").f32()),
        }
    }
    pub fn vec4(&self) -> Vec4 {
        match self {
            Value::Vec4(v) | Value::Color(v) => *v,
            Value::Vec3(v) => v.extend(0.0),
            Value::Vec2(v) => v.extend(0.0).extend(0.0),
            _ => Vec4::new(self.get("x").f32(), self.get("y").f32(), self.get("z").f32(), self.get("w").f32()),
        }
    }
    pub fn quat(&self) -> Quat {
        let v = self.vec4();
        if v == Vec4::ZERO { Quat::IDENTITY } else { Quat::from_xyzw(v.x, v.y, v.z, v.w) }
    }
    pub fn color(&self) -> Vec4 {
        match self {
            Value::Color(c) | Value::Vec4(c) => *c,
            // Unity 4 ColorRGBA32 (`{serializedVersion: 2, rgba: N}`: gradients, particle, line and trail colours).
            _ if self.has("rgba") && !self.has("r") => Vec4::from_array(super::uyaml::unpack_rgba32(self.get("rgba").i64())),
            _ => Vec4::new(self.get("r").f32(), self.get("g").f32(), self.get("b").f32(), self.get("a").f32()),
        }
    }
    /// Unity Matrix4x4 (e00..e33, row-major names) -> glam column-major.
    pub fn mat4(&self) -> Mat4 {
        let mut a = [0f32; 16];
        for r in 0..4 {
            for c in 0..4 { a[c * 4 + r] = self.get(&format!("e{r}{c}")).f32(); }
        }
        Mat4::from_cols_array(&a)
    }
    pub fn obj_ref(&self) -> Option<ObjRef> {
        match self {
            Value::Ref(r) => Some(*r),
            _ => None,
        }
    }
    /// LayerMask / BitField: `{serializedVersion, m_Bits}` or a plain number.
    pub fn bits(&self) -> u32 {
        if self.has("m_Bits") { self.get("m_Bits").u32() } else { self.u32() }
    }
    /// The same tree as a uyaml Node (the engine pieces' `from_yaml` readers take Nodes): numbers become
    /// their text (f32 shortest round-trip, doubles keep the YAML text), vectors `{x, y, z, w}`, colours
    /// `{r, g, b, a}`, references `{fileID, entry, obj}` (resolve them from the Value, not the Node).
    pub fn to_node(&self) -> super::uyaml::Node {
        use super::uyaml::Node;
        let sc = |s: String| Node::Scalar(s);
        let f = |x: f32| -> String {
            if x.is_infinite() { if x > 0.0 { "Infinity".into() } else { "-Infinity".into() } } else if x.is_nan() { "NaN".into() } else { format!("{x}") }
        };
        let m = |k: &[&str], v: &[f32]| Node::Map(k.iter().zip(v).map(|(k, v)| (k.to_string(), sc(f(*v)))).collect());
        match self {
            Value::Null => sc(String::new()),
            Value::Int(i) => sc(i.to_string()),
            Value::F32(x) => sc(f(*x)),
            Value::Num(_, t) => sc(t.to_string()),
            Value::Str(s) => sc(s.to_string()),
            Value::Map(kv) => Node::Map(kv.iter().map(|(k, v)| (k.to_string(), v.to_node())).collect()),
            Value::Seq(l) => Node::List(l.iter().map(|v| v.to_node()).collect()),
            Value::Vec2(v) => m(&["x", "y"], &[v.x, v.y]),
            Value::Vec3(v) => m(&["x", "y", "z"], &[v.x, v.y, v.z]),
            Value::Vec4(v) => m(&["x", "y", "z", "w"], &[v.x, v.y, v.z, v.w]),
            Value::Color(c) => m(&["r", "g", "b", "a"], &[c.x, c.y, c.z, c.w]),
            Value::Ref(r) => Node::Map(vec![("fileID".into(), sc("1".into())), ("entry".into(), sc(r.entry.to_string())), ("obj".into(), sc(r.obj.to_string()))]),
            Value::BadRef(fid, g) => Node::Map(vec![("fileID".into(), sc(fid.to_string())), ("guid".into(), sc(g.to_string()))]),
        }
    }
}

// ---------------------------------------------------------------- reading

struct Rd<'a> {
    b: &'a [u8],
    p: usize,
}

impl<'a> Rd<'a> {
    fn new(b: &'a [u8]) -> Self { Rd { b, p: 0 } }
    fn bytes(&mut self, n: usize) -> &'a [u8] {
        let s = &self.b[self.p.min(self.b.len())..(self.p + n).min(self.b.len())];
        self.p += n;
        s
    }
    fn u8(&mut self) -> u8 { self.bytes(1).first().copied().unwrap_or(0) }
    fn u16(&mut self) -> u16 { let b = self.bytes(2); if b.len() == 2 { u16::from_le_bytes([b[0], b[1]]) } else { 0 } }
    fn u32(&mut self) -> u32 { let b = self.bytes(4); if b.len() == 4 { u32::from_le_bytes([b[0], b[1], b[2], b[3]]) } else { 0 } }
    fn u64(&mut self) -> u64 { self.u32() as u64 | (self.u32() as u64) << 32 }
    fn i64(&mut self) -> i64 { self.u64() as i64 }
    fn f32(&mut self) -> f32 { f32::from_bits(self.u32()) }
    fn f64(&mut self) -> f64 { f64::from_bits(self.u64()) }
    fn var(&mut self) -> u64 {
        let mut v = 0u64;
        let mut sh = 0;
        loop {
            let b = self.u8();
            v |= ((b & 0x7f) as u64) << sh;
            if b & 0x80 == 0 || sh > 63 { break; }
            sh += 7;
        }
        v
    }
    fn svar(&mut self) -> i64 { let v = self.var(); ((v >> 1) as i64) ^ -((v & 1) as i64) }
    fn str(&mut self) -> String { let n = self.u32() as usize; String::from_utf8_lossy(self.bytes(n)).into_owned() }
    fn f32s(&mut self, n: usize) -> Vec<f32> { (0..n).map(|_| self.f32()).collect() }
}

pub struct EntryInfo {
    pub kind: u8,
    pub deflated: bool,
    pub class_id: u16,
    /// "Assets/Scenes/Title Screen.unity", "Assets/Mesh/anvil.asset#4300000", "builtin/Cube", ...
    pub path: String,
    /// File stem, or m_Name for meshes.
    pub name: String,
    pub guid: String,
    pub offset: u64,
    pub stored: u32,
    pub raw: u32,
}

pub struct Pack {
    file: RefCell<std::fs::File>,
    pub entries: Vec<EntryInfo>,
    pub scenes: Vec<u32>,
    by_path: HashMap<String, u32>,
}

impl Pack {
    pub fn open(path: &str) -> Result<Pack, String> {
        let mut f = std::fs::File::open(path).map_err(|e| format!("{path}: {e}"))?;
        let mut h = [0u8; 32];
        f.read_exact(&mut h).map_err(|e| e.to_string())?;
        let mut r = Rd::new(&h);
        if r.bytes(4) != b"JGPK" { return Err(format!("{path}: not a JGPK pack")); }
        let ver = r.u32();
        if ver != 1 { return Err(format!("{path}: pack version {ver}, expected 1")); }
        let n = r.u32();
        r.u32();
        let off = r.u64();
        let stored = r.u32() as usize;
        let raw = r.u32() as usize;
        f.seek(SeekFrom::Start(off)).map_err(|e| e.to_string())?;
        let mut ci = vec![0u8; stored];
        f.read_exact(&mut ci).map_err(|e| e.to_string())?;
        let idx = miniz_oxide::inflate::decompress_to_vec(&ci).map_err(|e| format!("index inflate: {e:?}"))?;
        if idx.len() != raw { return Err("index size mismatch".into()); }
        let mut r = Rd::new(&idx);
        let mut entries = Vec::with_capacity(n as usize);
        let mut by_path = HashMap::new();
        for i in 0..n {
            let e = EntryInfo {
                kind: r.u8(),
                deflated: r.u8() != 0,
                class_id: r.u16(),
                path: r.str(),
                name: r.str(),
                guid: r.str(),
                offset: r.u64(),
                stored: r.u32(),
                raw: r.u32(),
            };
            by_path.insert(e.path.clone(), i);
            entries.push(e);
        }
        let ns = r.u32();
        let scenes = (0..ns).map(|_| r.u32()).collect();
        Ok(Pack { file: RefCell::new(f), entries, scenes, by_path })
    }

    pub fn blob(&self, e: u32) -> Vec<u8> {
        let info = &self.entries[e as usize];
        let mut f = self.file.borrow_mut();
        let mut buf = vec![0u8; info.stored as usize];
        if f.seek(SeekFrom::Start(info.offset)).is_err() || f.read_exact(&mut buf).is_err() {
            crate::error!("pack: cannot read entry {e} ({})", info.path);
            return Vec::new();
        }
        if info.deflated {
            miniz_oxide::inflate::decompress_to_vec(&buf).unwrap_or_else(|_| {
                crate::error!("pack: inflate failed for {}", info.path);
                Vec::new()
            })
        } else {
            buf
        }
    }
    pub fn find_path(&self, p: &str) -> Option<u32> { self.by_path.get(p).copied() }
    /// First entry of a kind with that name (file stem / mesh name).
    pub fn find(&self, kind: u8, name: &str) -> Option<u32> {
        self.entries.iter().position(|e| e.kind == kind && e.name == name).map(|i| i as u32)
    }
}

/// One serialized object (a YAML document).
pub struct Obj {
    pub class_id: u16,
    pub stripped: bool,
    pub file_id: i64,
    /// YAML root key: "GameObject", "MonoBehaviour", "Rigidbody", ...
    pub type_name: Rc<str>,
    /// MonoBehaviour script class ("Doll", "TMPro.TextMeshProUGUI", "UnityEngine.UI.Image").
    pub script: Option<Rc<str>>,
    pub value: Value,
}

pub struct ObjFile {
    pub entry: u32,
    pub objs: Vec<Obj>,
}

fn read_value(r: &mut Rd, st: &[Rc<str>]) -> Value {
    let s = |r: &mut Rd| st.get(r.var() as usize).cloned().unwrap_or_else(|| Rc::from(""));
    match r.u8() {
        0 => Value::Null,
        1 => Value::Int(r.svar()),
        2 => Value::F32(r.f32()),
        3 => {
            let d = r.f64();
            Value::Num(d, s(r))
        }
        4 => Value::Str(s(r)),
        5 => {
            let n = r.var() as usize;
            let mut m = Vec::with_capacity(n);
            for _ in 0..n {
                let k = s(r);
                m.push((k, read_value(r, st)));
            }
            Value::Map(m)
        }
        6 => {
            let n = r.var() as usize;
            Value::Seq((0..n).map(|_| read_value(r, st)).collect())
        }
        7 => Value::Vec2(Vec2::new(r.f32(), r.f32())),
        8 => Value::Vec3(Vec3::new(r.f32(), r.f32(), r.f32())),
        9 => Value::Vec4(Vec4::new(r.f32(), r.f32(), r.f32(), r.f32())),
        10 => Value::Color(Vec4::new(r.f32(), r.f32(), r.f32(), r.f32())),
        11 => {
            let entry = r.var() as u32;
            let obj = r.var() as u32;
            Value::Ref(ObjRef { entry, obj })
        }
        12 => {
            let fid = r.svar();
            Value::BadRef(fid, s(r))
        }
        t => {
            crate::error!("pack: bad value tag {t}");
            Value::Null
        }
    }
}

fn decode_objects(entry: u32, b: &[u8]) -> ObjFile {
    let mut r = Rd::new(b);
    let ns = r.u32() as usize;
    let st: Vec<Rc<str>> = (0..ns).map(|_| Rc::from(r.str().as_str())).collect();
    let n = r.u32() as usize;
    let mut objs = Vec::with_capacity(n);
    for _ in 0..n {
        let class_id = r.u16();
        let stripped = r.u8() != 0;
        let file_id = r.i64();
        let type_name = st.get(r.var() as usize).cloned().unwrap_or_else(|| Rc::from(""));
        let sc = r.var() as usize;
        let script = if sc == 0 { None } else { st.get(sc - 1).cloned() };
        let value = read_value(&mut r, &st);
        objs.push(Obj { class_id, stripped, file_id, type_name, script, value });
    }
    ObjFile { entry, objs }
}

// ---------------------------------------------------------------- asset types

/// A Mesh asset: the render mesh plus everything else the converter kept.
pub struct MeshAsset {
    pub entry: u32,
    pub name: String,
    pub mesh: Gc<Mesh>,
    pub vertex_count: u32,
    /// Float channels by Unity VertexAttribute index (0 pos, 1 normal, 2 tangent, 3 color, 4-11 uv0-7,
    /// 12 blend weights): (dimension, values).
    pub channels: Vec<Option<(u8, Vec<f32>)>>,
    /// Blend indices (channel 13): (dimension, values).
    pub blend_indices: Option<(u8, Vec<u32>)>,
    pub submeshes: Vec<SubMesh>,
    pub bindposes: Vec<Mat4>,
    pub bone_name_hashes: Vec<u32>,
    pub root_bone_name_hash: u32,
    pub bounds_center: Vec3,
    pub bounds_extent: Vec3,
}

pub struct SubMesh {
    /// 0 triangles, 2 quads, 3 lines, 4 line strip, 5 points
    pub topology: u32,
    pub base_vertex: i32,
    pub first_vertex: u32,
    pub vertex_count: u32,
    pub center: Vec3,
    pub extent: Vec3,
    /// Indices with base_vertex already added.
    pub indices: Vec<u32>,
}

impl MeshAsset {
    pub fn tangents(&self) -> Vec<Vec4> {
        match self.channels.get(2).and_then(|c| c.as_ref()) {
            Some((d, v)) => v.chunks(*d as usize).map(|c| Vec4::new(c[0], *c.get(1).unwrap_or(&0.0), *c.get(2).unwrap_or(&0.0), *c.get(3).unwrap_or(&1.0))).collect(),
            None => Vec::new(),
        }
    }
    /// UV set n (0..7), first two components.
    pub fn uv(&self, n: usize) -> Vec<[f32; 2]> {
        match self.channels.get(4 + n).and_then(|c| c.as_ref()) {
            Some((d, v)) => v.chunks(*d as usize).map(|c| [c[0], *c.get(1).unwrap_or(&0.0)]).collect(),
            None => Vec::new(),
        }
    }
    /// Per-vertex (weights, indices), 4 influences (padded with zeros).
    pub fn bone_weights(&self) -> Vec<([f32; 4], [u32; 4])> { bone_weights_of(self.vertex_count, &self.channels, &self.blend_indices) }
}

fn bone_weights_of(vertex_count: u32, channels: &[Option<(u8, Vec<f32>)>], blend_indices: &Option<(u8, Vec<u32>)>) -> Vec<([f32; 4], [u32; 4])> {
    {
        let (Some(Some((wd, w))), Some((id, i))) = (channels.get(12), blend_indices) else { return Vec::new() };
        (0..vertex_count as usize)
            .map(|v| {
                let mut ww = [0f32; 4];
                let mut ii = [0u32; 4];
                for k in 0..4 {
                    if k < *wd as usize { ww[k] = w[v * *wd as usize + k]; }
                    if k < *id as usize { ii[k] = i[v * *id as usize + k]; }
                }
                // Unity stores n-1 weights when the dimension is short; the last is 1 - sum.
                if (*wd as usize) < (*id as usize) {
                    let s: f32 = ww[..*wd as usize].iter().sum();
                    ww[*wd as usize] = (1.0 - s).max(0.0);
                }
                (ww, ii)
            })
            .collect()
    }
}

fn decode_mesh(entry: u32, b: &[u8]) -> MeshAsset {
    let mut r = Rd::new(b);
    let name = r.str();
    let vc = r.u32();
    let nch = r.u32();
    let mut channels: Vec<Option<(u8, Vec<f32>)>> = (0..13).map(|_| None).collect();
    let mut blend_indices = None;
    for _ in 0..nch {
        let ci = r.u8() as usize;
        let dim = r.u8();
        let int_kind = r.u8() != 0;
        let n = vc as usize * dim as usize;
        if int_kind {
            blend_indices = Some((dim, (0..n).map(|_| r.u32()).collect()));
        } else {
            let v = r.f32s(n);
            if ci < 13 { channels[ci] = Some((dim, v)); }
        }
    }
    let ns = r.u32();
    let mut subs = Vec::new();
    for _ in 0..ns {
        let topology = r.u32();
        let base_vertex = r.u32() as i32;
        let first_vertex = r.u32();
        let vertex_count = r.u32();
        let center = Vec3::new(r.f32(), r.f32(), r.f32());
        let extent = Vec3::new(r.f32(), r.f32(), r.f32());
        let ni = r.u32() as usize;
        let indices = (0..ni).map(|_| (r.u32() as i64 + base_vertex as i64).max(0) as u32).collect();
        subs.push(SubMesh { topology, base_vertex, first_vertex, vertex_count, center, extent, indices });
    }
    let nb = r.u32();
    let bindposes: Vec<Mat4> = (0..nb)
        .map(|_| {
            let rows = r.f32s(16);
            Mat4::from_cols_array(&rows.try_into().unwrap()).transpose()
        })
        .collect();
    let nh = r.u32();
    let bone_name_hashes = (0..nh).map(|_| r.u32()).collect();
    let root_bone_name_hash = r.u32();
    let bounds_center = Vec3::new(r.f32(), r.f32(), r.f32());
    let bounds_extent = Vec3::new(r.f32(), r.f32(), r.f32());
    // Render mesh.
    let mut m = Mesh::new();
    {
        let mm = m.m();
        mm.name = name.clone();
        let v3 = |c: &Option<(u8, Vec<f32>)>| -> Vec<Vec3> {
            match c {
                Some((d, v)) => v.chunks(*d as usize).map(|c| Vec3::new(c[0], *c.get(1).unwrap_or(&0.0), *c.get(2).unwrap_or(&0.0))).collect(),
                None => Vec::new(),
            }
        };
        mm.vertices = v3(&channels[0]);
        mm.normals = v3(&channels[1]);
        if let Some((d, v)) = &channels[3] {
            mm.colors = v.chunks(*d as usize).map(|c| Vec4::new(c[0], *c.get(1).unwrap_or(&1.0), *c.get(2).unwrap_or(&1.0), *c.get(3).unwrap_or(&1.0))).collect();
        }
        if let Some((d, v)) = &channels[4] {
            mm.uv = v.chunks(*d as usize).map(|c| [c[0], *c.get(1).unwrap_or(&0.0)]).collect();
        }
        for (i, s) in subs.iter().enumerate() {
            let tris = if s.topology == 0 { s.indices.clone() } else { Vec::new() };
            mm.set_triangles(tris, i);
        }
        mm.bounds_min = bounds_center - bounds_extent;
        mm.bounds_max = bounds_center + bounds_extent;
        // Skinning data (SkinnedMeshRenderer reads Mesh.bindposes / boneWeights).
        mm.bindposes = bindposes.clone();
        mm.bone_weights = bone_weights_of(vc, &channels, &blend_indices)
            .into_iter()
            .map(|(w, i)| super::skinning::BoneWeight::from_arrays([i[0] as i32, i[1] as i32, i[2] as i32, i[3] as i32], w))
            .collect();
        if mm.normals.is_empty() && !mm.vertices.is_empty() { mm.recalculate_normals(); }
        mm.mark_dirty();
    }
    let _ = &mut m;
    MeshAsset { entry, name, mesh: m, vertex_count: vc, channels, blend_indices, submeshes: subs, bindposes, bone_name_hashes, root_bone_name_hash, bounds_center, bounds_extent }
}

pub const TEX_MIPS: u32 = 1;
pub const TEX_CLAMP_U: u32 = 2;
pub const TEX_CLAMP_V: u32 = 4;
pub const TEX_SRGB: u32 = 8;
pub const TEX_NORMALMAP: u32 = 16;
pub const TEX_POINT: u32 = 32;
pub const TEX_CUBE: u32 = 64;

/// A texture asset: the host texture plus its import settings and original size (TMP glyph rects and
/// sprite rects are in original pixels).
pub struct TextureAsset {
    pub entry: u32,
    pub tex: Gc<Texture>,
    pub width: u32,
    pub height: u32,
    pub orig_width: u32,
    pub orig_height: u32,
    pub flags: u32,
    pub aniso: u32,
}

/// UnityEngine.AudioClip: the encoded file (ogg/wav/mp3), read from the pack on first use.
pub struct AudioClip {
    pub entry: u32,
    pub name: String,
    /// "ogg", "wav" or "mp3"
    pub format: String,
    data: RefCell<Option<Rc<[u8]>>>,
}

impl AudioClip {
    pub fn data(&self) -> Rc<[u8]> {
        if let Some(d) = self.data.borrow().as_ref() { return d.clone(); }
        let d: Rc<[u8]> = with_pack(|p| p.blob(self.entry)).map(Rc::from).unwrap_or_else(|| Rc::from(Vec::new()));
        *self.data.borrow_mut() = Some(d.clone());
        d
    }
}

/// UnityEngine.Sprite (enough for UI): texture + rect in original texture pixels.
pub struct Sprite {
    pub name: String,
    pub texture: Option<Rc<TextureAsset>>,
    pub rect: Vec4,
    pub pivot: Vec2,
    pub border: Vec4,
    pub pixels_per_unit: f32,
}

/// Where a loaded component came from, for `serialized_fields`.
struct Origin {
    any: Weak<dyn Any>,
    file: Rc<ObjFile>,
    obj: u32,
}

#[derive(Default)]
struct Store {
    pack: Option<Rc<Pack>>,
    objects: HashMap<u32, Rc<ObjFile>>,
    meshes: HashMap<u32, Rc<MeshAsset>>,
    textures: HashMap<u32, Rc<TextureAsset>>,
    materials: HashMap<ObjRef, Gc<Material>>,
    clips: HashMap<u32, Rc<AudioClip>>,
    sprites: HashMap<ObjRef, Rc<Sprite>>,
    engine_clips: HashMap<u32, Option<Gc<super::audio::AudioClip>>>,
    ui_sprites: HashMap<ObjRef, Gc<super::ui::Sprite>>,
    phys_mats: HashMap<ObjRef, Gc<super::physics::PhysicMaterial>>,
    origins: HashMap<usize, Origin>,
    scripts: HashMap<String, Factory>,
    /// Engine implementations of Unity's own MonoBehaviours (UnityEngine.UI.*, TMPro.*, EventSystems):
    /// used when the game registers nothing under that name.
    engine_scripts: HashMap<String, Factory>,
    builtins: HashMap<u32, Factory>,
    defaults_done: bool,
    pending_scene: Option<(String, bool)>,
    next_scene: u32,
    /// Loaded scenes: (handle, name, pack entry), load order.
    loaded_scenes: Vec<(u32, String, u32)>,
    /// SceneManager.LoadSceneAsync / UnloadSceneAsync operations, FIFO (Unity runs them in order).
    async_ops: Vec<Rc<RefCell<AsyncOp>>>,
    settings: SceneSettings,
}

thread_local! {
    static STORE: RefCell<Store> = RefCell::new(Store::default());
}

fn store<R>(f: impl FnOnce(&mut Store) -> R) -> R { STORE.with(|s| f(&mut s.borrow_mut())) }

/// Default data path: `/data/juice.pak` under the WASI root (the host maps "/" to its <root>).
pub const DEFAULT_PACK: &str = "/data/juice.pak";

/// Opens the pack (replacing any open one and dropping all caches).
pub fn open(path: &str) -> Result<(), String> {
    let p = Pack::open(path)?;
    crate::info!("pack {path}: {} entries, {} scenes", p.entries.len(), p.scenes.len());
    store(|s| {
        s.pack = Some(Rc::new(p));
        s.objects.clear();
        s.meshes.clear();
        s.textures.clear();
        s.materials.clear();
        s.clips.clear();
        s.sprites.clear();
        s.engine_clips.clear();
        s.ui_sprites.clear();
        s.phys_mats.clear();
    });
    Ok(())
}

// ---------------------------------------------------------------- engine asset objects

/// UnityEngine.AudioClip for an audio entry (decoded or streamed by engine/audio), one per entry.
pub fn engine_clip(e: u32) -> Option<Gc<super::audio::AudioClip>> {
    if let Some(c) = store(|s| s.engine_clips.get(&e).cloned()) { return c; }
    let c = audio_clip(e)?;
    let data = c.data();
    let res = match c.format.as_str() {
        "ogg" => super::audio::AudioClip::from_ogg(&c.name, data.to_vec()),
        "wav" => super::audio::AudioClip::from_wav(&c.name, &data),
        "mp3" => super::audio::AudioClip::from_mp3(&c.name, data.to_vec()),
        f => Err(format!("unsupported clip format {f}")),
    };
    let g = match res {
        Ok(g) => Some(g),
        Err(err) => { crate::warn!("assets: clip {}: {err}", c.name); None }
    };
    store(|s| s.engine_clips.insert(e, g.clone()));
    g
}

/// Unity's built-in UI sprites (unity_builtin_extra) by the converter's entry name -> fileID.
fn builtin_ui_sprite_id(name: &str) -> Option<i64> {
    Some(match name {
        "UISprite-10901" => 10901,
        "UISprite" => 10905,
        "Background" => 10907,
        "UISprite-10909" => 10909,
        "UIMask" => 10911,
        "InputFieldBackground" => 10913,
        "Knob" => 10915,
        "Checkmark" => 10917,
        "DropdownArrow" => 10919,
        _ => return None,
    })
}

/// UnityEngine.Sprite for the UI (ui::Sprite), one per sprite object. Built-in UI sprites come from
/// ui::graphic::builtin_sprite (drawn in code; the pack has 4x4 white stand-ins).
pub fn ui_sprite(r: ObjRef) -> Option<Gc<super::ui::Sprite>> {
    if let Some(s) = store(|s| s.ui_sprites.get(&r).cloned()) { return Some(s); }
    let builtin = with_pack(|p| p.entries.get(r.entry as usize).filter(|e| e.path.starts_with("builtin/")).map(|e| e.name.clone())).flatten();
    let g = match builtin.as_deref().and_then(builtin_ui_sprite_id).and_then(super::ui::graphic::builtin_sprite) {
        Some(b) => b,
        None => {
            let s = sprite(r)?;
            Gc::new(super::ui::Sprite {
                name: s.name.clone(),
                texture: s.texture.as_ref().map(|t| t.tex.clone()),
                rect: super::ui::Rect { x: s.rect.x, y: s.rect.y, width: s.rect.z, height: s.rect.w },
                border: s.border,
                pixels_per_unit: s.pixels_per_unit,
                pivot: s.pivot,
            })
        }
    };
    store(|s| s.ui_sprites.insert(r, g.clone()));
    Some(g)
}

/// UnityEngine.PhysicMaterial asset (shared, one per asset).
pub fn physic_material(r: ObjRef) -> Option<Gc<super::physics::PhysicMaterial>> {
    use super::physics::{PhysicMaterial, PhysicMaterialCombine};
    if let Some(m) = store(|s| s.phys_mats.get(&r).cloned()) { return Some(m); }
    let (f, i) = object(r)?;
    let o = &f.objs[i as usize];
    if o.class_id != 134 { return None; }
    let m = &o.value;
    let g = Gc::new(PhysicMaterial {
        name: m.get("m_Name").str(),
        dynamic_friction: m.get("dynamicFriction").f32(),
        static_friction: m.get("staticFriction").f32(),
        bounciness: m.get("bounciness").f32(),
        friction_combine: PhysicMaterialCombine::from_i32(m.get("frictionCombine").i32()),
        bounce_combine: PhysicMaterialCombine::from_i32(m.get("bounceCombine").i32()),
    });
    store(|s| s.phys_mats.insert(r, g.clone()));
    Some(g)
}

/// TMP_FontAsset by its asset name, from the engine font table (data/fonts/<name>.jgf, ui/font.rs).
pub fn font(r: ObjRef) -> Option<Gc<super::ui::font::FontAsset>> {
    let (f, i) = object(r)?;
    let name = f.objs[i as usize].value.get("m_Name").str();
    super::ui::font::get(&name)
}

pub fn is_open() -> bool { store(|s| s.pack.is_some()) }
pub fn pack() -> Option<Rc<Pack>> { store(|s| s.pack.clone()) }
fn with_pack<R>(f: impl FnOnce(&Pack) -> R) -> Option<R> { pack().map(|p| f(&p)) }
pub fn entry_kind(e: u32) -> u8 { with_pack(|p| p.entries.get(e as usize).map(|x| x.kind).unwrap_or(0)).unwrap_or(0) }

/// The decoded objects of a YAML file entry (scene, prefab, material, ScriptableObject...).
pub fn objects(e: u32) -> Option<Rc<ObjFile>> {
    if let Some(f) = store(|s| s.objects.get(&e).cloned()) { return Some(f); }
    if entry_kind(e) != KIND_OBJECTS { return None; }
    let b = with_pack(|p| p.blob(e))?;
    let f = Rc::new(decode_objects(e, &b));
    store(|s| s.objects.insert(e, f.clone()));
    Some(f)
}

/// The serialized value of any object in the pack.
pub fn object(r: ObjRef) -> Option<(Rc<ObjFile>, u32)> {
    let f = objects(r.entry)?;
    if (r.obj as usize) < f.objs.len() { Some((f, r.obj)) } else { None }
}

pub fn mesh_asset(e: u32) -> Option<Rc<MeshAsset>> {
    if let Some(m) = store(|s| s.meshes.get(&e).cloned()) { return Some(m); }
    if entry_kind(e) != KIND_MESH { return None; }
    let b = with_pack(|p| p.blob(e))?;
    let m = Rc::new(decode_mesh(e, &b));
    store(|s| s.meshes.insert(e, m.clone()));
    Some(m)
}

pub fn texture_asset(e: u32) -> Option<Rc<TextureAsset>> {
    if let Some(t) = store(|s| s.textures.get(&e).cloned()) { return Some(t); }
    if entry_kind(e) != KIND_TEXTURE { return None; }
    let (b, name) = with_pack(|p| (p.blob(e), p.entries[e as usize].name.clone()))?;
    let mut r = Rd::new(&b);
    let (w, h, ow, oh, flags, aniso, _) = (r.u32(), r.u32(), r.u32(), r.u32(), r.u32(), r.u32(), r.u32());
    let px = &b[28.min(b.len())..];
    if px.len() < (w * h * 4) as usize {
        crate::error!("texture {name}: short data");
        return None;
    }
    let tex = Texture::from_rgba(&name, w, h, px, flags & TEX_MIPS != 0, flags & (TEX_CLAMP_U | TEX_CLAMP_V) != 0);
    let t = Rc::new(TextureAsset { entry: e, tex, width: w, height: h, orig_width: ow, orig_height: oh, flags, aniso });
    store(|s| s.textures.insert(e, t.clone()));
    Some(t)
}

/// The RGBA8 pixels of a pack texture (for scripts that read a texture's pixels).
pub fn texture_rgba(e: u32) -> Option<Vec<u8>> {
    if entry_kind(e) != KIND_TEXTURE { return None; }
    let b = with_pack(|p| p.blob(e))?;
    let mut r = Rd::new(&b);
    let (w, h) = (r.u32(), r.u32());
    let n = (w * h * 4) as usize;
    if b.len() < 28 + n { return None; }
    Some(b[28..28 + n].to_vec())
}

pub fn audio_clip(e: u32) -> Option<Rc<AudioClip>> {
    if let Some(c) = store(|s| s.clips.get(&e).cloned()) { return Some(c); }
    if entry_kind(e) != KIND_AUDIO { return None; }
    let (name, path) = with_pack(|p| (p.entries[e as usize].name.clone(), p.entries[e as usize].path.clone()))?;
    let format = path.rsplit('.').next().unwrap_or("").to_ascii_lowercase();
    let c = Rc::new(AudioClip { entry: e, name, format, data: RefCell::new(None) });
    store(|s| s.clips.insert(e, c.clone()));
    Some(c)
}

/// Raw file bytes (TextAsset, fonts, json...).
pub fn raw_bytes(e: u32) -> Option<Vec<u8>> {
    if entry_kind(e) != KIND_RAW { return None; }
    with_pack(|p| p.blob(e))
}

pub fn shader_name(e: u32) -> Option<String> {
    if entry_kind(e) != KIND_SHADER { return None; }
    let b = with_pack(|p| p.blob(e))?;
    Some(Rd::new(&b).str())
}

/// `Resources.Load(path)`: path under any Assets/Resources/ folder, without extension.
pub fn resources_find(path: &str) -> Vec<u32> {
    let p = path.trim_start_matches('/').to_ascii_lowercase();
    with_pack(|pk| {
        pk.entries
            .iter()
            .enumerate()
            .filter(|(_, e)| {
                let lp = e.path.to_ascii_lowercase();
                let Some(i) = lp.find("/resources/") else { return false };
                let rest = &lp[i + 11..];
                let rest = rest.split('#').next().unwrap_or(rest);
                let stem = match rest.rfind('.') { Some(d) => &rest[..d], None => rest };
                stem == p
            })
            .map(|(i, _)| i as u32)
            .collect()
    })
    .unwrap_or_default()
}

// ---------------------------------------------------------------- materials

/// Material property slots (render::Material.params index) the converter's materials use:
/// 0 main color, 1 _MainTex scale/offset, 2 emission, 3 (glossiness, metallic, cutoff, bump scale).
pub static MAT_SLOTS: &[(&str, u8)] = &[
    ("_Color", 0),
    ("_TintColor", 0),
    ("_BaseColor", 0),
    ("_FaceColor", 0),
    ("_MainTex_ST", 1),
    ("_EmissionColor", 2),
    ("_Glossiness", 3),
    ("_Metallic", 4),
    ("_Cutoff", 5),
    ("_BumpScale", 6),
];
pub static MAT_TEX_SLOTS: &[(&str, u8)] = &[("_MainTex", 0), ("_BaseMap", 0), ("_FaceTex", 0), ("_BumpMap", 1), ("_EmissionMap", 2), ("_MetallicGlossMap", 3)];

/// Raw saved properties of a material: (textures name -> (texture, scale, offset), floats, colors).
pub struct MaterialProps {
    pub shader: String,
    pub textures: Vec<(String, Option<Rc<TextureAsset>>, Vec2, Vec2)>,
    pub floats: Vec<(String, f32)>,
    pub colors: Vec<(String, Vec4)>,
    pub keywords: Vec<String>,
    pub render_queue: i32,
}

fn prop_list(v: &Value) -> Vec<(Rc<str>, &Value)> {
    // serializedVersion 3: a map; older: a list of one-key maps; Unity 4 (serializedVersion 2 under a
    // version-3 material): repeated `data: {first: {name: _MainTex}, second: <value>}` entries.
    let unity4 = |k: &Rc<str>, v: &'_ Value| -> Option<Rc<str>> {
        if &**k != "data" { return None; }
        let n = v.get("first").get("name").str();
        if n.is_empty() { None } else { Some(Rc::from(n.as_str())) }
    };
    match v {
        Value::Map(m) => m.iter().map(|(k, v)| match unity4(k, v) { Some(n) => (n, v.get("second")), None => (k.clone(), v) }).collect(),
        Value::Seq(l) => l.iter().flat_map(|e| e.map().iter().map(|(k, v)| (k.clone(), v))).collect(),
        _ => Vec::new(),
    }
}

pub fn material_props(r: ObjRef) -> Option<MaterialProps> {
    let (f, i) = object(r)?;
    let o = &f.objs[i as usize];
    if o.class_id != 21 { return None; }
    let v = &o.value;
    let shader = v.get("m_Shader").obj_ref().and_then(|s| shader_name(s.entry)).unwrap_or_default();
    let sp = v.get("m_SavedProperties");
    let textures = prop_list(sp.get("m_TexEnvs"))
        .into_iter()
        .map(|(k, t)| (k.to_string(), t.get("m_Texture").obj_ref().and_then(|r| texture_asset(r.entry)), t.get("m_Scale").vec2(), t.get("m_Offset").vec2()))
        .collect();
    let floats = prop_list(sp.get("m_Floats")).into_iter().map(|(k, x)| (k.to_string(), x.f32())).collect();
    let colors = prop_list(sp.get("m_Colors")).into_iter().map(|(k, x)| (k.to_string(), x.color())).collect();
    let mut keywords: Vec<String> = v.get("m_ValidKeywords").seq().iter().map(|k| k.str()).collect();
    if keywords.is_empty() { keywords = v.get("m_ShaderKeywords").str().split_whitespace().map(|s| s.to_string()).collect(); }
    Some(MaterialProps { shader, textures, floats, colors, keywords, render_queue: v.get("m_CustomRenderQueue").i32() })
}

/// The host shader for a Unity shader name: the translated game shader (shader_table), or a stand-in for
/// built-in / untranslated shaders (None = no stand-in in the table; `material_dev` then picks a DEV one).
pub fn shader_def_for(name: &str) -> Option<&'static super::shader_table::ShaderDef> {
    use super::shader_table as st;
    if let Some(d) = st::by_unity_name(name) { return Some(d); }
    // PORT: stand-ins for built-in shaders the game uses that have no translation of their own.
    let alias = match name {
        "Legacy Shaders/Diffuse" | "Legacy Shaders/Bumped Diffuse" | "Legacy Shaders/Specular" => st::STANDARD,
        "Sprites/Default" | "UI/Default Font" => st::UI_DEFAULT,
        "Legacy Shaders/Particles/Alpha Blended" | "Legacy Shaders/Particles/Additive" | "Legacy Shaders/Particles/Alpha Blended Premultiply"
        | "Particles/Alpha Blended" | "Particles/Additive" | "Mobile/Particles/Additive" | "Mobile/Particles/Alpha Blended" => st::PARTICLES_STANDARD_UNLIT,
        "TextMeshPro/Distance Field (Surface)" | "TextMeshPro/Mobile/Distance Field - Masking" => st::TMP_SDF,
        _ => return None,
    };
    st::by_id(alias)
}

/// Default textures for a ShaderDef's `tex_defaults` ("black", "gray", "bump"; "white" = the host's).
pub fn default_texture(kind: &str) -> Option<Gc<Texture>> {
    thread_local! { static T: RefCell<HashMap<&'static str, Gc<Texture>>> = RefCell::new(HashMap::new()); }
    let (key, px): (&'static str, [u8; 4]) = match kind {
        "black" => ("black", [0, 0, 0, 0]),
        "gray" | "grey" => ("gray", [128, 128, 128, 128]),
        // UnpackNormal (x * a, y): (0.5, 0.5) = flat.
        "bump" => ("bump", [128, 128, 255, 255]),
        _ => return None,
    };
    if let Some(t) = T.with(|t| t.borrow().get(key).cloned()) { return Some(t); }
    let t = Texture::from_rgba(&format!("default-{key}"), 1, 1, &px, false, false);
    T.with(|m| m.borrow_mut().insert(key, t.clone()));
    Some(t)
}

/// A material asset as Unity loads it, through shader_table (wip/shaders/PIECE.md recipe): the shader's
/// Properties defaults and pass state, then every saved Color/Float, texture (+ `<name>_ST`) and keyword;
/// _SrcBlend/_DstBlend, _ZWrite and _Cull where the shader takes them; m_CustomRenderQueue.
pub fn material_from_props(name: &str, p: &MaterialProps) -> Option<Material> {
    let def = shader_def_for(&p.shader)?;
    let mut m = super::shader_table::material(def);
    m.name = name.to_string();
    for (k, c) in &p.colors { m.set_vector(k, *c); }
    for (k, v) in &p.floats { m.set_float(k, *v); }
    for (k, t, sc, of) in &p.textures {
        if let Some(t) = t { m.set_texture(k, Some(t.tex.clone())); }
        m.set_vector(&format!("{k}_ST"), Vec4::new(sc.x, sc.y, of.x, of.y));
    }
    // Unity's defaults for textures the material leaves empty.
    for (k, d) in def.tex_defaults {
        let empty = p.textures.iter().all(|(n, t, _, _)| n != k || t.is_none());
        if empty {
            if let (Some(t), Some((_, s))) = (default_texture(d), def.tex_slots.iter().find(|(n, _)| n == k)) { m.textures[*s as usize] = Some(t); }
        }
    }
    for kw in &p.keywords { m.set_keyword(kw, true); }
    let has = |n: &str| def.slots.iter().any(|(s, _)| *s == n);
    let fl = |n: &str| p.floats.iter().find(|(k, _)| k == n).map(|(_, v)| *v);
    if has("_SrcBlend") && has("_DstBlend") {
        if let (Some(s), Some(d)) = (fl("_SrcBlend"), fl("_DstBlend")) { m.blend = super::shader_table::blend_from_factors(s as u32, d as u32); }
        if let Some(z) = fl("_ZWrite") { m.depth_write = z != 0.0; }
    }
    if has("_Cull") { if let Some(c) = fl("_Cull") { m.cull = c as u32; } }
    if p.render_queue >= 0 { m.render_queue = p.render_queue; }
    Some(m)
}

/// The shared render::Material of a material asset (Renderer.sharedMaterial).
pub fn material(r: ObjRef) -> Option<Gc<Material>> {
    if let Some(m) = store(|s| s.materials.get(&r).cloned()) { return Some(m); }
    let p = material_props(r)?;
    let name = object(r).map(|(f, i)| f.objs[i as usize].value.get("m_Name").str()).unwrap_or_default();
    let m = match material_from_props(&name, &p) {
        Some(m) => m,
        None => {
            warn_once(&format!("material {name}: shader '{}' has no host shader, DEV stand-in", p.shader));
            material_dev(&name, &p)
        }
    };
    let g = Gc::new(m);
    store(|s| s.materials.insert(r, g.clone()));
    Some(g)
}

fn warn_once(msg: &str) {
    thread_local! { static SEEN: RefCell<std::collections::HashSet<String>> = RefCell::new(Default::default()); }
    if SEEN.with(|s| s.borrow_mut().insert(msg.to_string())) { crate::warn!("{msg}"); }
}

/// The pre-shader_table mapping onto the DEV shaders 0/1/3 (untranslated shaders).
pub fn material_dev(name: &str, p: &MaterialProps) -> Material {
    let fl =|n: &str| p.floats.iter().find(|(k, _)| k == n).map(|(_, v)| *v);
    let col = |n: &str| p.colors.iter().find(|(k, _)| k == n).map(|(_, v)| *v);
    let sh = p.shader.as_str();
    let lsh = sh.to_ascii_lowercase();
    let host_shader = if lsh.starts_with("skybox/") {
        shader::SKY
    } else if lsh.contains("unlit") || lsh.contains("particles/") || lsh.starts_with("sprites/") || lsh.starts_with("ui/") || lsh.contains("textmeshpro") {
        shader::UNLIT_COLOR
    } else {
        shader::LIT
    };
    let mut m = Material { name: name.to_string(), shader: host_shader, slots: MAT_SLOTS, tex_slots: MAT_TEX_SLOTS, ..Default::default() };
    m.params[0] = col("_Color").or(col("_TintColor")).or(col("_BaseColor")).or(col("_FaceColor")).unwrap_or(Vec4::ONE).to_array();
    if let Some((_, _, sc, of)) = p.textures.iter().find(|t| t.0 == "_MainTex") {
        m.params[1] = [sc.x, sc.y, of.x, of.y];
    } else {
        m.params[1] = [1.0, 1.0, 0.0, 0.0];
    }
    m.params[2] = col("_EmissionColor").unwrap_or(Vec4::ZERO).to_array();
    for (k, slot) in [("_Glossiness", 3usize), ("_Metallic", 4), ("_Cutoff", 5), ("_BumpScale", 6)] {
        if let Some(v) = fl(k) { m.params[slot][0] = v; }
    }
    for (k, t, _, _) in &p.textures {
        if let Some((_, slot)) = MAT_TEX_SLOTS.iter().find(|(n, _)| n == k) {
            if let Some(t) = t { m.textures[*slot as usize] = Some(t.tex.clone()); }
        }
    }
    // Blend state from the Standard shader's _Mode / _SrcBlend / _DstBlend, or the shader name.
    let mode = fl("_Mode").unwrap_or(0.0) as i32;
    let (src, dst) = (fl("_SrcBlend"), fl("_DstBlend"));
    m.blend = match (src.map(|x| x as i32), dst.map(|x| x as i32)) {
        (Some(1), Some(1)) | (Some(5), Some(1)) | (Some(4), Some(1)) => Blend::Add,
        (Some(5), Some(10)) | (Some(1), Some(10)) => Blend::Alpha,
        _ if mode >= 2 => Blend::Alpha,
        _ if lsh.contains("additive") => Blend::Add,
        _ if lsh.contains("alpha blended") || lsh.contains("transparent") => Blend::Alpha,
        _ => Blend::Opaque,
    };
    if let Some(z) = fl("_ZWrite") { m.depth_write = z != 0.0; } else if m.blend != Blend::Opaque { m.depth_write = false; }
    if let Some(c) = fl("_Cull").or(fl("_CullMode")) { m.cull = c as u32; }
    m.render_queue = if p.render_queue >= 0 { p.render_queue } else if m.blend != Blend::Opaque { 3000 } else { 2000 };
    m
}

/// Unity's Default-Material (white Standard) for renderers with a missing material.
pub fn default_material() -> Gc<Material> {
    thread_local! { static D: Gc<Material> = Gc::new({
        let mut m = match super::shader_table::by_id(super::shader_table::STANDARD) { Some(d) => super::shader_table::material(d), None => Material::default() };
        m.name = "Default-Material".into();
        m
    }); }
    D.with(|d| d.clone())
}

pub fn sprite(r: ObjRef) -> Option<Rc<Sprite>> {
    if let Some(s) = store(|s| s.sprites.get(&r).cloned()) { return Some(s); }
    let sp = match entry_kind(r.entry) {
        KIND_TEXTURE => {
            let t = texture_asset(r.entry)?;
            Sprite { name: String::new(), rect: Vec4::new(0.0, 0.0, t.orig_width as f32, t.orig_height as f32), texture: Some(t), pivot: Vec2::splat(0.5), border: Vec4::ZERO, pixels_per_unit: 100.0 }
        }
        KIND_OBJECTS => {
            let (f, i) = object(r)?;
            let v = &f.objs[i as usize].value;
            let rc = v.get("m_Rect");
            Sprite {
                name: v.get("m_Name").str(),
                texture: v.get("m_RD").get("texture").obj_ref().and_then(|t| texture_asset(t.entry)),
                rect: Vec4::new(rc.get("x").f32(), rc.get("y").f32(), rc.get("width").f32(), rc.get("height").f32()),
                pivot: v.get("m_Pivot").vec2(),
                border: v.get("m_Border").vec4(),
                pixels_per_unit: v.get("m_PixelsToUnits").f32(),
            }
        }
        _ => return None,
    };
    let s = Rc::new(sp);
    store(|st| st.sprites.insert(r, s.clone()));
    Some(s)
}

// ---------------------------------------------------------------- load context

/// Resolves a GameObject/component reference into another pack file (the game's prefab-asset loader).
pub type ExternalGoResolver = fn(&Value, &LoadCtx) -> Option<Gc<GameObject>>;
thread_local! {
    static EXT_GO: core::cell::Cell<Option<ExternalGoResolver>> = const { core::cell::Cell::new(None) };
}
/// Set by each game at boot (its unity_compat::ld_go), for engine components with cross-file references
/// (ParticleSystem collision planes).
pub fn set_external_go_resolver(f: ExternalGoResolver) { EXT_GO.with(|e| e.set(Some(f))) }

/// What a factory's `load` gets besides its own fields: the objects of the file being loaded, to resolve
/// references (to objects of the same file: the new instances; to other files: assets).
pub struct LoadCtx {
    pub file: Rc<ObjFile>,
    pub gos: Vec<Option<Gc<GameObject>>>,
    pub comps: Vec<Option<CompSlot>>,
    /// GameObject doc index of each object (for components and transforms).
    pub owner: Vec<Option<u32>>,
}

impl LoadCtx {
    fn local(&self, v: &Value) -> Option<u32> {
        let r = v.obj_ref()?;
        if r.entry == self.file.entry { Some(r.obj) } else { None }
    }
    /// A reference to a GameObject, or to a component/Transform (its GameObject).
    pub fn game_object(&self, v: &Value) -> Option<Gc<GameObject>> {
        let i = self.local(v)? as usize;
        if let Some(Some(g)) = self.gos.get(i) { return Some(g.clone()); }
        let o = (*self.owner.get(i)?)? as usize;
        self.gos.get(o)?.clone()
    }
    pub fn transform(&self, v: &Value) -> Option<Gc<Transform>> { self.game_object(v).map(|g| g.transform.clone()) }
    /// A Transform reference in this file or in another prefab asset (through the game's resolver, see
    /// set_external_go_resolver; Unity keeps referenced prefab assets loaded as objects).
    pub fn transform_any(&self, v: &Value) -> Option<Gc<Transform>> {
        if let Some(t) = self.transform(v) { return Some(t); }
        let f = EXT_GO.with(|e| e.get())?;
        f(v, self).map(|g| g.transform.clone())
    }
    /// A component reference as the slot (any type).
    pub fn slot(&self, v: &Value) -> Option<CompSlot> { self.comps.get(self.local(v)? as usize)?.clone() }
    pub fn component<T: Component>(&self, v: &Value) -> Option<Gc<T>> { self.slot(v).and_then(|s| Gc::<T>::from_any(&s.any)) }
    pub fn mesh(&self, v: &Value) -> Option<Rc<MeshAsset>> { mesh_asset(v.obj_ref()?.entry) }
    pub fn material(&self, v: &Value) -> Option<Gc<Material>> { material(v.obj_ref()?) }
    pub fn materials(&self, v: &Value) -> Vec<Gc<Material>> {
        v.seq().iter().map(|m| self.material(m).unwrap_or_else(default_material)).collect()
    }
    pub fn texture(&self, v: &Value) -> Option<Rc<TextureAsset>> { texture_asset(v.obj_ref()?.entry) }
    pub fn audio_clip(&self, v: &Value) -> Option<Rc<AudioClip>> { audio_clip(v.obj_ref()?.entry) }
    pub fn sprite(&self, v: &Value) -> Option<Rc<Sprite>> { sprite(v.obj_ref()?) }
    /// The engine objects the components hold (render::Mesh, Texture, audio::AudioClip, ui::Sprite...).
    pub fn render_mesh(&self, v: &Value) -> Option<Gc<Mesh>> { self.mesh(v).map(|m| m.mesh.clone()) }
    pub fn tex(&self, v: &Value) -> Option<Gc<Texture>> { self.texture(v).map(|t| t.tex.clone()) }
    pub fn clip(&self, v: &Value) -> Option<Gc<super::audio::AudioClip>> { engine_clip(v.obj_ref()?.entry) }
    pub fn ui_sprite(&self, v: &Value) -> Option<Gc<super::ui::Sprite>> { ui_sprite(v.obj_ref()?) }
    pub fn physic_material(&self, v: &Value) -> Option<Gc<super::physics::PhysicMaterial>> { physic_material(v.obj_ref()?) }
    pub fn font(&self, v: &Value) -> Option<Gc<super::ui::font::FontAsset>> { font(v.obj_ref()?) }
    /// A reference to a GameObject in this file, weakly (UI widgets hold their graphics that way).
    pub fn weak_go(&self, v: &Value) -> Option<super::gc::WeakGc<GameObject>> { self.game_object(v).map(|g| g.downgrade()) }
    /// A reference into another file (a prefab, a ScriptableObject...), unresolved.
    pub fn asset(&self, v: &Value) -> Option<ObjRef> { v.obj_ref() }
    /// A reference to a prefab (its root GameObject or a component in it), for `instantiate`.
    pub fn prefab(&self, v: &Value) -> Option<Prefab> {
        let r = v.obj_ref()?;
        if r.entry == self.file.entry || entry_kind(r.entry) != KIND_OBJECTS { return None; }
        Some(Prefab(r))
    }
    pub fn obj(&self, i: u32) -> &Obj { &self.file.objs[i as usize] }
}

// ---------------------------------------------------------------- factories / script registry

/// Creates an empty component and later fills it from its serialized fields.
#[derive(Clone, Copy)]
pub struct Factory {
    pub create: fn() -> CompSlot,
    pub load: fn(&CompSlot, &Value, &LoadCtx),
}

/// Implemented by ported scripts (and the built-in data components): read the serialized fields.
pub trait LoadFields: Component + Sized {
    fn load_fields(self: &Gc<Self>, f: &Value, cx: &LoadCtx);
}

fn create_default<T: Component + Default>() -> CompSlot { CompSlot::of(&Gc::new(T::default())) }
fn load_typed<T: LoadFields>(s: &CompSlot, f: &Value, cx: &LoadCtx) {
    if let Some(g) = Gc::<T>::from_any(&s.any) { g.load_fields(f, cx); }
}

/// Registers a ported MonoBehaviour under its C# class name ("Doll", "TMPro.TextMeshProUGUI").
pub fn register_script<T: LoadFields + Default>(class: &str) {
    let f = Factory { create: create_default::<T>, load: load_typed::<T> };
    store(|s| s.scripts.insert(class.to_string(), f));
}

/// Registers the type created for a built-in Unity class id (54 Rigidbody, 153 ConfigurableJoint...),
/// replacing the default data struct (engine pieces such as physics do this).
pub fn register_builtin<T: LoadFields + Default>(class_id: u32) {
    let f = Factory { create: create_default::<T>, load: load_typed::<T> };
    store(|s| s.builtins.insert(class_id, f));
}

pub fn register_factory_script(class: &str, f: Factory) { store(|s| s.scripts.insert(class.to_string(), f)); }

/// The registered factory for a script class name (full or namespace-less name, then Unity's own
/// MonoBehaviours the engine implements).
pub fn script_factory(class: &str) -> Option<Factory> {
    ensure_defaults();
    store(|s| {
        if let Some(f) = s.scripts.get(class) { return Some(*f); }
        let short = class.rsplit('.').next().unwrap_or(class);
        s.scripts.get(short).or_else(|| s.engine_scripts.get(class)).copied()
    })
}

/// `go.AddComponent(Type.GetType(name))`: a script by class name with its C# defaults (Awake / OnEnable
/// now when the object is active). None when no such class is registered (Type.GetType == null).
pub fn add_component_by_name(go: &Gc<GameObject>, class: &str) -> Option<CompSlot> {
    let f = script_factory(class)?;
    let slot = (f.create)();
    scene::attach_loaded(go, &slot);
    scene::register_loaded(&slot);
    Some(slot)
}
pub fn register_factory_builtin(class_id: u32, f: Factory) { store(|s| s.builtins.insert(class_id, f)); }

/// The factory (create + load) the loader uses for a built-in class id, for engine code that builds
/// components the same way (tests, Instantiate fallbacks).
pub fn builtin_factory(class_id: u32) -> Option<Factory> {
    ensure_defaults();
    store(|s| s.builtins.get(&class_id).copied())
}

fn ensure_defaults() {
    if store(|s| std::mem::replace(&mut s.defaults_done, true)) { return; }
    let defaults = builtin::default_factories();
    let scripts = builtin::engine_script_factories();
    store(|s| {
        for (id, f) in defaults { s.builtins.entry(id).or_insert(f); }
        for (n, f) in scripts { s.engine_scripts.entry(n.to_string()).or_insert(f); }
    });
}

/// Instantiate: the copy of a loaded component answers `serialized_fields` like its source.
pub fn copy_origin(src: &CompSlot, dst: &CompSlot) {
    let Some((file, obj)) = serialized_fields(src) else { return };
    let key = Rc::as_ptr(&dst.any) as *const u8 as usize;
    store(|s| s.origins.insert(key, Origin { any: Rc::downgrade(&dst.any), file, obj }));
}

fn factory_for(o: &Obj) -> Factory {
    ensure_defaults();
    store(|s| {
        if o.class_id == 114 {
            if let Some(n) = &o.script {
                if let Some(f) = s.scripts.get(&**n) { return *f; }
                // Also try without the namespace.
                if let Some(short) = n.rsplit('.').next() {
                    if let Some(f) = s.scripts.get(short) { return *f; }
                }
                if let Some(f) = s.engine_scripts.get(&**n) { return *f; }
            }
            return Factory { create: create_default::<ScriptPlaceholder>, load: load_typed::<ScriptPlaceholder> };
        }
        s.builtins.get(&(o.class_id as u32)).copied().unwrap_or(Factory { create: create_default::<builtin::BuiltinComponent>, load: load_typed::<builtin::BuiltinComponent> })
    })
}

/// A MonoBehaviour whose script is not ported (or registered) yet: keeps its class name and fields.
#[derive(Default)]
pub struct ScriptPlaceholder {
    pub base: Base,
    pub class_name: String,
    pub source: Option<(Rc<ObjFile>, u32)>,
}

impl ScriptPlaceholder {
    pub fn fields(&self) -> &Value { self.source.as_ref().map(|(f, i)| &f.objs[*i as usize].value).unwrap_or_else(|| null()) }
}

impl Component for ScriptPlaceholder {
    crate::component_base!(ScriptPlaceholder, 0);
    fn clone_box(&self) -> Option<Box<dyn Component>> {
        Some(Box::new(ScriptPlaceholder { base: Base { enabled: self.base.enabled, ..Base::default() }, class_name: self.class_name.clone(), source: self.source.clone() }))
    }
}

impl LoadFields for ScriptPlaceholder {
    fn load_fields(self: &Gc<Self>, _f: &Value, _cx: &LoadCtx) {
        // Filled by the loader (needs the obj index).
    }
}

/// The serialized fields a loaded component was made from (every built-in or script component made by
/// the loader keeps this, so engine pieces can read fields their struct does not have yet).
pub fn serialized_fields(c: &CompSlot) -> Option<(Rc<ObjFile>, u32)> {
    let key = Rc::as_ptr(&c.any) as *const u8 as usize;
    store(|s| {
        let o = s.origins.get(&key)?;
        let a = o.any.upgrade()?;
        if !Rc::ptr_eq(&a, &c.any) { return None; }
        Some((o.file.clone(), o.obj))
    })
}

// ---------------------------------------------------------------- instantiation

/// A prefab asset reference (Unity: a GameObject/component field pointing into a .prefab).
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct Prefab(pub ObjRef);

/// The result of loading a file: every object it made, by doc index.
pub struct Loaded {
    pub cx: LoadCtx,
    pub roots: Vec<Gc<GameObject>>,
}

impl Loaded {
    pub fn go(&self, obj: u32) -> Option<Gc<GameObject>> { self.cx.gos.get(obj as usize).cloned().flatten() }
    pub fn slot(&self, obj: u32) -> Option<CompSlot> { self.cx.comps.get(obj as usize).cloned().flatten() }
}

fn is_transform(c: u16) -> bool { c == 4 || c == 224 }

thread_local! {
    static CTX_STACK: RefCell<Vec<*const LoadCtx>> = const { RefCell::new(Vec::new()) };
}

/// The LoadCtx of the file whose fields are being loaded right now (None outside loading).
pub fn with_current_ctx<R>(f: impl FnOnce(&LoadCtx) -> R) -> Option<R> {
    let p = CTX_STACK.with(|c| c.borrow().last().copied())?;
    // SAFETY: pushed by load_file for the duration of its field loop, popped before the LoadCtx moves.
    Some(f(unsafe { &*p }))
}

/// Creates every GameObject/component of an objects file. `pre_awake` runs after everything is built and
/// loaded but before Awake (Instantiate sets the root position there).
pub fn load_file(entry: u32, scene_id: u32, pre_awake: impl FnOnce(&Loaded)) -> Option<Loaded> {
    load_file_ordered(entry, scene_id, false, pre_awake)
}

/// `load_file` with the Awake order of a scene load (`scene_order`: file order) or of Instantiate
/// (hierarchy order); see step 5.
pub fn load_file_ordered(entry: u32, scene_id: u32, scene_order: bool, pre_awake: impl FnOnce(&Loaded)) -> Option<Loaded> {
    let file = objects(entry)?;
    let n = file.objs.len();
    let mut cx = LoadCtx { file: file.clone(), gos: vec![None; n], comps: vec![None; n], owner: vec![None; n] };
    // Index by fileID is not needed: refs are already doc indices.
    // 1. GameObjects
    let w = scene::world();
    let prev_scene = w.active_scene;
    w.clone().active_scene = scene_id;
    for (i, o) in file.objs.iter().enumerate() {
        if o.class_id != 1 { continue; }
        let v = &o.value;
        let go = GameObject::new(&v.get("m_Name").str());
        {
            let g = go.m();
            let tag = v.get("m_TagString").str();
            g.tag = if tag.is_empty() { "Untagged".into() } else { tag };
            g.layer = v.get("m_Layer").i32();
            g.active_self = v.get("m_IsActive").bool();
            g.scene = scene_id;
        }
        for c in v.get("m_Component").seq() {
            if let Some(r) = component_ref(c) {
                if r.entry == entry && (r.obj as usize) < n { cx.owner[r.obj as usize] = Some(i as u32); }
            }
        }
        cx.gos[i] = Some(go);
    }
    w.clone().active_scene = prev_scene;
    // 2. Transforms
    for (i, o) in file.objs.iter().enumerate() {
        if !is_transform(o.class_id) { continue; }
        let Some(go) = cx.game_object(&Value::Ref(ObjRef { entry, obj: i as u32 })) else { continue };
        let v = &o.value;
        let t = go.transform.m();
        t.local_position = v.get("m_LocalPosition").vec3();
        t.local_rotation = v.get("m_LocalRotation").quat();
        t.local_scale = v.get("m_LocalScale").vec3();
        if o.class_id == 224 {
            t.rect = Some(Box::new(super::ui::RectData {
                anchor_min: v.get("m_AnchorMin").vec2(),
                anchor_max: v.get("m_AnchorMax").vec2(),
                anchored_position: v.get("m_AnchoredPosition").vec2(),
                size_delta: v.get("m_SizeDelta").vec2(),
                pivot: v.get("m_Pivot").vec2(),
            }));
        }
    }
    for (i, o) in file.objs.iter().enumerate() {
        if !is_transform(o.class_id) { continue; }
        let Some(pgo) = cx.game_object(&Value::Ref(ObjRef { entry, obj: i as u32 })) else { continue };
        let pt = pgo.transform.clone();
        for c in o.value.get("m_Children").seq() {
            if let Some(cg) = cx.game_object(c) {
                let ct = cg.transform.clone();
                ct.m().parent = Some(pt.downgrade());
                pt.m().children.push(ct);
            }
        }
    }
    // RectTransforms: m_AnchoredPosition is Unity's truth (the exported m_LocalPosition of UI objects can be
    // stale, e.g. EpilepsyWarning's texts are saved at 0,0,0 with anchoredPosition y 68 / 40); derive the
    // local positions from it, top-down from each UI root, before anything absorbs them back.
    for g in cx.gos.iter().flatten() {
        let t = g.transform.clone();
        if t.rect.is_some() && t.parent().map(|p| p.rect.is_none()).unwrap_or(true) {
            super::ui::rect::sync_tree(&t);
        }
    }
    // 3. Components: create + attach (in m_Component order).
    let mut made: Vec<(u32, CompSlot)> = Vec::new();
    for (gi, o) in file.objs.iter().enumerate() {
        if o.class_id != 1 { continue; }
        let go = cx.gos[gi].clone().unwrap();
        for c in o.value.get("m_Component").seq() {
            let Some(r) = component_ref(c) else { continue };
            if r.entry != entry || r.obj as usize >= n { continue; }
            let co = &file.objs[r.obj as usize];
            if is_transform(co.class_id) { continue; }
            let f = factory_for(co);
            let slot = (f.create)();
            scene::attach_loaded(&go, &slot);
            cx.comps[r.obj as usize] = Some(slot.clone());
            made.push((r.obj, slot));
        }
    }
    // 4. Fields (the LoadCtx is reachable through `with_current_ctx` meanwhile, for field loaders that only
    // get the Value, such as the generated UnityEvent fields).
    CTX_STACK.with(|c| c.borrow_mut().push(&cx as *const LoadCtx));
    struct Pop;
    impl Drop for Pop {
        fn drop(&mut self) { CTX_STACK.with(|c| { c.borrow_mut().pop(); }); }
    }
    let pop = Pop;
    for (oi, slot) in &made {
        let o = &file.objs[*oi as usize];
        let key = Rc::as_ptr(&slot.any) as *const u8 as usize;
        store(|s| s.origins.insert(key, Origin { any: Rc::downgrade(&slot.any), file: file.clone(), obj: *oi }));
        if let Some(p) = Gc::<ScriptPlaceholder>::from_any(&slot.any) {
            let pm = p.m();
            pm.class_name = o.script.as_deref().unwrap_or("").to_string();
            pm.source = Some((file.clone(), *oi));
        }
        let f = factory_for(o);
        (f.load)(slot, &o.value, &cx);
        if o.value.has("m_Enabled") {
            let mut c = slot.c.clone();
            c.base_mut().enabled = o.value.get("m_Enabled").bool();
        }
    }
    drop(pop);
    let mut roots = Vec::new();
    for g in cx.gos.iter().flatten() {
        if g.transform.parent().is_none() { roots.push(g.clone()); }
    }
    let loaded = Loaded { cx, roots };
    pre_awake(&loaded);
    // 5. Awake / OnEnable (each component's OnEnable right after its own Awake; inactive ones wait for
    // their activation). Order:
    // - scene load: the components' order in the scene file (= their fileID order). Evidence: the PC game's
    //   Player.log (LocalLow\Fishlicka\Juice Galaxy) for Title Screen logs Systems.Start's NRE before
    //   Init.Start and Atlas.Awake ("ItemSystem Awake") after Init.Awake, while Init.Awake already reads
    //   Atlas.self (set by Systems.Awake): component fileIDs Systems 701 < Init 702 < Atlas 756, although
    //   in the hierarchy Init comes before Systems/Atlas. So Unity follows the file, not the hierarchy.
    // - Instantiate: the copy's hierarchy, depth first (root first, components in m_Component order),
    //   like instantiate_live.
    if scene_order {
        made.sort_by_key(|(oi, _)| *oi);
    } else {
        let mut by_go: HashMap<usize, Vec<CompSlot>> = HashMap::new();
        for (_, s) in &made { by_go.entry(s.c.base().game_object().addr()).or_default().push(s.clone()); }
        let mut ordered = Vec::with_capacity(made.len());
        fn walk(t: &Gc<Transform>, by_go: &HashMap<usize, Vec<CompSlot>>, out: &mut Vec<CompSlot>) {
            let go = t.game_object();
            if let Some(v) = by_go.get(&go.addr()) { out.extend(v.iter().cloned()); }
            for c in t.children.clone() { walk(&c, by_go, out); }
        }
        for r in &loaded.roots { walk(&r.transform, &by_go, &mut ordered); }
        // Anything not reached (a stray object without a parent chain to a root) keeps file order.
        for (_, s) in &made { if !ordered.iter().any(|o| Gc::ptr_eq(&o.c, &s.c)) { ordered.push(s.clone()); } }
        made = ordered.into_iter().map(|s| (0, s)).collect();
    }
    for (_, slot) in &made { scene::register_loaded(slot); }
    scene::world().roots_dirty = true;
    Some(loaded)
}

/// `Object.Instantiate(prefab)`: a copy of the prefab's hierarchy in the active scene, Awake run.
/// Returns the root GameObject ("<name>(Clone)") and the instance of the referenced object (the
/// component the field pointed at, when it was a component).
pub fn instantiate_ex(p: Prefab, pos_rot: Option<(Vec3, Quat)>, parent: Option<&Gc<Transform>>) -> Option<(Gc<GameObject>, Loaded)> {
    let sid = scene::world().active_scene;
    let mut root_out = None;
    let loaded = load_file(p.0.entry, sid, |l| {
        // The prefab root: the GameObject whose Transform has no parent (Unity prefabs have one root).
        let root = l.roots.first().cloned();
        if let Some(r) = &root {
            r.m().name.push_str("(Clone)");
            if let Some(par) = parent { scene::set_parent(&r.transform, Some(par), false); }
            if let Some((pos, rot)) = pos_rot {
                let t = r.transform.m();
                t.set_position(pos);
                t.set_rotation(rot);
            }
        }
        root_out = root;
    })?;
    Some((root_out?, loaded))
}

pub fn instantiate(p: Prefab) -> Option<Gc<GameObject>> { instantiate_ex(p, None, None).map(|x| x.0) }
pub fn instantiate_at(p: Prefab, pos: Vec3, rot: Quat, parent: Option<&Gc<Transform>>) -> Option<Gc<GameObject>> {
    instantiate_ex(p, Some((pos, rot)), parent).map(|x| x.0)
}
/// Instantiate and return the copy of the referenced component as T (`Instantiate<T>(prefabComponent)`).
pub fn instantiate_component<T: Component>(p: Prefab) -> Option<Gc<T>> {
    let (_, l) = instantiate_ex(p, None, None)?;
    let s = l.slot(p.0.obj)?;
    Gc::<T>::from_any(&s.any)
}

/// A prefab by asset name ("Anvil") or path ("Assets/GameObject/Anvil.prefab").
pub fn find_prefab(name: &str) -> Option<Prefab> {
    let e = with_pack(|p| {
        p.find_path(name).or_else(|| p.entries.iter().position(|e| e.kind == KIND_OBJECTS && e.path.ends_with(".prefab") && e.name == name).map(|i| i as u32))
    })??;
    // Root GameObject doc.
    let f = objects(e)?;
    let mut root = None;
    for (i, o) in f.objs.iter().enumerate() {
        if is_transform(o.class_id) && o.value.get("m_Father").is_null() {
            root = o.value.get("m_GameObject").obj_ref().map(|r| r.obj);
            let _ = i;
            break;
        }
    }
    Some(Prefab(ObjRef { entry: e, obj: root.unwrap_or(0) }))
}

// ---------------------------------------------------------------- scenes

/// RenderSettings of the active scene (fog, ambient, skybox).
#[derive(Clone, Debug, Default)]
pub struct SceneSettings {
    pub fog: bool,
    pub fog_color: Vec4,
    /// 1 Linear, 2 Exponential, 3 ExponentialSquared
    pub fog_mode: i32,
    pub fog_density: f32,
    pub fog_start: f32,
    pub fog_end: f32,
    /// 0 Skybox, 1 Trilight, 3 Flat
    pub ambient_mode: i32,
    pub ambient_sky: Vec4,
    pub ambient_equator: Vec4,
    pub ambient_ground: Vec4,
    pub ambient_intensity: f32,
    pub skybox: Option<ObjRef>,
    pub sun: Option<ObjRef>,
    pub reflection_intensity: f32,
}

pub fn scene_settings() -> SceneSettings { store(|s| s.settings.clone()) }
/// Replaces the active scene's RenderSettings and re-applies fog / ambient to the shader globals
/// (render_settings.rs setters).
pub fn set_scene_settings(st: SceneSettings) {
    let mut g = render::globals();
    apply_fog_ambient(&st, &mut g);
    render::set_globals(g);
    store(|s| s.settings = st);
}

fn apply_fog_ambient(st: &SceneSettings, g: &mut render::Globals) {
    // g.fog (the Sky Fog effect's _LinDistMin/_LinDistRange/_Density/_ExpDistOffset) is NOT RenderSettings:
    // the game's LightingSystem sets those material values from its LightConfig (UpdateSkyMaterial / SetLighting),
    // whatever RenderSettings.fog / fogMode are. Writing RenderSettings fog here zeroed the Sky Fog density in
    // linear-fog scenes (JG_Overworld) and reset its distances whenever a script touched RenderSettings.
    g.ambient = (st.ambient_sky * st.ambient_intensity.max(0.0)).truncate().extend(1.0);
    // Unity's built-in fog (UNITY_APPLY_FOG in every shader with fog variants): the scene's fog switch picks
    // the FOG_LINEAR / FOG_EXP / FOG_EXP2 variant, unity_FogColor / unity_FogParams follow RenderSettings.
    g.unity_fog_mode = if st.fog && (1..=3).contains(&st.fog_mode) { st.fog_mode as f32 } else { 0.0 };
    g.unity_fog_params = render::unity_fog_params(st.fog_density, st.fog_start, st.fog_end);
    g.fog_color = st.fog_color;
    // The ambient probe (unity_SH*) the lit shaders read is Unity's projection of the ambient source: Trilight
    // = the sky/equator/ground gradient, Flat = one colour. (Skybox mode bakes the skybox into the probe; no
    // scene the game lights with ambient uses it, the probe is left as it is.)
    match st.ambient_mode {
        1 => g.sh = render::ambient_sh_trilight(st.ambient_sky.truncate(), st.ambient_equator.truncate(), st.ambient_ground.truncate()),
        3 => { let c = st.ambient_sky.truncate(); g.sh = render::ambient_sh_trilight(c, c, c); }
        _ => {}
    }
}

/// Scene entry by name ("Title Screen"), path, or build index ("#2").
pub fn find_scene(name: &str) -> Option<u32> {
    with_pack(|p| {
        if let Some(i) = name.strip_prefix('#').and_then(|n| n.parse::<usize>().ok()) { return p.scenes.get(i).copied(); }
        p.find_path(name).or_else(|| p.entries.iter().position(|e| e.kind == KIND_OBJECTS && e.path.ends_with(".unity") && e.name == name).map(|i| i as u32))
    })?
}

pub fn scene_count_in_build() -> usize { with_pack(|p| p.scenes.len()).unwrap_or(0) }

/// `SceneManager.LoadScene(name)`: done at the end of the frame (call `process_pending` from the loop),
/// like Unity. `additive` keeps the current scenes.
pub fn load_scene(name: &str, additive: bool) { store(|s| s.pending_scene = Some((name.to_string(), additive))); }

/// Runs a queued `load_scene` and advances the async scene operations. Called once per frame after the
/// deferred destroys (Unity integrates scene loads between frames).
pub fn process_pending() {
    if let Some((n, add)) = store(|s| s.pending_scene.take()) {
        if load_scene_now(&n, add).is_none() { crate::error!("LoadScene: no scene '{n}'"); }
    }
    process_async();
}

// ---------------------------------------------------------------- SceneManager (scenes, async)

/// `UnityEngine.SceneManagement.Scene`: a handle to a loaded scene (0 = invalid, as Unity's default
/// struct / GetSceneByName of a scene that is not loaded).
#[derive(Clone, Copy, PartialEq, Eq, Debug, Default, Hash)]
pub struct Scene {
    pub handle: u32,
}

impl Scene {
    pub fn is_valid(&self) -> bool { self.handle != 0 && store(|s| s.loaded_scenes.iter().any(|l| l.0 == self.handle)) }
    pub fn is_loaded(&self) -> bool { self.is_valid() }
    pub fn name(&self) -> String {
        if self.handle == 0 { return String::new(); }
        store(|s| s.loaded_scenes.iter().find(|l| l.0 == self.handle).map(|l| l.1.clone())).unwrap_or_default()
    }
    /// Build index (position in the pack's scene list), -1 when unknown.
    pub fn build_index(&self) -> i32 {
        let e = store(|s| s.loaded_scenes.iter().find(|l| l.0 == self.handle).map(|l| l.2));
        e.and_then(|e| with_pack(|p| p.scenes.iter().position(|x| *x == e).map(|i| i as i32)).flatten()).unwrap_or(-1)
    }
    pub fn root_count(&self) -> usize { scene::root_objects(self.handle).len() }
    pub fn get_root_game_objects(&self) -> Vec<Gc<GameObject>> { scene::root_objects(self.handle) }
}

/// `SceneManager.GetActiveScene()`.
pub fn get_active_scene() -> Scene { Scene { handle: scene::world().active_scene } }
/// `SceneManager.GetSceneByName(name)` (a loaded scene; invalid when none has that name).
pub fn get_scene_by_name(name: &str) -> Scene {
    let h = store(|s| s.loaded_scenes.iter().find(|l| l.1 == name).map(|l| l.0)).unwrap_or(0);
    Scene { handle: h }
}
/// `SceneManager.sceneCount`.
pub fn scene_count() -> usize { store(|s| s.loaded_scenes.len()) }
/// `SceneManager.SetActiveScene(scene)`: false (Unity logs an error) when the scene is not loaded.
pub fn set_active_scene(sc: Scene) -> bool {
    if !sc.is_valid() { crate::warn!("SetActiveScene: scene {} is not loaded", sc.handle); return false; }
    let name = sc.name();
    let w = scene::world();
    let wm = w.m();
    wm.active_scene = sc.handle;
    wm.active_scene_name = name;
    true
}

/// What an `AsyncOperation` does.
enum AsyncKind {
    Load { name: String, entry: u32, additive: bool },
    Unload { handle: u32 },
}

pub struct AsyncOp {
    kind: AsyncKind,
    progress: f32,
    allow_scene_activation: bool,
    done: bool,
    /// Frames this op has been waiting (a load reads its file in the first one).
    frames: u32,
    /// The scene a finished load made.
    scene: u32,
}

/// `UnityEngine.AsyncOperation` for scene loads/unloads. Like Unity: a load reports progress up to 0.9
/// while it reads its data; it stays at 0.9 while `allow_scene_activation` is false; once allowed, the
/// scene is activated (objects made, Awake/OnEnable) between frames, then `progress` = 1 and `is_done`.
/// Operations run in order: a load held at 0.9 holds the ones queued after it.
#[derive(Clone)]
pub struct AsyncOperation(Rc<RefCell<AsyncOp>>);

impl AsyncOperation {
    pub fn progress(&self) -> f32 { self.0.borrow().progress }
    pub fn is_done(&self) -> bool { self.0.borrow().done }
    pub fn allow_scene_activation(&self) -> bool { self.0.borrow().allow_scene_activation }
    pub fn set_allow_scene_activation(&self, v: bool) { self.0.borrow_mut().allow_scene_activation = v; }
    /// The scene a finished load made (invalid before that).
    pub fn scene(&self) -> Scene { Scene { handle: self.0.borrow().scene } }
}

/// `SceneManager.LoadSceneAsync(name, mode)`. None (Unity: null, error logged) when there is no such scene.
pub fn load_scene_async(name: &str, additive: bool) -> Option<AsyncOperation> {
    let Some(entry) = find_scene(name) else {
        crate::error!("LoadSceneAsync: no scene '{name}' in the build");
        return None;
    };
    let op = Rc::new(RefCell::new(AsyncOp {
        kind: AsyncKind::Load { name: name.to_string(), entry, additive },
        progress: 0.0,
        allow_scene_activation: true,
        done: false,
        frames: 0,
        scene: 0,
    }));
    let n = store(|s| { s.async_ops.push(op.clone()); s.async_ops.len() });
    crate::info!("LoadSceneAsync '{name}' queued ({n} scene operation(s) pending)");
    Some(AsyncOperation(op))
}

/// Scene operations still queued (diagnostics): (kind and scene, progress, allowSceneActivation, frames).
pub fn async_ops_state() -> Vec<String> {
    store(|s| {
        s.async_ops
            .iter()
            .map(|o| {
                let o = o.borrow();
                let what = match &o.kind {
                    AsyncKind::Load { name, .. } => format!("load '{name}'"),
                    AsyncKind::Unload { handle } => format!("unload #{handle}"),
                };
                format!("{what} progress {} allow {} frames {}", o.progress, o.allow_scene_activation, o.frames)
            })
            .collect()
    })
}

/// `SceneManager.UnloadSceneAsync(scene)`. None (Unity: ArgumentException / null) for a scene that is not
/// loaded or the only loaded scene.
pub fn unload_scene_async(sc: Scene) -> Option<AsyncOperation> {
    if !sc.is_valid() {
        crate::warn!("UnloadSceneAsync: scene {} is not loaded", sc.handle);
        return None;
    }
    if scene_count() <= 1 {
        crate::warn!("UnloadSceneAsync: cannot unload the last loaded scene");
        return None;
    }
    let op = Rc::new(RefCell::new(AsyncOp {
        kind: AsyncKind::Unload { handle: sc.handle },
        progress: 0.0,
        allow_scene_activation: true,
        done: false,
        frames: 0,
        scene: sc.handle,
    }));
    store(|s| s.async_ops.push(op.clone()));
    Some(AsyncOperation(op))
}

/// Destroys every object of a loaded scene (`SceneManager.UnloadScene`); the active scene moves to the
/// first other loaded scene.
pub fn unload_scene_now(handle: u32) {
    for g in scene::world().objects.clone() {
        if g.scene == handle && g.transform.parent().is_none() { scene::destroy_now(&g); }
    }
    scene::flush_destroyed();
    store(|s| {
        s.loaded_scenes.retain(|l| l.0 != handle);
        s.origins.retain(|_, o| o.any.strong_count() > 0);
    });
    if scene::world().active_scene == handle {
        let next = store(|s| s.loaded_scenes.first().map(|l| (l.0, l.1.clone())));
        let w = scene::world();
        let wm = w.m();
        match next {
            Some((h, n)) => { wm.active_scene = h; wm.active_scene_name = n; }
            None => { wm.active_scene = 0; wm.active_scene_name.clear(); }
        }
    }
}

/// One step of the queued async operations (end of frame).
fn process_async() {
    loop {
        let Some(op) = store(|s| s.async_ops.first().cloned()) else { return };
        // Never hold the RefCell while scene code runs (Awake etc. may start new operations).
        let (load, unload) = {
            let o = op.borrow();
            match &o.kind {
                AsyncKind::Load { name, entry, additive } => (Some((name.clone(), *entry, *additive)), None),
                AsyncKind::Unload { handle } => (None, Some(*handle)),
            }
        };
        if let Some(h) = unload {
            unload_scene_now(h);
            let mut o = op.borrow_mut();
            o.progress = 1.0;
            o.done = true;
        } else if let Some((name, entry, additive)) = load {
            let first = {
                let mut o = op.borrow_mut();
                o.frames += 1;
                o.frames == 1
            };
            if first {
                // Loading: read and decode the scene file now (the part Unity does on its loading thread).
                let ok = objects(entry).is_some();
                op.borrow_mut().progress = 0.9;
                crate::info!("LoadSceneAsync '{name}': data read ({}), progress 0.9", if ok { "ok" } else { "FAILED" });
                // The op shows 0.9 for at least one frame (Unity never activates in the frame of the call).
                return;
            }
            if !op.borrow().allow_scene_activation {
                let f = op.borrow().frames;
                if f == 300 { crate::warn!("LoadSceneAsync '{name}': waiting 300 frames for allowSceneActivation"); }
                return;
            }
            crate::info!("LoadSceneAsync '{name}': activating");
            let id = load_scene_now(&name, additive);
            let mut o = op.borrow_mut();
            o.scene = id.unwrap_or(0);
            o.progress = 1.0;
            o.done = true;
        }
        store(|s| { if !s.async_ops.is_empty() { s.async_ops.remove(0); } });
    }
}

/// Loads a scene immediately. Single mode destroys every object not marked DontDestroyOnLoad (scene 0)
/// first. Returns the new scene id.
pub fn load_scene_now(name: &str, additive: bool) -> Option<u32> {
    let e = find_scene(name)?;
    if !additive {
        for g in scene::world().objects.clone() {
            if g.scene != 0 && g.transform.parent().is_none() { scene::destroy_now(&g); }
        }
        scene::flush_destroyed();
        store(|s| {
            s.origins.retain(|_, o| o.any.strong_count() > 0);
            s.loaded_scenes.clear();
        });
        super::time::mark_level_load();
        super::render_settings::reset_overrides();
    }
    let id = store(|s| {
        s.next_scene += 1;
        s.next_scene
    });
    let sname = with_pack(|p| p.entries[e as usize].name.clone()).unwrap_or_default();
    // Scene settings from the RenderSettings doc.
    let file = objects(e)?;
    let mut st = SceneSettings { ambient_intensity: 1.0, ..Default::default() };
    if let Some(rs) = file.objs.iter().find(|o| o.class_id == 104) {
        let v = &rs.value;
        st.fog = v.get("m_Fog").bool();
        st.fog_color = v.get("m_FogColor").color();
        st.fog_mode = v.get("m_FogMode").i32();
        st.fog_density = v.get("m_FogDensity").f32();
        st.fog_start = v.get("m_LinearFogStart").f32();
        st.fog_end = v.get("m_LinearFogEnd").f32();
        st.ambient_mode = v.get("m_AmbientMode").i32();
        st.ambient_sky = v.get("m_AmbientSkyColor").color();
        st.ambient_equator = v.get("m_AmbientEquatorColor").color();
        st.ambient_ground = v.get("m_AmbientGroundColor").color();
        st.ambient_intensity = v.get("m_AmbientIntensity").f32();
        st.skybox = v.get("m_SkyboxMaterial").obj_ref();
        st.sun = v.get("m_Sun").obj_ref();
        st.reflection_intensity = v.get("m_ReflectionIntensity").f32();
        // Unity 4 RenderSettings: one ambient colour (m_AmbientLight), no mode / gradient / intensity.
        if v.has("m_AmbientLight") && !v.has("m_AmbientSkyColor") {
            let c = v.get("m_AmbientLight").color();
            st.ambient_mode = 3;
            st.ambient_sky = c;
            st.ambient_equator = c;
            st.ambient_ground = c;
            st.ambient_intensity = 1.0;
        }
    }
    // Single mode: the new scene is the active one while its objects wake (Init.Awake reads
    // SceneManager.GetActiveScene().name). Additive: the active scene stays (Unity), but objects made by
    // its Awakes still belong to the active scene, as in Unity.
    store(|s| s.loaded_scenes.push((id, sname.clone(), e)));
    if !additive || scene::world().active_scene == 0 {
        let w = scene::world();
        let wm = w.m();
        wm.active_scene = id;
        wm.active_scene_name = sname.clone();
    }
    // RenderSettings belong to the active scene: the new scene's are in place BEFORE its objects wake, so an
    // Awake reads them (LightingSystem.Awake: baseLighting.fogDensity = RenderSettings.fogDensity) and what an
    // Awake writes stays. (They used to be installed after the load: on the real boot the Title Screen's
    // LightingSystem read the Loading Screen's 0.01 instead of 0.0042 and fogged the whole title.)
    let mut g = render::globals();
    apply_fog_ambient(&st, &mut g);
    render::set_globals(g);
    store(|s| s.settings = st.clone());
    let loaded = load_file_ordered(e, id, true, |_| {})?;
    apply_settings_sun(&st, &loaded);
    crate::info!("LoadScene '{sname}': {} objects", loaded.cx.gos.iter().flatten().count());
    // Unity 4: OnLevelWasLoaded(level) to every active script once a level loaded by Application.LoadLevel(Additive)
    // is in (after its Awake/OnEnable, before Start); the player's first scene does not send it.
    thread_local! { static FIRST_DONE: core::cell::Cell<bool> = const { core::cell::Cell::new(false) }; }
    if FIRST_DONE.with(|f| f.replace(true)) {
        let level = with_pack(|p| p.scenes.iter().position(|x| *x == e).map(|i| i as i32)).flatten().unwrap_or(-1);
        super::messages::level_was_loaded(level);
    }
    Some(id)
}

/// RenderSettings.sun (or the first enabled directional Light) -> the shader globals' sun, after the load
/// (fog / ambient were applied before the objects woke, see load_scene_now).
fn apply_settings_sun(st: &SceneSettings, l: &Loaded) {
    let mut g = render::globals();
    let mut sun = st.sun.and_then(|r| l.slot(r.obj)).and_then(|s| Gc::<builtin::Light>::from_any(&s.any));
    // RenderSettings.sun: render_frame re-reads it (and every Light) each frame (builtin::apply_lights).
    builtin::set_render_settings_sun(sun.as_ref());
    if sun.is_none() {
        sun = l.cx.comps.iter().flatten().filter_map(|s| Gc::<builtin::Light>::from_any(&s.any)).find(|li| li.kind == 1 && li.base.enabled && li.base.game_object().active_in_hierarchy());
    }
    if let Some(li) = sun {
        let t = li.base.transform();
        g.sun_dir = -(t.rotation() * Vec3::Z);
        g.sun_color = (li.color * li.intensity).truncate().extend(1.0);
    }
    render::set_globals(g);
}

/// `Object.DontDestroyOnLoad(go)`.
pub fn dont_destroy_on_load(go: &Gc<GameObject>) {
    fn walk(g: &Gc<GameObject>) {
        g.m().scene = 0;
        for c in g.transform.children.clone() { walk(&c.game_object()); }
    }
    walk(go);
}

pub fn active_scene_name() -> String { scene::world().active_scene_name.clone() }
