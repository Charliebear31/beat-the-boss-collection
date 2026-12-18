// Shader sources shared by the PC host (GLSL 330) and, through CafeGLSL, the Wii U host.
// Each game shader family is one fragment shader over a common vertex shader.
// Uniforms (same on both hosts): u_proj, u_view (mat4), u_model[3] (rows of the 3x4 model matrix),
// u_params[16] (material vec4s), u_globals[JG_NUM_GLOBALS] (core/src/engine/render.rs Globals::to_array,
// layout in host/glsl/lib_unity.glsl), samplers u_tex0..7.
// The game's own shaders are generated into shaders_game.h (from host/glsl/*.glsl); this file keeps the
// DEV shaders 0, 1, 3, 4 and picks the source per id (jg_fs_source / jg_vs_source).
#pragma once

#define JG_NUM_GLOBALS 32

#define JG_GLSL_COMMON                                                                         \
    "uniform mat4 u_proj;\n"                                                                   \
    "uniform mat4 u_view;\n"                                                                   \
    "uniform vec4 u_model[3];\n"                                                               \
    "uniform vec4 u_params[16];\n"                                                             \
    "uniform vec4 u_globals[32];\n"

static const char* const jg_vs_common =
    JG_GLSL_COMMON
    "in vec3 a_pos;\n"
    "in vec3 a_normal;\n"
    "in vec2 a_uv;\n"
    "in vec4 a_color;\n"
    "out vec3 v_world;\n"
    "out vec3 v_normal;\n"
    "out vec2 v_uv;\n"
    "out vec4 v_color;\n"
    "void main() {\n"
    "  vec4 p = vec4(a_pos, 1.0);\n"
    "  vec3 w = vec3(dot(u_model[0], p), dot(u_model[1], p), dot(u_model[2], p));\n"
    "  vec3 n = vec3(dot(u_model[0].xyz, a_normal), dot(u_model[1].xyz, a_normal), dot(u_model[2].xyz, a_normal));\n"
    "  v_world = w;\n"
    "  v_normal = n;\n"
    "  v_uv = a_uv;\n"
    "  v_color = a_color;\n"
    "  gl_Position = u_proj * (u_view * vec4(w, 1.0));\n"
    "}\n";

// DEV fog for the DEV shaders (the game shaders use lib_skyfog.glsl): distance fog to the horizon colour
// with the Sky Fog distances (u_globals[18].w lin start, [19].x lin range, [18].y density, [18].z offset).
#define JG_GLSL_FOG                                                                            \
    "vec3 jg_fog(vec3 c, vec3 world, vec3 cam) {\n"                                            \
    "  float d = length(world - cam);\n"                                                       \
    "  float lin = clamp((d - u_globals[18].w) / max(u_globals[19].x, 1.0), 0.0, 1.0);\n"      \
    "  float ex = 1.0 - exp(-max(d + u_globals[18].z, 0.0) * u_globals[18].y);\n"              \
    "  return mix(c, u_globals[6].rgb, max(lin, ex));\n"                                       \
    "}\n"

#define JG_FS_HEAD                                                                             \
    JG_GLSL_COMMON                                                                             \
    "uniform sampler2D u_tex0;\n"                                                              \
    "uniform sampler2D u_tex1;\n"                                                              \
    "uniform sampler2D u_tex2;\n"                                                              \
    "uniform sampler2D u_tex3;\n"                                                              \
    "uniform vec4 u_cam;\n"                                                                    \
    "in vec3 v_world;\n"                                                                       \
    "in vec3 v_normal;\n"                                                                      \
    "in vec2 v_uv;\n"                                                                          \
    "in vec4 v_color;\n"                                                                       \
    "out vec4 o_color;\n"                                                                      \
    JG_GLSL_FOG

// 0: unlit color (params[0] = color, tex0 * color)
static const char* const jg_fs_unlit =
    JG_FS_HEAD
    "void main() { o_color = texture(u_tex0, v_uv) * u_params[0] * v_color; }\n";

// 1: lit (Standard-like: tex0 * color, sun + ambient, fog)
static const char* const jg_fs_lit =
    JG_FS_HEAD
    "void main() {\n"
    "  vec4 a = texture(u_tex0, v_uv) * u_params[0];\n"
    "  vec3 n = normalize(v_normal);\n"
    "  float l = max(dot(n, u_globals[0].xyz), 0.0);\n"
    "  vec3 c = a.rgb * (u_globals[2].rgb + u_globals[1].rgb * l);\n"
    "  o_color = vec4(jg_fog(c, v_world, u_cam.xyz), a.a);\n"
    "}\n";

