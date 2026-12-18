//! Unity Mesh (class 43) YAML -> mesh blob. Decodes m_VertexData (14 channels, any VertexFormat, several
//! streams) and m_IndexBuffer (u16/u32) the way Unity lays them out (UnityEngine.Rendering.VertexAttribute
//! order: pos, normal, tangent, color, uv0-7, blend weights, blend indices).

use crate::pack::W;
use crate::yaml::{parse_f, Y};

pub fn hex(s: &str) -> Vec<u8> {
    let b = s.trim().as_bytes();
    let mut out = Vec::with_capacity(b.len() / 2);
    let h = |c: u8| match c {
        b'0'..=b'9' => c - b'0',
        b'a'..=b'f' => c - b'a' + 10,
        b'A'..=b'F' => c - b'A' + 10,
        _ => 0,
    };
    let mut i = 0;
    while i + 1 < b.len() {
        out.push(h(b[i]) << 4 | h(b[i + 1]));
        i += 2;
    }
    out
}

pub fn half(h: u16) -> f32 {
    let s = ((h >> 15) & 1) as u32;
    let e = ((h >> 10) & 0x1f) as i32;
    let m = (h & 0x3ff) as u32;
    let v = if e == 0 {
        (m as f32) * (1.0 / 16777216.0) // 2^-24
    } else if e == 31 {
        if m == 0 { f32::INFINITY } else { f32::NAN }
    } else {
        f32::from_bits(((e + 127 - 15) as u32) << 23 | m << 13)
    };
    if s == 1 { -v } else { v }
}

fn fmt_size(f: u32) -> usize {
    match f {
        0 | 10 | 11 => 4,
        1 | 4 | 5 | 8 | 9 => 2,
        _ => 1,
    }
}

fn read_comp(d: &[u8], o: usize, f: u32) -> f64 {
    let g = |n: usize| -> &[u8] { d.get(o..o + n).unwrap_or(&[0, 0, 0, 0][..n]) };
    match f {
        0 => f32::from_le_bytes(g(4).try_into().unwrap()) as f64,
        1 => half(u16::from_le_bytes(g(2).try_into().unwrap())) as f64,
        2 => g(1)[0] as f64 / 255.0,
        3 => ((g(1)[0] as i8) as f64 / 127.0).max(-1.0),
        4 => u16::from_le_bytes(g(2).try_into().unwrap()) as f64 / 65535.0,
        5 => (i16::from_le_bytes(g(2).try_into().unwrap()) as f64 / 32767.0).max(-1.0),
        6 => g(1)[0] as f64,
        7 => (g(1)[0] as i8) as f64,
        8 => u16::from_le_bytes(g(2).try_into().unwrap()) as f64,
        9 => i16::from_le_bytes(g(2).try_into().unwrap()) as f64,
        10 => u32::from_le_bytes(g(4).try_into().unwrap()) as f64,
        _ => i32::from_le_bytes(g(4).try_into().unwrap()) as f64,
    }
}

fn vec3(y: Option<&Y>) -> [f32; 3] {
    match y {
        Some(v) => [v.f("x"), v.f("y"), v.f("z")],
        None => [0.0; 3],
    }
}

pub struct MeshInfo {
    pub verts: u32,
    pub tris: u32,
    pub warnings: Vec<String>,
}

