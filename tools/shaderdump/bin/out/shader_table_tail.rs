// ---- (fixed part, from tools/shaderdump/shader_table_tail.rs)

/// The host shader that draws a Unity shader (by its full name, e.g. "Custom/NewWorld_Blended").
pub fn by_unity_name(name: &str) -> Option<&'static ShaderDef> {
    SHADERS.iter().find(|d| d.unity.iter().any(|u| *u == name))
}

pub fn by_id(id: u32) -> Option<&'static ShaderDef> { SHADERS.iter().find(|d| d.id == id) }

/// A material for `def` with the shader's Properties defaults and its pass render state. Textures start
/// empty (the host binds white); the asset converter fills the .mat values on top.
pub fn material(def: &'static ShaderDef) -> super::render::Material {
    let mut m = super::render::Material {
        shader: def.id,
        blend: def.blend,
        cull: def.cull,
        depth_write: def.zwrite,
        ztest_always: def.ztest_always,
        render_queue: def.queue,
        params: [[0.0; 4]; 16],
        slots: def.slots,
        tex_slots: def.tex_slots,
        ..Default::default()
    };
    for (n, v) in def.defaults {
        m.set_vector(n, glam::Vec4::from_array(*v));
    }
    m
}

/// Unity blend factors (UnityEngine.Rendering.BlendMode: 0 Zero, 1 One, 4 DstColor, 5 SrcAlpha,
/// 10 OneMinusSrcAlpha) to the host's blend states, for materials whose shader takes _SrcBlend/_DstBlend.
/// Pairs the host has no state for fall back to Alpha.
pub fn blend_from_factors(src: u32, dst: u32) -> Blend {
    match (src, dst) {
        (1, 0) => Blend::Opaque,
        (5, 10) => Blend::Alpha,
        (1, 10) => Blend::Premultiply,
        (5, 1) => Blend::Add,
        (1, 1) => Blend::AddOne,
        (4, 1) => Blend::DstColorOne,
        _ => Blend::Alpha,
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const HEADER: &str = include_str!("../../../host/shaders_game.h");

    fn decode(enc: u8) -> (usize, Option<usize>) {
        if enc < 16 { (enc as usize, None) } else { let k = (enc - 16) as usize; (k / 4, Some(k % 4)) }
    }

    #[test]
    fn ids_unique_and_in_range() {
        let mut seen = std::collections::HashSet::new();
        for d in SHADERS {
            assert!(d.id < NUM_SHADERS, "{}", d.name);
            assert!(seen.insert(d.id), "duplicate id {}", d.id);
            assert!(!d.unity.is_empty(), "{} has no Unity name", d.name);
        }
    }

    #[test]
    fn slots_do_not_overlap() {
        for d in SHADERS {
            let mut used = [[false; 4]; 16];
            for (n, enc) in d.slots {
                assert!(*enc < 16 + 64, "{} {}", d.name, n);
                let (s, l) = decode(*enc);
                for lane in 0..4 {
                    if l.map_or(true, |x| x == lane) {
                        assert!(!used[s][lane], "{}: {} overlaps", d.name, n);
                        used[s][lane] = true;
                    }
                }
            }
            for (n, u) in d.tex_slots { assert!(*u < 8, "{} {}", d.name, n); }
            for k in d.keywords { assert!(d.slots.iter().any(|(n, _)| n == k), "{} keyword {}", d.name, k); }
        }
    }

    /// The generated C header and this table must come from the same gen run: every slot here is the
    /// #define the GLSL reads.
    #[test]
    fn header_matches_table() {
        for d in SHADERS {
            let tag = format!("static const char jg_game_fs_{}[] =", d.id);
            let start = HEADER.find(&tag).unwrap_or_else(|| panic!("{} missing from shaders_game.h", d.name));
            let end = HEADER[start..].find("    ;").unwrap() + start;
            let src = &HEADER[start..end];
            for (n, enc) in d.slots {
                let (s, l) = decode(*enc);
                let want = if d.keywords.contains(n) {
                    format!("#define {} (u_params[{}].{} > 0.5)", n, s, ["x", "y", "z", "w"][l.unwrap()])
                } else {
                    match l {
                        None => format!("#define {} u_params[{}]\\n", n, s),
                        Some(l) => format!("#define {} u_params[{}].{}\\n", n, s, ["x", "y", "z", "w"][l]),
                    }
                };
                assert!(src.contains(&want), "{}: {} not in header", d.name, want);
            }
            for (n, u) in d.tex_slots {
                let want = format!("#define {} u_tex{}\\n", n, u);
                assert!(src.contains(&want), "{}: {}", d.name, want);
            }
        }
    }

    #[test]
    fn unity_names_resolve() {
        for d in SHADERS { for u in d.unity { assert_eq!(by_unity_name(u).unwrap().id, d.id); } }
        assert_eq!(by_unity_name("Custom/NewWorld_Blended").unwrap().id, NEW_WORLD_BLENDED);
    }

    /// The shaders' SH evaluation (lib_unity.glsl jg_sh9 before the gamma step) of the trilight probe:
    /// a flat ambient comes back as that colour (linear), a gradient is brighter up than down.
    #[test]
    fn trilight_sh_round_trip() {
        use super::super::render::{ambient_sh_trilight, gamma_to_linear};
        use glam::{Vec3, Vec4};
        let eval = |sh: &[Vec4; 7], n: Vec3| -> Vec3 {
            let n4 = n.extend(1.0);
            let b = Vec4::new(n.x * n.y, n.y * n.z, n.z * n.z, n.z * n.x);
            let c = Vec3::new(sh[0].dot(n4), sh[1].dot(n4), sh[2].dot(n4))
                + Vec3::new(sh[3].dot(b), sh[4].dot(b), sh[5].dot(b))
                + sh[6].truncate() * (n.x * n.x - n.y * n.y);
            c
        };
        let flat = Vec3::new(0.4, 0.3, 0.2);
        let sh = ambient_sh_trilight(flat, flat, flat);
        let want = Vec3::new(gamma_to_linear(0.4), gamma_to_linear(0.3), gamma_to_linear(0.2));
        for n in [Vec3::X, Vec3::Y, -Vec3::Y, Vec3::Z, Vec3::new(0.6, 0.0, 0.8)] {
            assert!((eval(&sh, n) - want).abs().max_element() < 0.01, "{n:?} {:?}", eval(&sh, n));
        }
        let sh = ambient_sh_trilight(Vec3::ONE, Vec3::splat(0.5), Vec3::ZERO);
        assert!(eval(&sh, Vec3::Y).x > eval(&sh, Vec3::X).x && eval(&sh, Vec3::X).x > eval(&sh, -Vec3::Y).x);
    }

    #[test]
    fn blend_factors() {
        assert_eq!(blend_from_factors(1, 0), Blend::Opaque);
        assert_eq!(blend_from_factors(5, 10), Blend::Alpha);
        assert_eq!(blend_from_factors(1, 10), Blend::Premultiply);
        assert_eq!(blend_from_factors(4, 1), Blend::DstColorOne);
    }

    #[test]
    fn material_gets_defaults() {
        for d in SHADERS {
            let m = material(d);
            for (n, v) in d.defaults {
                let (s, l) = decode(d.slots.iter().find(|(x, _)| x == n).unwrap().1);
                match l {
                    None => assert_eq!(m.params[s], *v, "{} {}", d.name, n),
                    Some(l) => assert_eq!(m.params[s][l], v[0], "{} {}", d.name, n),
                }
            }
        }
    }
}
