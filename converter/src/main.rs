//! btbconv: Beat the Boss asset converter (PC tool), forked from juice/converter (jgconv) 2026-12-10.
//! Reads the AssetRipper export (juice/work/export/ExportedProject: Assets + ProjectSettings) and the game's
//! loose Stuff\ folder, writes <out>/juice.pak (+ <out>/Stuff/ copied as is, + <out>/pack_report.txt).
//! Usage: btbconv --project <ExportedProject> --out <data dir> --pak <name.pak> [--plugins <types.txt>] [--stuff <dir>] [--max-tex 1024]

mod mesh;
mod pack;
mod tex;
mod yaml;

use pack::*;
use rayon::prelude::*;
use std::collections::{BTreeMap, HashMap};
use std::path::{Path, PathBuf};
use yaml::{Doc, Y};

const BUILTIN_EXTRA: &str = "0000000000000000e000000000000000";
const BUILTIN_DEFAULT: &str = "0000000000000000f000000000000000";

#[derive(Clone, Copy, PartialEq, Eq, Debug)]
enum SrcKind {
    Yaml,
    Texture,
    Audio,
    Raw,
    Shader,
}

struct Src {
    abs: PathBuf,
    rel: String,
    guid: String,
    kind: SrcKind,
}

fn walk(dir: &Path, out: &mut Vec<PathBuf>) {
    let Ok(rd) = std::fs::read_dir(dir) else { return };
    let mut v: Vec<PathBuf> = rd.filter_map(|e| e.ok().map(|e| e.path())).collect();
    v.sort();
    for p in v {
        if p.is_dir() { walk(&p, out) } else { out.push(p) }
    }
}

fn meta_guid(p: &Path) -> Option<String> {
    let mut m = p.as_os_str().to_owned();
    m.push(".meta");
    let t = std::fs::read_to_string(PathBuf::from(m)).ok()?;
    t.lines().find_map(|l| l.strip_prefix("guid: ").map(|g| g.trim().to_string()))
}

fn meta_yaml(p: &Path) -> Option<Y> {
    let mut m = p.as_os_str().to_owned();
    m.push(".meta");
    let t = std::fs::read_to_string(PathBuf::from(m)).ok()?;
    yaml::parse_body(&t).ok()
}

fn ext_kind(ext: &str) -> Option<SrcKind> {
    Some(match ext {
        "unity" | "prefab" | "mat" | "asset" | "physicMaterial" | "renderTexture" | "flare" | "mixer" | "lighting"
        | "shadervariants" | "controller" | "anim" | "overrideController" | "mask" => SrcKind::Yaml,
        "png" | "jpg" | "tga" => SrcKind::Texture,
        "ogg" | "wav" | "mp3" => SrcKind::Audio,
        "shader" => SrcKind::Shader,
        "cs" | "dll" | "meta" => return None,
        _ => SrcKind::Raw,
    })
}

/// Unity's fileID for a MonoScript class inside a DLL: first 4 bytes (LE) of MD4("s\0\0\0" + ns + name).
fn script_file_id(full: &str) -> i64 {
    use md4::{Digest, Md4};
    let (ns, name) = match full.rfind('.') {
        Some(i) => (&full[..i], &full[i + 1..]),
        None => ("", full),
    };
    let mut b = vec![b's', 0, 0, 0];
    b.extend_from_slice(ns.as_bytes());
    b.extend_from_slice(name.as_bytes());
    let h = Md4::digest(&b);
    i32::from_le_bytes([h[0], h[1], h[2], h[3]]) as i64
}

fn cs_class_name(p: &Path) -> String {
    let stem = p.file_stem().unwrap().to_string_lossy().to_string();
    let t = std::fs::read_to_string(p).unwrap_or_default();
    for l in t.lines() {
        let l = l.trim_start();
        if let Some(ns) = l.strip_prefix("namespace ") {
            let ns = ns.trim().trim_end_matches(';').trim_end_matches('{').trim();
            if !ns.is_empty() { return format!("{ns}.{stem}"); }
        }
    }
    stem
}

