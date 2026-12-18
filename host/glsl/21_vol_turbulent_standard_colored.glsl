// @id 21
// @const VOL_TURBULENT_STANDARD_COLORED
// @unity Volumetric/VolTurbulentStandardColored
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
// @param _ColorStrength 3.y
// @param _RotateSpeed 3.z
// @src Volumetric_VolTurbulentStandardColored p0.0 FORWARDBASE fragment b39, vertex b7
// Object-space noise; albedo = _MainTex * _Color + hue colour.
void main() {
    vec3 op = v_extra.xyz;
    float s1 = sin(_SinScale * (u_globals[7].y * _RotateSpeed + op.y) + jg_turbulence(_NoiseTex, op / _TurbScale) * _Turbulence) + 1.0;
    vec3 albedo = texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw).rgb * _Color.rgb
                + jg_hue2rgb(s1 * 0.5) * (sin(s1 * 4.0) + 0.5) * _ColorStrength;
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, _Metallic, specColor, omr);
    o_color = vec4(jg_final(jg_lit(diff, specColor, omr, _Glossiness, 1.0, normalize(v_normal), v_world), v_world), 1.0);
}