// 2: NewWorld_Blended (overworld ground). DEV stand-in until the game's compiled shader is translated:
// vertex color r = noise, g = -0.3 temp, b = alignment, a = roadness (NewWorld.GenMeshData).
static const char* const jg_fs_ground =
    JG_FS_HEAD
    "void main() {\n"
    "  vec3 n = normalize(v_normal);\n"
    "  float l = max(dot(n, u_globals[0].xyz), 0.0);\n"
    "  vec3 grass = mix(vec3(0.05, 0.55, 0.2), vec3(0.2, 0.85, 0.35), v_color.r);\n"
    "  grass = mix(grass, vec3(0.45, 0.5, 0.15), clamp(v_color.g * 2.0, 0.0, 1.0));\n"
    "  vec3 road = vec3(0.45, 0.32, 0.2);\n"
    "  vec3 c = mix(grass, road, clamp(v_color.a, 0.0, 1.0));\n"
    "  c *= 0.75 + 0.25 * fract(sin(dot(floor(v_uv * 0.5), vec2(12.9898, 78.233))) * 43758.5453);\n"
    "  c = c * (u_globals[2].rgb + u_globals[1].rgb * l);\n"
    "  o_color = vec4(jg_fog(c, v_world, u_cam.xyz), 1.0);\n"
    "}\n";

// 3: sky (params[0] unused; gradient from the globals)
static const char* const jg_fs_sky =
    JG_FS_HEAD
    "void main() {\n"
    "  vec3 d = normalize(v_world - u_cam.xyz);\n"
    "  o_color = vec4(mix(u_globals[6].rgb, u_globals[5].rgb, clamp(d.y * 1.5, 0.0, 1.0)), 1.0);\n"
    "}\n";

// UI clip rect (RectMask2D / Mask): params[1] = (xmin, ymin, xmax, ymax) in v_world; off when xmax < xmin.
// No branches or discard (CafeGLSL-friendly): the factor goes into alpha.
#define JG_GLSL_UI_CLIP                                                                        \
    "float jg_ui_clip() {\n"                                                                   \
    "  vec4 c = u_params[1];\n"                                                                \
    "  float inside = step(c.x, v_world.x) * step(v_world.x, c.z) * step(c.y, v_world.y) * step(v_world.y, c.w);\n" \
    "  return mix(1.0, inside, step(c.x, c.z));\n"                                            \
    "}\n"

// 4: UI (Image / RawImage / bitmap TMP fonts: tex0 * vertex color * params[0], clipped by params[1]).
// Every user of shader 4 must send params[1] (0,0,-1,-1 = no clip).
static const char* const jg_fs_ui =
    JG_FS_HEAD
    JG_GLSL_UI_CLIP
    "void main() {\n"
    "  vec4 c = texture(u_tex0, v_uv) * v_color * u_params[0];\n"
    "  o_color = vec4(c.rgb, c.a * jg_ui_clip());\n"
    "}\n";

// ---- Engine shaders with ids after the game table (core render.rs `shader`: GLTF_LIT, PARTICLE, UI_SDF).
// Ids 96+ so the generated game table (shaders_game.h, ids < JG_GAME_NUM_SHADERS) can grow without a clash
// (BTB2's shaders took the game table to 67; these were 64..66 before).
#define JG_SHADER_GLTF_LIT 96
#define JG_SHADER_PARTICLE 97
#define JG_SHADER_UI_SDF 98

// 64: glTF PBR stand-in (glTFast's glTF/PbrMetallicRoughness: tex0 * baseColor * COLOR_0, sun + ambient, fog).
// params[0] = base color, params[1].x = alpha cutoff (0 = none).
static const char* const jg_fs_gltf =
    JG_FS_HEAD
    "void main() {\n"
    "  vec4 a = texture(u_tex0, v_uv) * u_params[0] * v_color;\n"
    "  if (u_params[1].x > 0.0 && a.a < u_params[1].x) discard;\n"
    "  vec3 n = normalize(v_normal);\n"
    "  if (!gl_FrontFacing) n = -n;\n"
    "  float l = max(dot(n, u_globals[0].xyz), 0.0);\n"
    "  vec3 c = a.rgb * (u_globals[2].rgb + u_globals[1].rgb * l);\n"
    "  o_color = vec4(jg_fog(c, v_world, u_cam.xyz), a.a);\n"
    "}\n";

