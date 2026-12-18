// @id 35
// @const TREE_STANDARD
// @unity Custom/TreeStandard
// @lib unity skyfog
// @vs tree
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _Glossiness 2.x
// @param _Metallic 2.y
// @param _Speed 2.z
// @param _Amp 2.w
// @param _MinAmp 3.x
// @param _Frequency 3.y
// @tex _MainTex 0
// @src Custom_TreeStandard p0.0 FORWARDBASE fragment b39, vertex b7
// Standard lighting on _MainTex * _Color; the vertex shader sways the tree.
void main() {
    vec3 albedo = texture(_MainTex, v_uv).rgb * _Color.rgb;
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, _Metallic, specColor, omr);
    o_color = vec4(jg_final(jg_lit(diff, specColor, omr, _Glossiness, 1.0, normalize(v_normal), v_world), v_world), 1.0);
}
