// @id 33
// @const VERTEX_DAMAGE_TRANSPARENT
// @unity Custom/VertexDamageTransparent
// @lib unity skyfog
// @vs vertex_damage
// @define JG_VD_FINAL jg_unity_fog
// @state dstcolorone cull=back zwrite=0 queue=3000
// @param _Color 0
// @param _Emission 1
// @param _MainTex_ST 2
// @param _BumpMap_ST 3
// @param _BumpStrength 4.x
// @param _Glossiness 4.y
// @param _Metallic 4.z
// @param _Amp 4.w
// @param _Frequency 5.x
// @tex _MainTex 0
// @tex _BumpMap 1
// @texdefault _BumpMap bump
// @src Custom_VertexDamageTransparent p0.0 FORWARDBASE fragment b39 (same program; Blend DstColor One), vertex b7
// Albedo = _MainTex * _Color * dented vertex colour + _Emission (added to the albedo, as compiled);
// tangent normal = normalize(bump - 0.5) * _BumpStrength + (0, 0, 1), through the derivative tangent frame.
void main() {
    vec3 albedo = texture(_MainTex, v_uv).rgb * _Color.rgb * v_color.rgb + _Emission.rgb;
    vec3 tn = normalize(texture(_BumpMap, v_extra.xy).xyz - 0.5) * _BumpStrength + vec3(0.0, 0.0, 1.0);
    vec3 n = jg_perturb_normal(normalize(v_normal), v_world, v_extra.xy, tn);
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, _Metallic, specColor, omr);
    vec3 c = jg_lit(diff, specColor, omr, _Glossiness, 1.0, n, v_world);
    o_color = vec4(JG_VD_FINAL(c, v_world), 1.0);
}