pub fn convert(name: &str, m: &Y) -> Result<(Vec<u8>, MeshInfo), String> {
    let mut warn = Vec::new();
    if m.i("m_MeshCompression") != 0 { return Err("compressed mesh (m_MeshCompression != 0) not supported".into()); }
    let sd = m.get("m_StreamData");
    if let Some(sd) = sd {
        if !sd.get("path").map(|p| p.text().is_empty()).unwrap_or(true) && sd.i("size") > 0 {
            return Err("mesh data in a .resS stream (m_StreamData) not supported".into());
        }
    }
    let vd = m.get("m_VertexData").ok_or("no m_VertexData")?;
    let vc = vd.i("m_VertexCount") as usize;
    let data = hex(vd.get("_typelessdata").map(|t| t.text()).unwrap_or(""));
    struct Ch {
        stream: usize,
        offset: usize,
        format: u32,
        dim: usize,
    }
    let chans: Vec<Ch> = vd
        .get("m_Channels")
        .map(|l| l.list())
        .unwrap_or(&[])
        .iter()
        .map(|c| Ch { stream: c.i("stream") as usize, offset: c.i("offset") as usize, format: c.i("format") as u32, dim: (c.i("dimension") & 0xf) as usize })
        .collect();
    let nstreams = chans.iter().filter(|c| c.dim > 0).map(|c| c.stream + 1).max().unwrap_or(0);
    let mut stride = vec![0usize; nstreams];
    for c in chans.iter().filter(|c| c.dim > 0) {
        stride[c.stream] = stride[c.stream].max(c.offset + fmt_size(c.format) * c.dim);
    }
    let mut start = vec![0usize; nstreams];
    let mut off = 0usize;
    for s in 0..nstreams {
        start[s] = off;
        off += vc * stride[s];
        off = (off + 15) & !15;
    }
    let need = if nstreams > 0 { start[nstreams - 1] + vc * stride[nstreams - 1] } else { 0 };
    if data.len() < need {
        return Err(format!("vertex data {} bytes, layout needs {}", data.len(), need));
    }
    let mut w = W::default();
    w.str(name);
    w.u32(vc as u32);
    // Channel numbers are written in Unity 2017.4+'s order (0 vertex, 1 normal, 2 tangent, 3 color, 4..11 uv0..7,
    // 12 blend weights, 13 blend indices), which the engine reads. Older versions keep fewer channels in another
    // order: Unity 4 has 6 (vertex, normal, color, uv0, uv1, tangent), Unity 5 to 2017.3 have 8 (vertex, normal,
    // color, uv0..uv3, tangent). Without this remap a Unity 4 mesh's uv0 was read as vertex colours and its UVs
    // were lost (BTB2's footballs drew as plain white).
    let remap: &[usize] = match chans.len() {
        6 => &[0, 1, 3, 4, 5, 2],
        8 => &[0, 1, 3, 4, 5, 6, 7, 2],
        _ => &[],
    };
    let present: Vec<(usize, &Ch)> = chans.iter().enumerate().filter(|(_, c)| c.dim > 0).map(|(i, c)| (remap.get(i).copied().unwrap_or(i), c)).collect();
    w.u32(present.len() as u32);
    for (ci, c) in &present {
        let int_kind = *ci == 13; // blend indices stay integers
        w.u8(*ci as u8);
        w.u8(c.dim as u8);
        w.u8(int_kind as u8);
        let sz = fmt_size(c.format);
        for v in 0..vc {
            let base = start[c.stream] + v * stride[c.stream] + c.offset;
            for k in 0..c.dim {
                let x = read_comp(&data, base + k * sz, c.format);
                if int_kind { w.u32(x as u32) } else { w.f32(x as f32) }
            }
        }
    }
    // Indices
    let ib = hex(m.get("m_IndexBuffer").map(|t| t.text()).unwrap_or(""));
    let u32_idx = m.i("m_IndexFormat") == 1;
    let isz = if u32_idx { 4 } else { 2 };
    let subs = m.get("m_SubMeshes").map(|l| l.list()).unwrap_or(&[]);
    w.u32(subs.len() as u32);
    let mut tris = 0u32;
    for s in subs {
        let first = s.i("firstByte") as usize / isz;
        let n = s.i("indexCount") as usize;
        let topo = s.i("topology") as u32;
        w.u32(topo);
        w.u32(s.i("baseVertex") as i32 as u32);
        w.u32(s.i("firstVertex") as u32);
        w.u32(s.i("vertexCount") as u32);
        let aabb = s.get("localAABB");
        let c = vec3(aabb.and_then(|a| a.get("m_Center")));
        let e = vec3(aabb.and_then(|a| a.get("m_Extent")));
        for x in c.iter().chain(e.iter()) { w.f32(*x); }
        w.u32(n as u32);
        let mut bad = 0;
        for i in 0..n {
            let o = (first + i) * isz;
            let v = if u32_idx {
                ib.get(o..o + 4).map(|b| u32::from_le_bytes(b.try_into().unwrap())).unwrap_or_else(|| { bad += 1; 0 })
            } else {
                ib.get(o..o + 2).map(|b| u16::from_le_bytes(b.try_into().unwrap()) as u32).unwrap_or_else(|| { bad += 1; 0 })
            };
            w.u32(v);
        }
        if bad > 0 { warn.push(format!("submesh index buffer short by {bad}")); }
        if topo == 0 { tris += (n / 3) as u32; } else { warn.push(format!("submesh topology {topo}")); }
    }
    // Bind poses (row-major e00 e01 e02 e03 e10 ...)
    let bp = m.get("m_BindPose").map(|l| l.list()).unwrap_or(&[]);
    w.u32(bp.len() as u32);
    for b in bp {
        for r in 0..4 {
            for c in 0..4 { w.f32(b.f(&format!("e{r}{c}"))); }
        }
    }
    let hashes = hex(m.get("m_BoneNameHashes").map(|t| t.text()).unwrap_or(""));
    w.u32((hashes.len() / 4) as u32);
    for h in hashes.chunks_exact(4) { w.u32(u32::from_le_bytes(h.try_into().unwrap())); }
    w.u32(m.i("m_RootBoneNameHash") as u32);
    let aabb = m.get("m_LocalAABB");
    let c = vec3(aabb.and_then(|a| a.get("m_Center")));
    let e = vec3(aabb.and_then(|a| a.get("m_Extent")));
    for x in c.iter().chain(e.iter()) { w.f32(*x); }
    // Blend shapes: count only (not decoded yet).
    let nshapes = m.get("m_Shapes").and_then(|s| s.get("shapes")).map(|l| l.list().len()).unwrap_or(0);
    if nshapes > 0 { warn.push(format!("{nshapes} blend shapes not converted")); }
    w.u32(0);
    let _ = parse_f;
    Ok((w.b, MeshInfo { verts: vc as u32, tris, warnings: warn }))
}

