//! GLTFast.GltfImport (the version shipped with the game, decompiled to wip/skinning/ref/gltfast): loads a
//! .glb from bytes and instantiates its scene as GameObjects with MeshRenderer / SkinnedMeshRenderer.
//!
//! Followed from glTFast's code:
//! - Right-handed glTF -> Unity: positions/normals x negated, rotations (x, -y, -z, w), matrices S*M*S with
//!   S = diag(-1, 1, 1, 1) (ConvertMatricesJob), uv.y = 1 - v, triangle winding flipped (0, 2, 1).
//! - Primitives of a mesh that share the same attribute accessors (and morph targets) form one Unity Mesh with
//!   one submesh each; other clusters become extra GameObjects "<meshName>_<n>" under the node.
//! - NameImportMethod.OriginalUnique: names made unique among siblings ("Bone", "Bone_0", ...), empty names
//!   fall back to the mesh name, then "Node-<i>".
//! - InstantiationSettings defaults: SceneObjectCreation.WhenMultipleRootNodes (a "Scene" GameObject under the
//!   parent when the scene has more than one root node), SkinUpdateWhenOffscreen = true, layer 0.
//! - Skin root bone = skin.skeleton, else the lowest common ancestor of the joints (same quirky algorithm).
//! - Cameras: a disabled Camera on a child "<node>-Camera" rotated (0, 180, 0). Lights: the "_Orientation"
//!   child for non-point lights is made, but no Light component yet (engine has no Light type).
//! - Animations: none of Stuff/*.glb has any; glTF animations are converted to AnimationClips (Legacy
//!   Animation component, glTFast's default AnimationMethod.Legacy) by `animation::clip_from_gltf`.
//! - Default material generator (BuiltInMaterialGenerator): base color factor (as gamma) * base color texture
//!   * COLOR_0, alpha Mask -> cutoff, Blend -> alpha blend + queue 3000, doubleSided -> cull off.

use super::animation::{self, Animation, AnimationClip};
use super::gc::Gc;
use super::render::{shader, Blend, Camera, Material, Mesh, MeshRenderer, Texture};
use super::scene::{add_component, set_active, set_parent, GameObject, Transform};
use super::skinning::{BlendShape, BoneWeight, SkinnedMeshRenderer};
use glam::{Mat4, Quat, Vec3, Vec4};

