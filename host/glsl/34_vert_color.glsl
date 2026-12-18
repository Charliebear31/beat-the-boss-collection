// @id 34
// @const VERT_COLOR
// @unity Custom/VertColor
// @lib unity skyfog
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _Glossiness 2.x
// @param _Metallic 2.y
// @tex _MainTex 0
// @src Custom_VertColor p0.0 FORWARDBASE fragment b39, vertex b7
// Standard lighting, albedo = _MainTex * _Color * vertex colour.
void main() {
    vec3 albedo = texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw).rgb * _Color.rgb * v_color.rgb;
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, _Metallic, specColor, omr);
    o_color = vec4(jg_final(jg_lit(diff, specColor, omr, _Glossiness, 1.0, normalize(v_normal), v_world), v_world), 1.0);
}