// ---------------------------------------------------------------- built-in primitives

pub struct Prim {
    pub pos: Vec<[f32; 3]>,
    pub nrm: Vec<[f32; 3]>,
    pub uv: Vec<[f32; 2]>,
    pub tan: Vec<[f32; 4]>,
    pub idx: Vec<u32>,
}

impl Prim {
    fn new() -> Self { Prim { pos: vec![], nrm: vec![], uv: vec![], tan: vec![], idx: vec![] } }
    fn v(&mut self, p: [f32; 3], n: [f32; 3], uv: [f32; 2]) -> u32 {
        self.pos.push(p);
        self.nrm.push(n);
        self.uv.push(uv);
        self.tan.push([1.0, 0.0, 0.0, -1.0]);
        (self.pos.len() - 1) as u32
    }
    /// Adds a triangle with Unity's winding (clockwise seen from the front: cross(b-a, c-a) along n).
    fn tri(&mut self, a: u32, b: u32, c: u32) {
        let (pa, pb, pc) = (self.pos[a as usize], self.pos[b as usize], self.pos[c as usize]);
        let u = [pb[0] - pa[0], pb[1] - pa[1], pb[2] - pa[2]];
        let v = [pc[0] - pa[0], pc[1] - pa[1], pc[2] - pa[2]];
        let x = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
        let n = self.nrm[a as usize];
        let n2 = self.nrm[b as usize];
        let n3 = self.nrm[c as usize];
        let nn = [n[0] + n2[0] + n3[0], n[1] + n2[1] + n3[1], n[2] + n2[2] + n3[2]];
        if x[0] * nn[0] + x[1] * nn[1] + x[2] * nn[2] >= 0.0 {
            self.idx.extend_from_slice(&[a, b, c]);
        } else {
            self.idx.extend_from_slice(&[a, c, b]);
        }
    }
    fn quad(&mut self, a: u32, b: u32, c: u32, d: u32) {
        self.tri(a, b, c);
        self.tri(a, c, d);
    }

