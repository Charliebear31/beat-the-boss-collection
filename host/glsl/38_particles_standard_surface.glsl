// @id 38
// @const PARTICLES_STANDARD_SURFACE
// @unity Particles/Standard Surface
// @lib unity skyfog
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _EmissionColor 2
// @param _Metallic 3.x
// @param _Glossiness 3.y
// @param _Mode 3.z
// @param _Cutoff 3.w
// @kw _EMISSION 15.x
// @tex _MainTex 0
// @tex _EmissionMap 1
// @default _Color 1 1 1 1
// @default _EmissionColor 0 0 0 1
// @default _Glossiness 0.5
// @default _Cutoff 0.5
// @src sharedassets2.assets Particles/Standard Surface p0 FORWARDBASE fragment b137 / b136 (_EMISSION), vertex
// The build only has the opaque variants (the game's two materials are opaque): albedo = _MainTex *
// _Color * particle colour, Standard lighting, + _EmissionMap * _EmissionColor, alpha 1.
void main() {
    vec2 uv = v_uv * _MainTex_ST.xy + _MainTex_ST.zw;
    vec3 albedo = texture(_MainTex, uv).rgb * _Color.rgb * v_color.rgb;
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, _Metallic, specColor, omr);
    vec3 c = jg_lit(diff, specColor, omr, _Glossiness, 1.0, normalize(v_normal), v_world);
    if (_EMISSION) c += texture(_EmissionMap, uv).rgb * _EmissionColor.rgb;
    o_color = vec4(jg_final(c, v_world), 1.0);
}