/// GLTFast.ImportSettings (the fields the game sets).
#[derive(Clone, Copy, Debug)]
pub struct ImportSettings {
    pub generate_mip_maps: bool,
    pub anisotropic_filter_level: i32,
    pub node_name_method: NameImportMethod,
}
impl Default for ImportSettings {
    fn default() -> Self { ImportSettings { generate_mip_maps: false, anisotropic_filter_level: 1, node_name_method: NameImportMethod::Original } }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum NameImportMethod {
    Original,
    OriginalUnique,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum SceneObjectCreation {
    Never,
    Always,
    WhenMultipleRootNodes,
}

/// GLTFast.InstantiationSettings.
#[derive(Clone, Copy, Debug)]
pub struct InstantiationSettings {
    pub layer: i32,
    pub skin_update_when_offscreen: bool,
    pub scene_object_creation: SceneObjectCreation,
}
impl Default for InstantiationSettings {
    fn default() -> Self { InstantiationSettings { layer: 0, skin_update_when_offscreen: true, scene_object_creation: SceneObjectCreation::WhenMultipleRootNodes } }
}

/// What a material generator gets to see of a glTF material.
#[derive(Clone, Debug)]
pub struct GltfMaterial {
    pub name: Option<String>,
    pub base_color: Vec4,
    pub base_color_texture: Option<usize>,
    pub alpha_mode: AlphaMode,
    pub alpha_cutoff: f32,
    pub double_sided: bool,
    pub unlit: bool,
    pub emissive: Vec3,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum AlphaMode {
    Opaque,
    Mask,
    Blend,
}

/// GLTFast.Materials.IMaterialGenerator.
pub trait MaterialGenerator {
    fn generate_material(&self, m: &GltfMaterial, textures: &[Option<Gc<Texture>>]) -> Gc<Material>;
    fn get_default_material(&self) -> Gc<Material>;
}

/// The game's MatGenOverride: every material is the given one.
pub struct MatGenOverride {
    pub mat: Gc<Material>,
}
impl MaterialGenerator for MatGenOverride {
    fn generate_material(&self, _m: &GltfMaterial, _t: &[Option<Gc<Texture>>]) -> Gc<Material> { self.mat.clone() }
    fn get_default_material(&self) -> Gc<Material> { self.mat.clone() }
}

pub const GLTF_SLOTS: &[(&str, u8)] = &[("_Color", 0), ("baseColorFactor", 0), ("_BaseColor", 0), ("_Cutoff", 1), ("alphaCutoff", 1)];
pub const GLTF_TEX_SLOTS: &[(&str, u8)] = &[("_MainTex", 0), ("baseColorTexture", 0), ("_BaseMap", 0)];

/// glTFast's BuiltInMaterialGenerator, onto the GLTF_LIT host shader.
pub struct BuiltInMaterialGenerator;
impl MaterialGenerator for BuiltInMaterialGenerator {
    fn generate_material(&self, m: &GltfMaterial, textures: &[Option<Gc<Texture>>]) -> Gc<Material> {
        let mut mat = gltf_material_base();
        mat.name = m.name.clone().unwrap_or_default();
        // material.SetVector(BaseColor, baseColorLinear.gamma)
        let c = m.base_color;
        mat.params[0] = [linear_to_gamma(c.x), linear_to_gamma(c.y), linear_to_gamma(c.z), c.w];
        if let Some(t) = m.base_color_texture { mat.textures[0] = textures.get(t).cloned().flatten(); }
        match m.alpha_mode {
            AlphaMode::Opaque => {}
            AlphaMode::Mask => { mat.params[1][0] = m.alpha_cutoff; mat.render_queue = 2450; }
            AlphaMode::Blend => { mat.blend = Blend::Alpha; mat.depth_write = false; mat.render_queue = 3000; }
        }
        if m.double_sided { mat.cull = 0; }
        Gc::new(mat)
    }
    fn get_default_material(&self) -> Gc<Material> {
        let mut m = gltf_material_base();
        m.name = "glTF-Default-Material".into();
        Gc::new(m)
    }
}

fn gltf_material_base() -> Material {
    let mut m = Material { shader: shader::GLTF_LIT, slots: GLTF_SLOTS, tex_slots: GLTF_TEX_SLOTS, ..Default::default() };
    m.params[1] = [0.0; 4];
    m
}

/// Unity Mathf.LinearToGammaSpace.
pub fn linear_to_gamma(v: f32) -> f32 {
    if v <= 0.0 { 0.0 } else if v <= 0.0031308 { 12.92 * v } else if v < 1.0 { 1.055 * v.powf(0.4166667) - 0.055 } else { v.powf(0.45454545) }
}

/// One Unity mesh made from a cluster of primitives.
pub struct Primitive {
    pub mesh: Gc<Mesh>,
    /// glTF material index per submesh (-1 = default material).
    pub material_indices: Vec<i32>,
    pub skinned: bool,
}

pub struct NodeInfo {
    pub name: Option<String>,
    pub children: Vec<usize>,
    pub mesh: Option<usize>,
    pub skin: Option<usize>,
    pub camera: Option<(f32, f32, f32)>,
    pub light_is_point: Option<bool>,
    pub position: Vec3,
    pub rotation: Quat,
    pub scale: Vec3,
}

pub struct SkinInfo {
    pub joints: Vec<usize>,
    pub skeleton: Option<usize>,
    pub bindposes: Vec<Mat4>,
}

/// GLTFast.GltfImport.
pub struct GltfImport {
    generator: Box<dyn MaterialGenerator>,
    pub settings: ImportSettings,
    pub nodes: Vec<NodeInfo>,
    pub node_names: Option<Vec<String>>,
    pub parent_index: Vec<i32>,
    pub skins: Vec<SkinInfo>,
    /// Per glTF mesh: its Unity meshes (clusters), in glTFast's order.
    pub meshes: Vec<Vec<Primitive>>,
    pub mesh_names: Vec<Option<String>>,
    pub mesh_weights: Vec<Option<Vec<f32>>>,
    pub textures: Vec<Option<Gc<Texture>>>,
    pub materials: Vec<Gc<Material>>,
    pub default_material: Option<Gc<Material>>,
    pub scenes: Vec<(Option<String>, Vec<usize>)>,
    pub main_scene: Option<usize>,
    pub animation_clips: Vec<Gc<AnimationClip>>,
    pub loaded: bool,
}

impl GltfImport {
    /// `new GltfImport(null, null, materialGenerator)` (None = the built-in generator).
    pub fn new(material_generator: Option<Box<dyn MaterialGenerator>>) -> Self {
        GltfImport {
            generator: material_generator.unwrap_or_else(|| Box::new(BuiltInMaterialGenerator)),
            settings: ImportSettings::default(),
            nodes: Vec::new(),
            node_names: None,
            parent_index: Vec::new(),
            skins: Vec::new(),
            meshes: Vec::new(),
            mesh_names: Vec::new(),
            mesh_weights: Vec::new(),
            textures: Vec::new(),
            materials: Vec::new(),
            default_material: None,
            scenes: Vec::new(),
            main_scene: None,
            animation_clips: Vec::new(),
            loaded: false,
        }
    }

    /// `await gltf.Load(uri, settings)` for a file path (std::fs; on wasm through the host's WASI preopen,
    /// so paths are relative to the data root, e.g. "/Stuff/Characters/kirbo.glb").
    pub fn load_file(&mut self, path: &str, settings: ImportSettings) -> bool {
        match std::fs::read(path) {
            Ok(b) => self.load(&b, settings),
            Err(e) => { crate::warn!("glTF: cannot read {path}: {e}"); false }
        }
    }

    /// `gltf.Load` from the bytes of a .glb (or a .gltf with embedded data: URIs are not resolved).
    pub fn load(&mut self, bytes: &[u8], settings: ImportSettings) -> bool {
        match self.load_inner(bytes, settings) {
            Ok(()) => { self.loaded = true; true }
            Err(e) => { crate::warn!("glTF load failed: {e}"); false }
        }
    }

    fn load_inner(&mut self, bytes: &[u8], settings: ImportSettings) -> Result<(), String> {
        let g = gltf::Gltf::from_slice(bytes).map_err(|e| e.to_string())?;
        let doc = &g.document;
        let blob = g.blob.as_deref();
        let buffers: Vec<Option<&[u8]>> = doc
            .buffers()
            .map(|b| match b.source() {
                gltf::buffer::Source::Bin => blob,
                gltf::buffer::Source::Uri(_) => None,
            })
            .collect();
        let get = |b: gltf::Buffer| buffers.get(b.index()).copied().flatten();
        let mut settings = settings;
        if doc.animations().count() > 0 { settings.node_name_method = NameImportMethod::OriginalUnique; }
        self.settings = settings;

        // Textures (by texture index; each decoded image once).
        let mut images: Vec<Option<Gc<Texture>>> = Vec::new();
        for img in doc.images() {
            let t = match img.source() {
                gltf::image::Source::View { view, mime_type } => {
                    let data = get(view.buffer()).and_then(|d| d.get(view.offset()..view.offset() + view.length()));
                    data.and_then(|d| decode_image(d, mime_type).map(|(w, h, px)| Texture::from_rgba(img.name().unwrap_or(""), w, h, &px, settings.generate_mip_maps, false)))
                }
                gltf::image::Source::Uri { .. } => None,
            };
            if t.is_none() { crate::warn!("glTF: image {} not decoded", img.index()); }
            images.push(t);
        }
        self.textures = doc.textures().map(|t| images.get(t.source().index()).cloned().flatten()).collect();

        // Materials.
        self.materials = doc
            .materials()
            .map(|m| {
                let pbr = m.pbr_metallic_roughness();
                let gm = GltfMaterial {
                    name: m.name().map(|s| s.to_string()),
                    base_color: Vec4::from_array(pbr.base_color_factor()),
                    base_color_texture: pbr.base_color_texture().map(|i| i.texture().index()),
                    alpha_mode: match m.alpha_mode() {
                        gltf::material::AlphaMode::Opaque => AlphaMode::Opaque,
                        gltf::material::AlphaMode::Mask => AlphaMode::Mask,
                        gltf::material::AlphaMode::Blend => AlphaMode::Blend,
                    },
                    alpha_cutoff: m.alpha_cutoff().unwrap_or(0.5),
                    double_sided: m.double_sided(),
                    unlit: m.unlit(),
                    emissive: Vec3::from_array(m.emissive_factor()),
                };
                self.generator.generate_material(&gm, &self.textures)
            })
            .collect();

        // Meshes: cluster primitives by attribute accessors (glTFast MeshPrimitive.Equals).
        self.meshes.clear();
        self.mesh_names.clear();
        self.mesh_weights.clear();
        for mesh in doc.meshes() {
            let mut clusters: Vec<(Vec<(String, usize)>, Vec<gltf::Primitive>)> = Vec::new();
            for p in mesh.primitives() {
                let mut key: Vec<(String, usize)> = p.attributes().map(|(s, a)| (format!("{s:?}"), a.index())).collect();
                key.sort();
                for (ti, t) in p.morph_targets().enumerate() {
                    for (n, a) in [("P", t.positions()), ("N", t.normals()), ("T", t.tangents())] {
                        if let Some(a) = a { key.push((format!("target{ti}{n}"), a.index())); }
                    }
                }
                match clusters.iter_mut().find(|c| c.0 == key) {
                    Some(c) => c.1.push(p),
                    None => clusters.push((key, vec![p])),
                }
            }
            let mut prims = Vec::new();
            for (_, ps) in clusters {
                prims.push(build_mesh(mesh.name(), &ps, &buffers)?);
            }
            self.meshes.push(prims);
            self.mesh_names.push(mesh.name().map(|s| s.to_string()));
            self.mesh_weights.push(mesh.weights().map(|w| w.to_vec()));
        }

        // Nodes.
        self.nodes = doc
            .nodes()
            .map(|n| {
                let (position, rotation, scale) = node_transform(&n.transform());
                NodeInfo {
                    name: n.name().map(|s| s.to_string()),
                    children: n.children().map(|c| c.index()).collect(),
                    mesh: n.mesh().map(|m| m.index()),
                    skin: n.skin().map(|s| s.index()),
                    camera: n.camera().and_then(|c| match c.projection() {
                        gltf::camera::Projection::Perspective(p) => Some((p.yfov(), p.znear(), p.zfar().unwrap_or(1000.0))),
                        gltf::camera::Projection::Orthographic(o) => Some((0.0, o.znear(), o.zfar())),
                    }),
                    light_is_point: n.light().map(|l| matches!(l.kind(), gltf::khr_lights_punctual::Kind::Point)),
                    position,
                    rotation,
                    scale,
                }
            })
            .collect();
        self.parent_index = vec![-1; self.nodes.len()];
        for (j, n) in self.nodes.iter().enumerate() {
            for &c in &n.children { self.parent_index[c] = j as i32; }
        }
        self.scenes = doc.scenes().map(|s| (s.name().map(|x| x.to_string()), s.nodes().map(|n| n.index()).collect())).collect();
        self.main_scene = doc.default_scene().map(|s| s.index()).or(if self.scenes.is_empty() { None } else { Some(0) });

        // Skins.
        self.skins = doc
            .skins()
            .map(|s| {
                let joints: Vec<usize> = s.joints().map(|j| j.index()).collect();
                let r = s.reader(get);
                let bindposes: Vec<Mat4> = match r.read_inverse_bind_matrices() {
                    Some(it) => it.map(|m| convert_matrix(&Mat4::from_cols_array_2d(&m))).collect(),
                    None => vec![Mat4::IDENTITY; joints.len()],
                };
                SkinInfo { joints, skeleton: s.skeleton().map(|n| n.index()), bindposes }
            })
            .collect();

        self.node_names = if settings.node_name_method == NameImportMethod::OriginalUnique { Some(self.create_unique_names()) } else { None };
        if self.skins.iter().any(|s| s.skeleton.is_none()) {
            for si in 0..self.skins.len() {
                if self.skins[si].skeleton.is_none() {
                    let lca = lowest_common_ancestor(&self.skins[si].joints, &self.parent_index);
                    self.skins[si].skeleton = if lca >= 0 { Some(lca as usize) } else { None };
                }
            }
        }
        // glTFast's GetDefaultMaterial is created once per import.
        self.default_material = Some(self.generator.get_default_material());
        self.animation_clips = doc.animations().filter_map(|a| animation::clip_from_gltf(&a, &buffers, self.node_names.as_deref(), &self.parent_index)).collect();
        Ok(())
    }

    fn create_unique_names(&self) -> Vec<String> {
        let mut names: Vec<Option<String>> = vec![None; self.nodes.len()];
        let mut set: Vec<String> = Vec::new();
        for n in &self.nodes {
            if n.children.is_empty() { continue; }
            set.clear();
            for &c in &n.children { names[c] = Some(self.unique_node_name(c, &mut set)); }
        }
        for (_, roots) in &self.scenes {
            set.clear();
            for &r in roots { names[r] = Some(self.unique_node_name(r, &mut set)); }
        }
        names.into_iter().enumerate().map(|(i, n)| n.unwrap_or_else(|| self.unique_node_name(i, &mut Vec::new()))).collect()
    }

    fn unique_node_name(&self, i: usize, exclude: &mut Vec<String>) -> String {
        let n = &self.nodes[i];
        let mut text = n.name.clone().filter(|s| !s.trim().is_empty());
        if text.is_none() {
            if let Some(m) = n.mesh { text = self.mesh_names[m].clone().filter(|s| !s.trim().is_empty()); }
        }
        let text = text.unwrap_or_else(|| format!("Node-{i}"));
        if exclude.contains(&text) {
            let mut k = 0;
            loop {
                let t2 = format!("{text}_{k}");
                k += 1;
                if !exclude.contains(&t2) { exclude.push(t2.clone()); return t2; }
            }
        }
        exclude.push(text.clone());
        text
    }

    /// `await gltf.InstantiateMainSceneAsync(parent)`.
    pub fn instantiate_main_scene(&self, parent: &Gc<Transform>) -> bool {
        match self.main_scene {
            Some(s) => self.instantiate_scene(parent, s, InstantiationSettings::default()),
            None => false,
        }
    }

    /// GltfImport.InstantiateSceneAsync with a GameObjectInstantiator.
    pub fn instantiate_scene(&self, parent: &Gc<Transform>, scene: usize, st: InstantiationSettings) -> bool {
        if !self.loaded || scene >= self.scenes.len() { return false; }
        let (sname, roots) = &self.scenes[scene];
        // BeginScene
        let scene_t = if st.scene_object_creation == SceneObjectCreation::Never || (st.scene_object_creation == SceneObjectCreation::WhenMultipleRootNodes && roots.len() == 1) {
            parent.clone()
        } else {
            let go = GameObject::new(sname.as_deref().unwrap_or("Scene"));
            go.clone().layer = st.layer;
            set_parent(&go.transform, Some(parent), false);
            go.transform.clone()
        };
        // AddAnimation (Legacy: an Animation component on the scene object with every clip).
        if !self.animation_clips.is_empty() {
            let mut a = Animation::new();
            a.clips = self.animation_clips.clone();
            a.clip = self.animation_clips.first().cloned();
            add_component(&scene_t.game_object(), a);
        }
        let mut gos: Vec<Option<Gc<GameObject>>> = vec![None; self.nodes.len()];
        // CreateHierarchy (depth first).
        fn create(imp: &GltfImport, i: usize, parent: Option<usize>, scene_t: &Gc<Transform>, gos: &mut Vec<Option<Gc<GameObject>>>, layer: i32) {
            let n = &imp.nodes[i];
            let go = GameObject::new("New Game Object");
            set_active(&go, parent.is_some());
            {
                let mut t = go.transform.clone();
                t.local_scale = n.scale;
                t.local_position = n.position;
                t.local_rotation = n.rotation;
            }
            go.clone().layer = layer;
            let pt = match parent { Some(p) => gos[p].as_ref().unwrap().transform.clone(), None => scene_t.clone() };
            set_parent(&go.transform, Some(&pt), false);
            gos[i] = Some(go);
            for &c in &n.children { create(imp, c, Some(i), scene_t, gos, layer); }
        }
        for &r in roots { create(self, r, None, &scene_t, &mut gos, st.layer); }
        // PopulateHierarchy.
        fn populate(imp: &GltfImport, i: usize, gos: &Vec<Option<Gc<GameObject>>>, st: &InstantiationSettings) {
            let n = &imp.nodes[i];
            let go = gos[i].clone().unwrap();
            let mut text: Option<String> = match &imp.node_names { Some(v) => Some(v[i].clone()), None => n.name.clone() };
            if let Some(mi) = n.mesh {
                for (num2, prim) in imp.meshes[mi].iter().enumerate() {
                    let text2 = if prim.mesh.name.is_empty() { None } else { Some(prim.mesh.name.clone()) };
                    if text.is_none() { text = text2.clone(); }
                    let mut joints: Option<(Vec<usize>, Option<usize>)> = None;
                    if prim.skinned {
                        match n.skin {
                            Some(si) => {
                                let s = &imp.skins[si];
                                prim.mesh.clone().bindposes = s.bindposes.clone();
                                joints = Some((s.joints.clone(), s.skeleton));
                            }
                            None => crate::warn!("glTF: skinned mesh without skin on node {i}"),
                        }
                    }
                    let mesh_name = if num2 > 0 { format!("{}_{}", text2.as_deref().unwrap_or("Primitive"), num2) } else { text2.unwrap_or_else(|| "Primitive".into()) };
                    let target = if num2 == 0 {
                        go.clone()
                    } else {
                        let g = GameObject::new(&mesh_name);
                        set_parent(&g.transform, Some(&go.transform), false);
                        g.clone().layer = st.layer;
                        g
                    };
                    let mats: Vec<Gc<Material>> = prim
                        .material_indices
                        .iter()
                        .map(|&k| if k >= 0 { imp.materials.get(k as usize).cloned() } else { None }.unwrap_or_else(|| imp.default_material()))
                        .collect();
                    let has_shapes = !prim.mesh.blend_shapes.is_empty();
                    if joints.is_none() && !has_shapes {
                        let mut r = MeshRenderer::new(prim.mesh.clone(), mats[0].clone());
                        r.materials = mats;
                        add_component(&target, r);
                    } else {
                        let mut r = SkinnedMeshRenderer::new(Some(prim.mesh.clone()), mats);
                        r.update_when_offscreen = st.skin_update_when_offscreen;
                        if let Some((js, root)) = joints {
                            r.bones = js.iter().map(|&j| gos[j].as_ref().map(|g| g.transform.clone())).collect();
                            if let Some(rt) = root { r.root_bone = gos[rt].as_ref().map(|g| g.transform.clone()); }
                        }
                        if let Some(w) = &imp.mesh_weights[mi] {
                            for (j, v) in w.iter().enumerate() { r.set_blend_shape_weight(j, *v); }
                        }
                        add_component(&target, r);
                    }
                }
            }
            go.clone().name = text.unwrap_or_else(|| format!("Node-{i}"));
            if let Some((yfov, near, far)) = n.camera {
                let cname = format!("{}-Camera", go.name);
                let cg = GameObject::new(&cname);
                cg.clone().layer = st.layer;
                set_parent(&cg.transform, Some(&go.transform), false);
                cg.transform.clone().local_rotation = super::umath3::euler(Vec3::new(0.0, 180.0, 0.0));
                let mut c = Camera::new();
                c.base.enabled = false;
                let ls = go.transform.lossy_scale();
                let s = (ls.x + ls.y + ls.y) / 3.0;
                if yfov > 0.0 { c.fov = yfov * 57.29578; }
                c.near = near * s;
                c.far = far * s;
                add_component(&cg, c);
            }
            if let Some(point) = n.light_is_point {
                if !point {
                    let lg = GameObject::new(&format!("{}_Orientation", go.name));
                    set_parent(&lg.transform, Some(&go.transform), false);
                    lg.transform.clone().local_rotation = super::umath3::euler(Vec3::new(0.0, 180.0, 0.0));
                }
            }
            for &c in &n.children { populate(imp, c, gos, st); }
        }
        for &r in roots { populate(self, r, &gos, &st); }
        // EndScene
        for &r in roots { if let Some(g) = &gos[r] { set_active(g, true); } }
        true
    }

    fn default_material(&self) -> Gc<Material> {
        match &self.default_material {
            Some(m) => m.clone(),
            None => self.generator.get_default_material(),
        }
    }

    /// Counts for reports: (nodes, unity meshes, skins, skinned unity meshes).
    pub fn counts(&self) -> (usize, usize, usize, usize) {
        let um: usize = self.meshes.iter().map(|m| m.len()).sum();
        let sk: usize = self.meshes.iter().flatten().filter(|p| p.skinned).count();
        (self.nodes.len(), um, self.skins.len(), sk)
    }
}

/// Node TRS in Unity space (NodeExtension.GetTransform).
pub fn node_transform(t: &gltf::scene::Transform) -> (Vec3, Quat, Vec3) {
    match t {
        gltf::scene::Transform::Matrix { matrix } => {
            let m = convert_matrix(&Mat4::from_cols_array_2d(matrix));
            let (s, r, p) = m.to_scale_rotation_translation();
            (p, r, s)
        }
        gltf::scene::Transform::Decomposed { translation: p, rotation: r, scale: s } => {
            (Vec3::new(-p[0], p[1], p[2]), Quat::from_xyzw(r[0], -r[1], -r[2], r[3]), Vec3::from_array(*s))
        }
    }
}

/// ConvertMatricesJob: S * M * S with S = diag(-1, 1, 1, 1).
pub fn convert_matrix(m: &Mat4) -> Mat4 {
    let mut c = m.to_cols_array_2d();
    c[0][1] = -c[0][1];
    c[0][2] = -c[0][2];
    c[1][0] = -c[1][0];
    c[2][0] = -c[2][0];
    c[3][0] = -c[3][0];
    Mat4::from_cols_array_2d(&c)
}

/// GltfImport.GetLowestCommonAncestorNode, as written (returns -1 when the joints have no common root).
pub fn lowest_common_ancestor(nodes: &[usize], parent: &[i32]) -> i32 {
    let mut chain: Option<Vec<i32>> = None;
    let mut common = -1i32;
    for &node in nodes {
        let mut list: Vec<i32> = Vec::new();
        let mut num = node as i32;
        let mut hit = false;
        while num >= 0 {
            if num == common { hit = true; break; }
            list.insert(0, num);
            num = parent[num as usize];
        }
        if hit { continue; }
        match &mut chain {
            None => chain = Some(list),
            Some(ch) => {
                let n2 = ch.len().min(list.len());
                for i in 0..n2 {
                    if ch[i] != list[i] {
                        if i > 0 { ch.truncate(i); break; }
                        return -1;
                    }
                }
            }
        }
        common = *chain.as_ref().unwrap().last().unwrap();
    }
    common
}

fn build_mesh(name: Option<&str>, prims: &[gltf::Primitive], bufs: &[Option<&[u8]>]) -> Result<Primitive, String> {
    let get = |b: gltf::Buffer| bufs.get(b.index()).copied().flatten();
    let p0 = &prims[0];
    let r = p0.reader(get);
    let pos: Vec<Vec3> = r.read_positions().ok_or("primitive without POSITION")?.map(|p| Vec3::new(-p[0], p[1], p[2])).collect();
    let n = pos.len();
    let normals: Vec<Vec3> = r.read_normals().map(|it| it.map(|p| Vec3::new(-p[0], p[1], p[2])).collect()).unwrap_or_default();
    let uv: Vec<[f32; 2]> = r.read_tex_coords(0).map(|t| t.into_f32().map(|u| [u[0], 1.0 - u[1]]).collect()).unwrap_or_default();
    let colors: Vec<Vec4> = r.read_colors(0).map(|c| c.into_rgba_f32().map(Vec4::from_array).collect()).unwrap_or_default();
    let joints: Option<Vec<[u16; 4]>> = r.read_joints(0).map(|j| j.into_u16().collect());
    let weights: Option<Vec<[f32; 4]>> = r.read_weights(0).map(|w| w.into_f32().collect());
    let skinned = joints.is_some();
    let mut mesh = Mesh::default();
    mesh.name = name.unwrap_or("").to_string();
    mesh.vertices = pos;
    mesh.normals = normals;
    mesh.uv = uv;
    mesh.colors = colors;
    if let Some(j) = &joints {
        let w = weights.unwrap_or_else(|| vec![[1.0, 0.0, 0.0, 0.0]; n]);
        mesh.bone_weights = (0..n)
            .map(|i| {
                let ji = j.get(i).copied().unwrap_or([0; 4]);
                BoneWeight::from_arrays([ji[0] as i32, ji[1] as i32, ji[2] as i32, ji[3] as i32], w.get(i).copied().unwrap_or([0.0; 4]))
            })
            .collect();
    }
    // Morph targets -> blend shapes (one frame at 100; names from mesh extras are not read).
    for (ti, t) in r.read_morph_targets().enumerate() {
        let (dp, dn, _dt) = t;
        mesh.blend_shapes.push(BlendShape {
            name: format!("{ti}"),
            frame_weight: 100.0,
            delta_vertices: dp.map(|it| it.map(|p| Vec3::new(-p[0], p[1], p[2])).collect()).unwrap_or_default(),
            delta_normals: dn.map(|it| it.map(|p| Vec3::new(-p[0], p[1], p[2])).collect()).unwrap_or_default(),
        });
    }
    let mut mats = Vec::new();
    for (si, p) in prims.iter().enumerate() {
        let r = p.reader(get);
        let idx: Vec<u32> = match r.read_indices() {
            Some(i) => i.into_u32().collect(),
            None => (0..n as u32).collect(),
        };
        let tris: Vec<u32> = match p.mode() {
            gltf::mesh::Mode::Triangles => idx.chunks_exact(3).flat_map(|t| [t[0], t[2], t[1]]).collect(),
            gltf::mesh::Mode::TriangleStrip => {
                let mut o = Vec::new();
                for k in 2..idx.len() {
                    let (a, b, c) = if k % 2 == 0 { (idx[k - 2], idx[k - 1], idx[k]) } else { (idx[k - 1], idx[k - 2], idx[k]) };
                    o.extend_from_slice(&[a, c, b]);
                }
                o
            }
            gltf::mesh::Mode::TriangleFan => {
                let mut o = Vec::new();
                for k in 2..idx.len() { o.extend_from_slice(&[idx[0], idx[k], idx[k - 1]]); }
                o
            }
            m => { crate::warn!("glTF: primitive mode {m:?} drawn as nothing"); Vec::new() }
        };
        mesh.set_triangles(tris, si);
        mats.push(p.material().index().map(|i| i as i32).unwrap_or(-1));
    }
    if mesh.normals.is_empty() { mesh.recalculate_normals(); }
    mesh.recalculate_bounds();
    mesh.mark_dirty();
    Ok(Primitive { mesh: Gc::new(mesh), material_indices: mats, skinned })
}

/// PNG / JPEG -> RGBA8 rows bottom-up (Unity's Texture2D.LoadImage layout: row 0 = bottom of the image,
/// which with glTFast's uv.y = 1 - v gives the glTF mapping).
pub fn decode_image(data: &[u8], mime: &str) -> Option<(u32, u32, Vec<u8>)> {
    let (w, h, px) = decode_image_top_down(data, mime)?;
    let row = w as usize * 4;
    let mut out = Vec::with_capacity(px.len());
    for y in (0..h as usize).rev() { out.extend_from_slice(&px[y * row..(y + 1) * row]); }
    Some((w, h, out))
}

/// PNG / JPEG -> RGBA8 rows top-down (file order).
pub fn decode_image_top_down(data: &[u8], mime: &str) -> Option<(u32, u32, Vec<u8>)> {
    let is_png = mime == "image/png" || data.starts_with(&[0x89, b'P', b'N', b'G']);
    if is_png {
        let mut dec = png::Decoder::new(data);
        dec.set_transformations(png::Transformations::EXPAND | png::Transformations::STRIP_16);
        let mut rd = dec.read_info().ok()?;
        let mut buf = vec![0u8; rd.output_buffer_size()];
        let info = rd.next_frame(&mut buf).ok()?;
        let (w, h) = (info.width, info.height);
        let px = &buf[..info.buffer_size()];
        let out: Vec<u8> = match info.color_type {
            png::ColorType::Rgba => px.to_vec(),
            png::ColorType::Rgb => px.chunks_exact(3).flat_map(|c| [c[0], c[1], c[2], 255]).collect(),
            png::ColorType::Grayscale => px.iter().flat_map(|&g| [g, g, g, 255]).collect(),
            png::ColorType::GrayscaleAlpha => px.chunks_exact(2).flat_map(|c| [c[0], c[0], c[0], c[1]]).collect(),
            png::ColorType::Indexed => return None,
        };
        return Some((w, h, out));
    }
    let mut dec = jpeg_decoder::Decoder::new(data);
    let px = dec.decode().ok()?;
    let info = dec.info()?;
    let (w, h) = (info.width as u32, info.height as u32);
    let out: Vec<u8> = match info.pixel_format {
        jpeg_decoder::PixelFormat::RGB24 => px.chunks_exact(3).flat_map(|c| [c[0], c[1], c[2], 255]).collect(),
        jpeg_decoder::PixelFormat::L8 => px.iter().flat_map(|&g| [g, g, g, 255]).collect(),
        _ => return None,
    };
    Some((w, h, out))
}
