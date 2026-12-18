// @id 62
// @const LEGACY_DIFFUSE
// @unity Diffuse
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @tex _MainTex 0
// @default _Color 1 1 1 1
// @default _MainTex_ST 1 1 0 0
// BTB: Unity 4 built-in Diffuse, ForwardBase DIRECTIONAL SHADOWS_OFF LIGHTMAP_OFF (sources: the games' own
// data, btb/work/btb1/shaders/builtin_Diffuse.shader and btb/work/btb2/shaders/builtin_extra__Diffuse.shader):
//   c = albedo * _LightColor0 * max(0, dot(n, _WorldSpaceLightPos0)) * 2 + albedo * ShadeSH9(n)
// with albedo = tex * _Color, alpha = albedo alpha, n the interpolated (not renormalised) world normal.
// _LightColor0 = u_globals[1] (black when the scene has no Light: BTB1's PlayScene).
// PORT: ShadeSH9 of Unity 4's flat ambient is taken as RenderSettings.ambientLight * 2 (u_globals[2]; Unity 4's
// ambient convention, as BTB1's port used); a second directional light (u_globals[26]/[27], BTB2's PlayScene),
// which Unity 4 folds into the SH, is added per pixel like the first (builtin::apply_lights).
void main() {
    vec4 a = texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw) * _Color;
    vec3 n = v_normal;
    vec3 c = a.rgb * u_globals[1].rgb * (max(0.0, dot(n, u_globals[0].xyz)) * 2.0);
    c += a.rgb * u_globals[27].rgb * (max(0.0, dot(n, u_globals[26].xyz)) * 2.0);
    c += a.rgb * (u_globals[2].rgb * 2.0);
    o_color = vec4(c, a.a);
}