    pub fn blob(&self, name: &str) -> Vec<u8> {
        let mut w = W::default();
        w.str(name);
        let vc = self.pos.len();
        w.u32(vc as u32);
        w.u32(4);
        w.u8(0); w.u8(3); w.u8(0);
        for p in &self.pos { for x in p { w.f32(*x) } }
        w.u8(1); w.u8(3); w.u8(0);
        for p in &self.nrm { for x in p { w.f32(*x) } }
        w.u8(2); w.u8(4); w.u8(0);
        for p in &self.tan { for x in p { w.f32(*x) } }
        w.u8(4); w.u8(2); w.u8(0);
        for p in &self.uv { for x in p { w.f32(*x) } }
        let (mut lo, mut hi) = ([f32::MAX; 3], [f32::MIN; 3]);
        for p in &self.pos {
            for k in 0..3 {
                lo[k] = lo[k].min(p[k]);
                hi[k] = hi[k].max(p[k]);
            }
        }
        let c = [(lo[0] + hi[0]) * 0.5, (lo[1] + hi[1]) * 0.5, (lo[2] + hi[2]) * 0.5];
        let e = [(hi[0] - lo[0]) * 0.5, (hi[1] - lo[1]) * 0.5, (hi[2] - lo[2]) * 0.5];
        w.u32(1);
        w.u32(0); w.u32(0); w.u32(0); w.u32(vc as u32);
        for x in c.iter().chain(e.iter()) { w.f32(*x) }
        w.u32(self.idx.len() as u32);
        for i in &self.idx { w.u32(*i) }
        w.u32(0); // bindposes
        w.u32(0); // hashes
        w.u32(0); // root hash
        for x in c.iter().chain(e.iter()) { w.f32(*x) }
        w.u32(0);
        w.b
    }
}

pub fn cube() -> Prim {
    let mut p = Prim::new();
    let faces: [([f32; 3], [f32; 3], [f32; 3]); 6] = [
        ([1.0, 0.0, 0.0], [0.0, 0.0, 1.0], [0.0, 1.0, 0.0]),
        ([-1.0, 0.0, 0.0], [0.0, 0.0, -1.0], [0.0, 1.0, 0.0]),
        ([0.0, 1.0, 0.0], [1.0, 0.0, 0.0], [0.0, 0.0, 1.0]),
        ([0.0, -1.0, 0.0], [1.0, 0.0, 0.0], [0.0, 0.0, -1.0]),
        ([0.0, 0.0, 1.0], [-1.0, 0.0, 0.0], [0.0, 1.0, 0.0]),
        ([0.0, 0.0, -1.0], [1.0, 0.0, 0.0], [0.0, 1.0, 0.0]),
    ];
    for (n, u, v) in faces {
        let mut ids = [0u32; 4];
        for (k, (a, b)) in [(-1.0f32, -1.0f32), (1.0, -1.0), (1.0, 1.0), (-1.0, 1.0)].iter().enumerate() {
            let pos = [
                n[0] * 0.5 + u[0] * a * 0.5 + v[0] * b * 0.5,
                n[1] * 0.5 + u[1] * a * 0.5 + v[1] * b * 0.5,
                n[2] * 0.5 + u[2] * a * 0.5 + v[2] * b * 0.5,
            ];
            ids[k] = p.v(pos, n, [(a + 1.0) * 0.5, (b + 1.0) * 0.5]);
        }
        p.quad(ids[0], ids[1], ids[2], ids[3]);
    }
    p
}