enum Plan {
    Objects { src: usize, docs: Vec<usize> },
    Mesh { src: usize, doc: usize },
    Texture { src: usize },
    Audio { src: usize },
    Raw { src: usize },
    Shader { src: usize },
    BuiltinMesh { name: &'static str, which: u32 },
    BuiltinTexture { name: &'static str },
    BuiltinShader { name: &'static str },
    BuiltinObjects { name: &'static str, yaml: String },
}

struct Ctx {
    map: HashMap<(String, i64), (u32, u32)>,
    single: HashMap<String, u32>,
    scripts: HashMap<String, String>,
    dll_scripts: HashMap<(String, i64), String>,
}

struct Res<'a> {
    cx: &'a Ctx,
    guid: &'a str,
}

impl Resolver for Res<'_> {
    fn resolve(&self, guid: Option<&str>, fid: i64) -> Target {
        let g = guid.unwrap_or(self.guid);
        if let Some(&(e, o)) = self.cx.map.get(&(g.to_string(), fid)) { return Target::Ref(e, o); }
        if let Some(&e) = self.cx.single.get(g) { return Target::Ref(e, 0); }
        Target::Missing
    }
    fn script_name(&self, guid: &str, fid: i64) -> Option<String> {
        self.cx.scripts.get(guid).cloned().or_else(|| self.cx.dll_scripts.get(&(guid.to_string(), fid)).cloned())
    }
}

fn ref_of(y: &Y) -> Option<(String, i64)> {
    let fid = y.get("fileID")?.text().parse::<i64>().ok()?;
    Some((y.get("guid").map(|g| g.text().to_string()).unwrap_or_default(), fid))
}

#[derive(Default)]
struct Report {
    lines: Vec<String>,
}
impl Report {
    fn add(&mut self, s: String) { self.lines.push(s) }
}

fn builtin_material_yaml(name: &str, shader_fid: i64, color: &str) -> String {
    format!(
        "Material:\n  m_Name: {name}\n  m_Shader: {{fileID: {shader_fid}, guid: {BUILTIN_DEFAULT}, type: 0}}\n  m_CustomRenderQueue: -1\n  m_SavedProperties:\n    m_TexEnvs: {{}}\n    m_Floats:\n      _Mode: 0\n    m_Colors:\n      _Color: {color}\n"
    )
}

fn main() {
    let a: Vec<String> = std::env::args().collect();
    let arg = |k: &str| a.iter().position(|x| x == k).and_then(|i| a.get(i + 1)).cloned();
    let project = PathBuf::from(arg("--project").expect("--project <ExportedProject>"));
    let stuff = arg("--stuff").map(PathBuf::from);
    let out = PathBuf::from(arg("--out").expect("--out <data dir>"));
    let pak_name = arg("--pak").expect("--pak <name.pak>");
    let plugins_txt = arg("--plugins").map(|p| std::fs::read_to_string(p).expect("--plugins file")).unwrap_or_default();
    // --unity4: BTB1/BTB2 (Unity 4.x) reference their built-ins under the unity_builtin_extra guid (e000).
    let unity4 = a.iter().any(|x| x == "--unity4");
    let max_tex: u32 = arg("--max-tex").map(|s| s.parse().unwrap()).unwrap_or(1024);
    // --defaults <apk>/assets/bin/Data/unity default resources: built-in textures Unity ships with the game.
    let defaults: Option<Vec<u8>> = arg("--defaults").map(|p| std::fs::read(p).expect("--defaults file"));
    let t0 = std::time::Instant::now();
    std::fs::create_dir_all(&out).unwrap();
    let mut rep = Report::default();

    // ---- 1. sources
    let assets = project.join("Assets");
    let mut files = Vec::new();
    walk(&assets, &mut files);
    let mut srcs: Vec<Src> = Vec::new();
    let mut scripts: HashMap<String, String> = HashMap::new();
    let mut no_meta = 0;
    for p in &files {
        let ext = p.extension().map(|e| e.to_string_lossy().to_string()).unwrap_or_default();
        if ext == "meta" { continue; }
        let rel = format!("Assets/{}", p.strip_prefix(&assets).unwrap().to_string_lossy().replace('\\', "/"));
        if ext == "cs" {
            if let Some(g) = meta_guid(p) { scripts.insert(g, cs_class_name(p)); }
            continue;
        }
        let Some(kind) = ext_kind(&ext) else { continue };
        let Some(guid) = meta_guid(p) else {
            no_meta += 1;
            continue;
        };
        srcs.push(Src { abs: p.clone(), rel, guid, kind });
    }
    let ps = project.join("ProjectSettings");
    let mut psf = Vec::new();
    walk(&ps, &mut psf);
    for p in psf {
        if p.extension().map(|e| e == "asset").unwrap_or(false) {
            let stem = p.file_stem().unwrap().to_string_lossy().to_string();
            srcs.push(Src { abs: p.clone(), rel: format!("ProjectSettings/{stem}.asset"), guid: format!("projectsettings:{stem}"), kind: SrcKind::Yaml });
        }
    }
    let mut dll_scripts = HashMap::new();
    for l in plugins_txt.lines() {
        let mut it = l.splitn(3, ' ');
        let (Some(g), Some(_dll), Some(name)) = (it.next(), it.next(), it.next()) else { continue };
        dll_scripts.insert((g.to_string(), script_file_id(name)), name.to_string());
    }
    eprintln!("{} sources, {} scripts, {} plugin classes, {} files without .meta skipped", srcs.len(), scripts.len(), dll_scripts.len(), no_meta);

    // ---- 2. parse YAML
    let parsed: Vec<Option<(Vec<Doc>, Vec<String>)>> = srcs
        .par_iter()
        .map(|s| {
            if s.kind != SrcKind::Yaml { return None; }
            let t = match std::fs::read(&s.abs) {
                Ok(b) => String::from_utf8_lossy(&b).into_owned(),
                Err(e) => return Some((vec![], vec![format!("read: {e}")])),
            };
            Some(yaml::parse_file(&t))
        })
        .collect();
    let mut nerr = 0;
    for (i, p) in parsed.iter().enumerate() {
        if let Some((_, errs)) = p {
            for e in errs {
                nerr += 1;
                if nerr < 50 { rep.add(format!("YAML error {}: {e}", srcs[i].rel)); }
            }
        }
    }
    eprintln!("parsed YAML in {:.1}s ({} errors)", t0.elapsed().as_secs_f32(), nerr);

    // ---- 3. plan entries
    let mut plans: Vec<Plan> = Vec::new();
    let mut paths: Vec<(String, String, String)> = Vec::new(); // path, name, guid
    let mut cx = Ctx { map: HashMap::new(), single: HashMap::new(), scripts, dll_scripts };
    for (si, s) in srcs.iter().enumerate() {
        let stem = s.abs.file_stem().unwrap().to_string_lossy().to_string();
        match s.kind {
            SrcKind::Yaml => {
                let (docs, _) = parsed[si].as_ref().unwrap();
                let mut obj_docs = Vec::new();
                for (di, d) in docs.iter().enumerate() {
                    if d.class_id == 43 {
                        let e = plans.len() as u32;
                        let name = d.body.get("m_Name").map(|n| n.text().to_string()).unwrap_or_default();
                        plans.push(Plan::Mesh { src: si, doc: di });
                        paths.push((format!("{}#{}", s.rel, d.file_id), name, s.guid.clone()));
                        cx.map.insert((s.guid.clone(), d.file_id), (e, 0));
                    } else {
                        obj_docs.push(di);
                    }
                }
                if !obj_docs.is_empty() {
                    let e = plans.len() as u32;
                    for (k, di) in obj_docs.iter().enumerate() { cx.map.insert((s.guid.clone(), docs[*di].file_id), (e, k as u32)); }
                    plans.push(Plan::Objects { src: si, docs: obj_docs });
                    paths.push((s.rel.clone(), stem, s.guid.clone()));
                }
            }
            k => {
                let e = plans.len() as u32;
                cx.single.insert(s.guid.clone(), e);
                plans.push(match k {
                    SrcKind::Texture => Plan::Texture { src: si },
                    SrcKind::Audio => Plan::Audio { src: si },
                    SrcKind::Shader => Plan::Shader { src: si },
                    _ => Plan::Raw { src: si },
                });
                paths.push((s.rel.clone(), stem, s.guid.clone()));
            }
        }
    }
    // Built-ins (Unity's "Library/unity default resources" and "Resources/unity_builtin_extra").
    let mut add_builtin = |plans: &mut Vec<Plan>, paths: &mut Vec<(String, String, String)>, map: &mut HashMap<(String, i64), (u32, u32)>, guid: &str, fid: i64, p: Plan, name: &str| {
        let e = plans.len() as u32;
        plans.push(p);
        paths.push((format!("builtin/{name}"), name.to_string(), guid.to_string()));
        map.insert((guid.to_string(), fid), (e, 0));
    };
    for (fid, name, which) in [(10202, "Cube", 0), (10206, "Cylinder", 1), (10207, "Sphere", 2), (10208, "Capsule", 3), (10209, "Plane", 4), (10210, "Quad", 5)] {
        add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_EXTRA, fid, Plan::BuiltinMesh { name, which }, name);
    }
    add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_EXTRA, 10001, Plan::BuiltinTexture { name: "Soft" }, "Soft");
    for (fid, name) in [(46, "Standard"), (45, "Standard (Specular setup)"), (103, "Skybox/Procedural"), (210, "Particles/Standard Surface"), (211, "Particles/Standard Unlit"), (10770, "UI/Default"), (10753, "Sprites/Default"), (10720, "Legacy Shaders/Particles/Alpha Blended"), (7, "Legacy Shaders/Diffuse")] {
        add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_DEFAULT, fid, Plan::BuiltinShader { name }, name);
    }
    for (fid, name) in [(10300, "Default-Particle"), (10901, "UISprite-10901"), (10905, "UISprite"), (10907, "Background"), (10909, "UISprite-10909"), (10911, "UIMask"), (10913, "InputFieldBackground"), (10915, "Knob"), (10917, "Checkmark"), (10919, "DropdownArrow")] {
        add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_DEFAULT, fid, Plan::BuiltinTexture { name }, name);
    }
    for (fid, name, sh, col) in [
        (10303, "Default-Material", 46, "{r: 1, g: 1, b: 1, a: 1}"),
        (10306, "Default-Line", 211, "{r: 1, g: 1, b: 1, a: 1}"),
        (10304, "Default-Skybox", 103, "{r: 1, g: 1, b: 1, a: 1}"),
        (10301, "Default-Particle", 211, "{r: 1, g: 1, b: 1, a: 1}"),
        (10302, "Default-Diffuse", 7, "{r: 1, g: 1, b: 1, a: 1}"),
    ] {
        add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_DEFAULT, fid, Plan::BuiltinObjects { name, yaml: builtin_material_yaml(name, sh, col) }, name);
    }
    if unity4 {
        // Unity 4.x built-ins (BTB1 2.64 = 4.0.1f2). FileIDs follow the order of the shaders inside the game's own
        // "unity default resources" (Additive, ~Additive-Multiply, Additive (Soft), Alpha Blended...), matching
        // the material names that use them (fire/lightning = 200, flashes = 202, smoke/splats = 203).
        for (fid, name) in [(7, "Diffuse"), (200, "Particles/Additive"), (202, "Particles/Additive (Soft)"), (203, "Particles/Alpha Blended"), (10101, "GUI/Text Shader"), (90001, "Particles/Alpha Blended Premultiply")] {
            add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_EXTRA, fid, Plan::BuiltinShader { name }, &format!("u4/{name}"));
        }
        // Default-Particle: Unity 4's material = Particles/Alpha Blended Premultiply + the Default-Particle texture.
        // (90001 is a converter-private id for that shader; no game file references it directly.)
        let dp = format!("Material:\n  m_Name: Default-Particle\n  m_Shader: {{fileID: 90001, guid: {BUILTIN_EXTRA}, type: 0}}\n  m_CustomRenderQueue: -1\n  m_SavedProperties:\n    m_TexEnvs:\n      _MainTex:\n        m_Texture: {{fileID: 10300, guid: {BUILTIN_DEFAULT}, type: 0}}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n    m_Floats: {{}}\n    m_Colors: {{}}\n");
        add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_EXTRA, 10301, Plan::BuiltinObjects { name: "u4/Default-Particle", yaml: dp.clone() }, "u4/Default-Particle");
        let dd = format!("Material:\n  m_Name: Default-Diffuse\n  m_Shader: {{fileID: 7, guid: {BUILTIN_EXTRA}, type: 0}}\n  m_CustomRenderQueue: -1\n  m_SavedProperties:\n    m_TexEnvs: {{}}\n    m_Floats: {{}}\n    m_Colors:\n      _Color: {{r: 1, g: 1, b: 1, a: 1}}\n");
        add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_EXTRA, 10302, Plan::BuiltinObjects { name: "u4/Default-Diffuse", yaml: dd }, "u4/Default-Diffuse");
        // BTB2 (4.5.5f1) exports its built-ins under the "unity default resources" guid (f000): fileID 7 = the
        // Unity 4 Diffuse (its source is in the game's Resources/unity_builtin_extra), 10301 = Default-Particle.
        // These replace the Unity 5+ meanings registered above (Legacy Shaders/Diffuse, Particles/Standard
        // Unlit) for Unity 4 projects only; BTB1 references neither id under f000.
        add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_DEFAULT, 7, Plan::BuiltinShader { name: "Diffuse" }, "u4f/Diffuse");
        add_builtin(&mut plans, &mut paths, &mut cx.map, BUILTIN_DEFAULT, 10301, Plan::BuiltinObjects { name: "u4f/Default-Particle", yaml: dp }, "u4f/Default-Particle");
    }
    // Scene build order.
    let mut scene_entries = Vec::new();
    if let Some(si) = srcs.iter().position(|s| s.rel == "ProjectSettings/EditorBuildSettings.asset") {
        if let Some((docs, _)) = &parsed[si] {
            for sc in docs.first().and_then(|d| d.body.get("m_Scenes")).map(|l| l.list()).unwrap_or(&[]) {
                let g = sc.get("guid").map(|g| g.text()).unwrap_or("");
                // Unity 4 (BTB1/BTB2) lists scenes by path only, no guid.
                let path = sc.get("path").map(|p| p.text()).unwrap_or("");
                let hit = if !g.is_empty() {
                    paths.iter().position(|p| p.2 == g && p.0.ends_with(".unity"))
                } else {
                    srcs.iter().find(|s| s.rel == path).and_then(|s| paths.iter().position(|p| p.2 == s.guid && p.0.ends_with(".unity")))
                };
                if let Some(e) = hit { scene_entries.push(e as u32); }
            }
        }
    }
    eprintln!("{} entries planned, {} scenes in build order", plans.len(), scene_entries.len());

    // ---- 4. convert
    struct Out {
        entry: Entry,
        notes: Vec<String>,
        stats: EncStats,
        unknown_scripts: Vec<String>,
        classes: Vec<(u32, String)>,
    }
    let max = max_tex;
    let outs: Vec<Out> = plans
        .par_iter()
        .enumerate()
        .map(|(ei, p)| {
            let (path, name, guid) = paths[ei].clone();
            let mut notes = Vec::new();
            let mut stats = EncStats::default();
            let mut unknown_scripts = Vec::new();
            let mut classes = Vec::new();
            let mk = |kind: u8, class_id: u16, data: Vec<u8>, deflate: bool| Entry { kind, class_id, path: path.clone(), name: name.clone(), guid: guid.clone(), data, deflate };
            let entry = match p {
                Plan::Objects { src, docs } => {
                    let (all, _) = parsed[*src].as_ref().unwrap();
                    let list: Vec<&Doc> = docs.iter().map(|d| &all[*d]).collect();
                    let res = Res { cx: &cx, guid: &srcs[*src].guid };
                    let (data, uk) = encode_objects(&list, &res, &mut stats);
                    unknown_scripts = uk;
                    for d in &list { classes.push((d.class_id, d.type_name.clone())); }
                    if list.iter().any(|d| d.class_id == 28) { notes.push(format!("{path}: embedded Texture2D doc kept as fields only (no pixels)")); }
                    mk(KIND_OBJECTS, list[0].class_id as u16, data, true)
                }
                Plan::BuiltinObjects { yaml, .. } => {
                    let body = yaml::parse_body(yaml).unwrap();
                    let Y::M(mut m) = body else { unreachable!() };
                    let (k, v) = m.remove(0);
                    let d = Doc { class_id: 21, file_id: 2100000, stripped: false, type_name: k, body: v };
                    let res = Res { cx: &cx, guid: BUILTIN_DEFAULT };
                    let (data, _) = encode_objects(&[&d], &res, &mut stats);
                    mk(KIND_OBJECTS, 21, data, true)
                }
                Plan::Mesh { src, doc } => {
                    let (all, _) = parsed[*src].as_ref().unwrap();
                    match mesh::convert(&name, &all[*doc].body) {
                        Ok((data, info)) => {
                            for w in info.warnings { notes.push(format!("mesh {path}: {w}")); }
                            mk(KIND_MESH, 43, data, true)
                        }
                        Err(e) => {
                            notes.push(format!("MESH FAILED {path}: {e}"));
                            mk(KIND_MESH, 43, mesh::quad().blob(&name), true)
                        }
                    }
                }
                Plan::BuiltinMesh { name: n, which } => {
                    let pr = match which { 0 => mesh::cube(), 1 => mesh::cylinder(), 2 => mesh::sphere(0.5, 24, 16, 0.0), 3 => mesh::capsule(), 4 => mesh::plane(), _ => mesh::quad() };
                    mk(KIND_MESH, 43, pr.blob(n), true)
                }
                Plan::Texture { src } => {
                    let s = &srcs[*src];
                    let bytes = std::fs::read(&s.abs).unwrap_or_default();
                    let (flags, aniso) = tex::meta_flags(meta_yaml(&s.abs).as_ref());
                    match tex::convert(&bytes, flags, aniso, max) {
                        Ok((data, ti)) => {
                            if ti.w != ti.ow || ti.h != ti.oh { notes.push(format!("texture {}: {}x{} -> {}x{}", s.rel, ti.ow, ti.oh, ti.w, ti.h)); }
                            notes.push(format!("texsize {} {}x{}", s.rel, ti.w, ti.h));
                            mk(KIND_TEXTURE, 28, data, true)
                        }
                        Err(e) => {
                            notes.push(format!("TEXTURE FAILED {}: {e}", s.rel));
                            mk(KIND_TEXTURE, 28, tex::white(0), false)
                        }
                    }
                }
                // Default-Particle comes from the game's own "unity default resources" (--defaults): a soft round
                // blob. White, it drew the Scythe's slash particles as solid white squares (user, 2026-12-16).
                Plan::BuiltinTexture { name } => match defaults.as_ref().filter(|_| *name == "Default-Particle").and_then(|f| tex::from_unity_defaults(f, name, tex::F_MIPS | tex::F_CLAMP_U | tex::F_CLAMP_V)) {
                    Some(d) => { notes.push(format!("builtin texture {name} from unity default resources")); mk(KIND_TEXTURE, 28, d, false) }
                    None => mk(KIND_TEXTURE, 28, tex::white(tex::F_CLAMP_U | tex::F_CLAMP_V), false),
                },
                Plan::Audio { src } => mk(KIND_AUDIO, 83, std::fs::read(&srcs[*src].abs).unwrap_or_default(), false),
                Plan::Raw { src } => {
                    let s = &srcs[*src];
                    let d = std::fs::read(&s.abs).unwrap_or_default();
                    mk(KIND_RAW, 49, d, true)
                }
                Plan::Shader { src } => {
                    let t = std::fs::read_to_string(&srcs[*src].abs).unwrap_or_default();
                    let n = t.lines().find_map(|l| l.trim().strip_prefix("Shader \"").and_then(|r| r.split('"').next()).map(|s| s.to_string())).unwrap_or(name.clone());
                    let mut w = W::default();
                    w.str(&n);
                    mk(KIND_SHADER, 48, w.b, false)
                }
                Plan::BuiltinShader { name: n } => {
                    let mut w = W::default();
                    w.str(n);
                    mk(KIND_SHADER, 48, w.b, false)
                }
            };
            Out { entry, notes, stats, unknown_scripts, classes }
        })
        .collect();

    // ---- 5. write + report
    let mut entries = Vec::with_capacity(outs.len());
    let mut kind_bytes: BTreeMap<u8, (u32, u64)> = BTreeMap::new();
    let (mut refs, mut missing) = (0u64, 0u64);
    let mut missing_list: BTreeMap<String, u32> = BTreeMap::new();
    let mut unknown: BTreeMap<String, u32> = BTreeMap::new();
    let mut class_counts: BTreeMap<(u32, String), u32> = BTreeMap::new();
    let mut notes = Vec::new();
    let mut texsizes = Vec::new();
    for o in outs {
        let k = kind_bytes.entry(o.entry.kind).or_default();
        k.0 += 1;
        k.1 += o.entry.data.len() as u64;
        refs += o.stats.refs;
        missing += o.stats.missing;
        for m in o.stats.missing_list { *missing_list.entry(m).or_default() += 1; }
        for u in o.unknown_scripts { *unknown.entry(u).or_default() += 1; }
        for c in o.classes { *class_counts.entry(c).or_default() += 1; }
        for n in o.notes {
            if n.starts_with("texsize ") { texsizes.push(n) } else { notes.push(n) }
        }
        entries.push(o.entry);
    }
    let pak = out.join(&pak_name);
    let (size, raw) = write_pack(&pak, &entries, &scene_entries).expect("write pack");
    // Stuff\ copied as is (glTF .glb / .dollData.json / audio are loaded by path at runtime).
    let mut stuff_bytes = 0u64;
    if let Some(st) = &stuff {
        let mut sf = Vec::new();
        walk(st, &mut sf);
        for p in sf {
            let rel = p.strip_prefix(st).unwrap();
            let dst = out.join("Stuff").join(rel);
            std::fs::create_dir_all(dst.parent().unwrap()).unwrap();
            stuff_bytes += std::fs::copy(&p, &dst).unwrap_or(0);
        }
    }
    let kn = |k: u8| match k { 1 => "objects", 2 => "mesh", 3 => "texture", 4 => "audio", 5 => "raw", 6 => "shader", _ => "?" };
    rep.add(format!("{pak_name}: {} entries, {:.1} MB on disk ({:.1} MB unpacked); Stuff/: {:.1} MB; total {:.1} MB", entries.len(), size as f64 / 1048576.0, raw as f64 / 1048576.0, stuff_bytes as f64 / 1048576.0, (size + stuff_bytes) as f64 / 1048576.0));
    for (k, (n, b)) in &kind_bytes { rep.add(format!("  {:8} {:5} entries {:8.1} MB unpacked", kn(*k), n, *b as f64 / 1048576.0)); }
    rep.add(format!("scenes in build order: {}", scene_entries.iter().map(|e| entries[*e as usize].name.clone()).collect::<Vec<_>>().join(", ")));
    rep.add(format!("references: {refs}, unresolved: {missing}"));
    for (m, n) in missing_list.iter().take(200) { rep.add(format!("  unresolved {m} x{n}")); }
    rep.add(format!("MonoBehaviours with unknown script: {}", unknown.values().sum::<u32>()));
    for (m, n) in &unknown { rep.add(format!("  unknown script {m} x{n}")); }
    rep.add("object docs by class:".into());
    for ((c, t), n) in &class_counts { rep.add(format!("  {c:5} {t:30} {n}")); }
    for n in &notes { rep.add(n.clone()); }
    texsizes.sort();
    for n in &texsizes { rep.add(n.clone()); }
    rep.add(format!("converted in {:.1}s", t0.elapsed().as_secs_f32()));
    let text = rep.lines.join("\n") + "\n";
    std::fs::write(out.join("pack_report.txt"), &text).unwrap();
    for l in rep.lines.iter().take(12) { println!("{l}"); }
    println!("report: {}", out.join("pack_report.txt").display());
}

