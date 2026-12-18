// @id 20
// @const VOL_TURBULENT_STANDARD
// @unity Volumetric/VolTurbulentStandard
// @lib unity skyfog turb volumetric
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _Glossiness 2.x
// @param _Metallic 2.y
// @param _SinScale 2.z
// @param _Turbulence 2.w
// @param _TurbScale 3.x
// @tex _MainTex 0
// @tex _NoiseTex 1
// @src Volumetric_VolTurbulentStandard p0.0 FORWARDBASE fragment b39, vertex b7
// Standard lighting; Metallic and Smoothness are scaled by the band m.
void main() {
    vec3 wp = v_world;
    float m = jg_vol_m(_SinScale * (wp.y + u_globals[7].y) + jg_turbulence(_NoiseTex, wp / _TurbScale) * _Turbulence);
    vec3 albedo = texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw).rgb * _Color.rgb;
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, m * _Metallic, specColor, omr);
    o_color = vec4(jg_final(jg_lit(diff, specColor, omr, m * _Glossiness, 1.0, normalize(v_normal), wp), wp), 1.0);
}