/// UV sphere, radius r, centred (Unity's Sphere is radius 0.5).
pub fn sphere(r: f32, seg: u32, rings: u32, y_stretch: f32) -> Prim {
    let mut p = Prim::new();
    let pi = std::f32::consts::PI;
    for j in 0..=rings {
        let t = j as f32 / rings as f32;
        let th = t * pi;
        for i in 0..=seg {
            let s = i as f32 / seg as f32;
            let ph = s * 2.0 * pi;
            let n = [th.sin() * ph.cos(), -th.cos(), th.sin() * ph.sin()];
            let mut pos = [n[0] * r, n[1] * r, n[2] * r];
            if y_stretch != 0.0 { pos[1] += if n[1] >= 0.0 { y_stretch } else { -y_stretch }; }
            p.v(pos, n, [1.0 - s, t]);
        }
    }
    for j in 0..rings {
        for i in 0..seg {
            let a = j * (seg + 1) + i;
            let b = a + seg + 1;
            p.quad(a, a + 1, b + 1, b);
        }
    }
    p
}

pub fn capsule() -> Prim {
    // Radius 0.5, height 2: two hemispheres pushed 0.5 apart (even ring count keeps the equator split).
    sphere(0.5, 24, 16, 0.5)
}

pub fn cylinder() -> Prim {
    let mut p = Prim::new();
    let seg = 20;
    let pi = std::f32::consts::PI;
    let mut side = Vec::new();
    for i in 0..=seg {
        let s = i as f32 / seg as f32;
        let a = s * 2.0 * pi;
        let n = [a.cos(), 0.0, a.sin()];
        let b = p.v([n[0] * 0.5, -1.0, n[2] * 0.5], n, [s, 0.0]);
        let t = p.v([n[0] * 0.5, 1.0, n[2] * 0.5], n, [s, 1.0]);
        side.push((b, t));
    }
    for i in 0..seg {
        let (b0, t0) = side[i];
        let (b1, t1) = side[i + 1];
        p.quad(b0, b1, t1, t0);
    }
    for (y, ny) in [(1.0f32, 1.0f32), (-1.0, -1.0)] {
        let c = p.v([0.0, y, 0.0], [0.0, ny, 0.0], [0.5, 0.5]);
        let mut ring = Vec::new();
        for i in 0..=seg {
            let a = i as f32 / seg as f32 * 2.0 * pi;
            ring.push(p.v([a.cos() * 0.5, y, a.sin() * 0.5], [0.0, ny, 0.0], [0.5 + a.cos() * 0.5, 0.5 + a.sin() * 0.5]));
        }
        for i in 0..seg { p.tri(c, ring[i], ring[i + 1]); }
    }
    p
}

pub fn plane() -> Prim {
    let mut p = Prim::new();
    for j in 0..=10 {
        for i in 0..=10 {
            p.v([5.0 - i as f32, 0.0, 5.0 - j as f32], [0.0, 1.0, 0.0], [i as f32 / 10.0, j as f32 / 10.0]);
        }
    }
    for j in 0..10 {
        for i in 0..10 {
            let a = j * 11 + i;
            p.quad(a, a + 1, a + 12, a + 11);
        }
    }
    p
}

pub fn quad() -> Prim {
    let mut p = Prim::new();
    let n = [0.0, 0.0, -1.0];
    let a = p.v([-0.5, -0.5, 0.0], n, [0.0, 0.0]);
    let b = p.v([0.5, -0.5, 0.0], n, [1.0, 0.0]);
    let c = p.v([0.5, 0.5, 0.0], n, [1.0, 1.0]);
    let d = p.v([-0.5, 0.5, 0.0], n, [0.0, 1.0]);
    p.quad(a, b, c, d);
    p
}