// 65: Unity built-in Particles/Standard Unlit (and Surface, lit) for particle/line batches
// (core/src/engine/particles.rs particle_material_from_yaml). albedo = tex0 * params[0]; vertex colour by
// params[1].x colour mode (0 multiply, 1 additive: rgb + vcol * params[2].x, alpha * vcol.a); params[1].y lit
// (sun + ambient on the vertex normal); params[1].z fog (0 off, 1 fog colour, 2 fade to black for
// additive/subtractive); params[1].w alpha cutoff (Cutout mode). Fog distances as jg_fog (globals 18/19).
static const char* const jg_fs_particle =
    JG_FS_HEAD
    "void main() {\n"
    "  vec4 a = texture(u_tex0, v_uv) * u_params[0];\n"
    "  vec4 c = u_params[1].x > 0.5 ? vec4(a.rgb + v_color.rgb * u_params[2].x, a.a * v_color.a) : a * v_color;\n"
    "  if (u_params[1].w > 0.0 && c.a < u_params[1].w) discard;\n"
    "  if (u_params[1].y > 0.5) {\n"
    "    float l = max(dot(normalize(v_normal), u_globals[0].xyz), 0.0);\n"
    "    c.rgb *= u_globals[2].rgb + u_globals[1].rgb * l;\n"
    "  }\n"
    "  if (u_params[1].z > 1.5) {\n"
    "    float d = length(v_world - u_cam.xyz);\n"
    "    float k = max(clamp((d - u_globals[18].w) / max(u_globals[19].x, 1.0), 0.0, 1.0),\n"
    "                  1.0 - exp(-max(d + u_globals[18].z, 0.0) * u_globals[18].y));\n"
    "    c.rgb *= 1.0 - k;\n"
    "  } else if (u_params[1].z > 0.5) {\n"
    "    c.rgb = jg_fog(c.rgb, v_world, u_cam.xyz);\n"
    "  }\n"
    "  o_color = c;\n"
    "}\n";

// 66: TextMeshPro SDF (TMP_SDF-Mobile maths). Vertex normal: x = scale (screen px per SDF unit:
// gradientScale * (sharpness + 1) * px per atlas texel), y = weight ((bold ? WeightBold : WeightNormal) / 4
// + FaceDilate) * ScaleRatioA * 0.5. params[2] = outline colour, params[3].x = OutlineWidth * ScaleRatioA * 0.5.
// Atlas alpha in tex0.a.
static const char* const jg_fs_ui_sdf =
    JG_FS_HEAD
    JG_GLSL_UI_CLIP
    "void main() {\n"
    "  float scale = max(v_normal.x, 0.0001);\n"
    "  float d = texture(u_tex0, v_uv).a * scale;\n"
    "  float bias = (0.5 - v_normal.y) * scale - 0.5;\n"
    "  float outline = u_params[3].x * scale;\n"
    "  vec4 face = v_color * u_params[0];\n"
    "  vec4 oc = vec4(u_params[2].rgb, u_params[2].a * face.a);\n"
    "  float k = mix(1.0, clamp(d - (bias + outline), 0.0, 1.0), step(0.0001, outline));\n"
    "  vec4 c = mix(oc, face, k);\n"
    "  float a = clamp(d - (bias - outline), 0.0, 1.0);\n"
    "  o_color = vec4(c.rgb, c.a * a * jg_ui_clip());\n"
    "}\n";

#include "shaders_game.h"

#if JG_GAME_NUM_SHADERS > JG_SHADER_GLTF_LIT
#error "game shader table reaches the engine shader ids (96+): move JG_SHADER_* up (and core render.rs shader::*)"
#endif
#define JG_NUM_SHADERS (JG_SHADER_UI_SDF + 1)

// DEV / engine fragment source for an id (NULL = none): 0 unlit, 1 lit, 2 DEV ground (only used if the
// game table had no NewWorld_Blended), 3 sky, 4 UI, 64 glTF, 65 particles, 66 TMP SDF.
static inline const char* jg_dev_fs_source(int id) {
    switch (id) {
    case 0: return jg_fs_unlit;
    case 1: return jg_fs_lit;
    case 2: return jg_fs_ground;
    case 3: return jg_fs_sky;
    case 4: return jg_fs_ui;
    case JG_SHADER_GLTF_LIT: return jg_fs_gltf;
    case JG_SHADER_PARTICLE: return jg_fs_particle;
    case JG_SHADER_UI_SDF: return jg_fs_ui_sdf;
    default: return 0;
    }
}

// Fragment / vertex source for a shader id (NULL = no such shader). Game shaders are complete sources;
// the DEV ones use jg_vs_common.
static inline const char* jg_fs_source(int id) {
    if (id < 0 || id >= JG_NUM_SHADERS) return 0;
    if (id < JG_GAME_NUM_SHADERS && jg_game_fs[id]) return jg_game_fs[id];
    return jg_dev_fs_source(id);
}
static inline const char* jg_vs_source(int id) {
    if (id < 0 || id >= JG_NUM_SHADERS) return 0;
    if (id < JG_GAME_NUM_SHADERS && jg_game_fs[id]) return jg_game_vs[id] ? jg_game_vs[id] : jg_game_vs_common;
    return jg_dev_fs_source(id) ? jg_vs_common : 0;
}
