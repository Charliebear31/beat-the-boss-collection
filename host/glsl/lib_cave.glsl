// Volumetric/TheCave, TheCave_Local, TheToiletCave fragment (dump p0.0 FORWARDBASE fragment b39): p is the
// world (TheCave, TheToiletCave) or object (TheCave_Local) position, speed the _Time.x * 60 multiplier.
// The compiled program evaluates the turbulence twice (same input); here once. Smoothness is never set by
// the surface function (0: the 0.72 surface reduction in the program), Metallic = m1 * _Metallic.
vec4 jg_cave_frag(vec3 p, float speed) {
    float s3 = p.x + p.y + p.z;
    float T = jg_turbulence(_NoiseTex, p / _TurbScale) * _Turbulence;
    float m1 = jg_vol_m(_SinScale * (speed * u_globals[7].x * 60.0 + s3) + T);
    float m2 = jg_vol_m(_SinScale * s3 + T);
    vec3 albedo = jg_cave_albedo((s3 - m2 * _Turbulence) * _HueScale + 1.0);
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, m1 * _Metallic, specColor, omr);
    vec3 c = jg_lit(diff, specColor, omr, 0.0, 1.0, normalize(v_normal), v_world);
    return vec4(jg_final(c, v_world), 1.0);
}
