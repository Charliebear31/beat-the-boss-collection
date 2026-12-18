// @id 24
// @const THE_PIPES
// @unity Volumetric/ThePipes
// @lib unity skyfog turb volumetric
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _Glossiness 2.x
// @param _Metallic 2.y
// @param _HueScale 2.z
// @param _SinScale 2.w
// @param _Turbulence 3.x
// @param _TurbScale 3.y
// @tex _MainTex 0
// @tex _NoiseTex 1
// @src Volumetric_ThePipes p0.0 FORWARDBASE fragment b39 (Lambert), vertex b7
// Lambert; albedo = cave colour of (_HueScale * sum(world) + 1 - m / 4) - m / 4. No time term.
void main() {
    vec3 wp = v_world;
    float s3 = wp.x + wp.y + wp.z;
    float m = jg_vol_m(s3 * _SinScale + jg_turbulence(_NoiseTex, wp / _TurbScale) * _Turbulence);
    vec3 albedo = jg_cave_albedo(_HueScale * s3 + 1.0 - m * 0.25) - m * 0.25;
    o_color = vec4(jg_final(jg_lambert(albedo, v_normal, wp), wp), 1.0);
}