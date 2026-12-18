// @id 31
// @const GLTF_PBR_METALLIC_ROUGHNESS
// @unity glTF/PbrMetallicRoughness
// @lib unity skyfog
// @state opaque cull=back zwrite=1 queue=2000
// @param baseColorFactor 0
// @param metallicFactor 2.x
// @param roughnessFactor 2.y
// @param baseColorTexture_texCoord 2.z
// @param _Mode 2.w
// @param _SrcBlend 3.x
// @param _DstBlend 3.y
// @param _ZWrite 3.z
// @param _CullMode 3.w
// @tex baseColorTexture 0
// @default baseColorFactor 1 1 1 1
// @default metallicFactor 1
// @default roughnessFactor 1
// @default _SrcBlend 1
// @default _ZWrite 1
// @default _CullMode 2
// @src glTF_PbrMetallicRoughness p0.0 FORWARDBASE fragment b39 (DIRECTIONAL LIGHTPROBE_SH), vertex b7
// glTFast's built-in shader, used at runtime for the Stuff/*.glb models. The build only contains the
// keyword-less variant, so _NORMALMAP / _EMISSION / _METALLICGLOSSMAP / _OCCLUSION / alpha modes never
// run in the original either: albedo = baseColorTexture * baseColorFactor * vertex colour (linear ->
// gamma), metallic = metallicFactor, smoothness = 1 - roughnessFactor, both faces lit (normal flipped on
// back faces), alpha 1. Cull from _CullMode. (Only uv0: baseColorTexture_texCoord 1 has no second set.)
void main() {
    vec3 n = normalize(v_normal) * (gl_FrontFacing ? 1.0 : -1.0);
    vec2 uv = v_uv;
    vec3 albedo = texture(baseColorTexture, uv).rgb * baseColorFactor.rgb * jg_lin2gamma(v_color.rgb);
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, metallicFactor, specColor, omr);
    vec3 c = jg_lit(diff, specColor, omr, 1.0 - roughnessFactor, 1.0, n, v_world);
    o_color = vec4(jg_final(c, v_world), 1.0);
}