/// Object docs -> objects blob (string table, then the objects).
fn encode_objects(docs: &[&Doc], res: &Res, stats: &mut EncStats) -> (Vec<u8>, Vec<String>) {
    let mut st = StrTab::default();
    let mut body = W::default();
    let mut unknown = Vec::new();
    body.u32(docs.len() as u32);
    for d in docs {
        body.u16(d.class_id as u16);
        body.u8(d.stripped as u8);
        body.i64(d.file_id);
        body.var(st.id(&d.type_name) as u64);
        let mut script = String::new();
        if d.class_id == 114 {
            if let Some((g, fid)) = d.body.get("m_Script").and_then(ref_of) {
                match res.script_name(&g, fid) {
                    Some(n) => script = n,
                    None => {
                        if fid != 0 { unknown.push(format!("{g} {fid}")); }
                    }
                }
            }
        }
        if script.is_empty() { body.var(0) } else { body.var(st.id(&script) as u64 + 1) }
        // Body: a map; m_Script is replaced by the class name.
        match &d.body {
            Y::M(m) => {
                body.u8(T_MAP);
                body.var(m.len() as u64);
                for (k, v) in m {
                    body.var(st.id(k) as u64);
                    if k == "m_Script" && d.class_id == 114 {
                        body.u8(T_STR);
                        body.var(st.id(&script) as u64);
                    } else {
                        encode_value(&mut body, &mut st, v, res, stats);
                    }
                }
            }
            other => encode_value(&mut body, &mut st, other, res, stats),
        }
    }
    let mut w = W::default();
    w.u32(st.list.len() as u32);
    for s in &st.list { w.str(s) }
    w.b.extend_from_slice(&body.b);
    (w.b, unknown)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn dll_script_file_ids() {
        // Values used by the game's scenes for these classes.
        assert_eq!(script_file_id("UnityEngine.UI.Image"), -765806418);
        assert_eq!(script_file_id("TMPro.TextMeshProUGUI"), 1453722849);
    }

    #[test]
    fn scalars_and_vectors() {
        struct NoRefs;
        impl Resolver for NoRefs {
            fn resolve(&self, _g: Option<&str>, _f: i64) -> Target { Target::Missing }
            fn script_name(&self, _g: &str, _f: i64) -> Option<String> { None }
        }
        let y = yaml::parse_body("a: 0\nb: 0.01\nc: '7'\nd: {x: 1, y: 2, z: 3}\ne: 1e-05\nf: -0\ng: Infinity\nh: 007\ni: {fileID: 0}\n").unwrap();
        let mut w = W::default();
        let mut st = StrTab::default();
        let mut stats = EncStats::default();
        encode_value(&mut w, &mut st, &y, &NoRefs, &mut stats);
        let b = &w.b;
        // map of 9
        assert_eq!(b[0], T_MAP);
        assert_eq!(b[1], 9);
        let tags: Vec<u8> = {
            // walk: key varint, then value tag; values are short here
            let mut out = Vec::new();
            let mut p = 2;
            for _ in 0..9 {
                p += 1; // key id (< 128)
                let t = b[p];
                out.push(t);
                p += 1 + match t {
                    T_INT => 1,
                    T_F32 => 4,
                    T_STR => 1,
                    T_VEC3 => 12,
                    T_NUMTEXT => 9,
                    T_NULL => 0,
                    _ => panic!("tag {t}"),
                };
            }
            out
        };
        assert_eq!(tags, vec![T_INT, T_F32, T_STR, T_VEC3, T_NUMTEXT, T_F32, T_NUMTEXT, T_NUMTEXT, T_NULL]);
    }

    #[test]
    fn half_floats() {
        assert_eq!(mesh::half(0x3c00), 1.0);
        assert_eq!(mesh::half(0xc000), -2.0);
        assert_eq!(mesh::half(0x3555), 0.33325195);
        assert_eq!(mesh::half(0x0000), 0.0);
    }
}
