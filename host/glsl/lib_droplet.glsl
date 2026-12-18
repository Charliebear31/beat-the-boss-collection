// Fragment of Custom/Droplet and Custom/Energy (identical programs: dump p0.0 FORWARDBASE fragment b39).
// q = v_extra.xyz from the vertex shader. Albedo = Emission = 1 - c; metallic workflow; alpha 1.
vec3 jg_droplet_c(vec3 q, vec2 uv) {
    float a = (u_globals[7].y * _RotateSpeed + q.y) * _SinScale;
    float turb = jg_turbulence(_NoiseTex, q / _TurbScale * 0.25);
    float s1 = sin(a * 0.25 + turb * _Turbulence) + 1.0;
    vec3 hc = jg_hue2rgb(s1 * _ColorAmp * 0.5 + _Hue) * (sin(s1 * 4.0) + 0.5) * _ColorStrength;
    return texture(_MainTex, uv).rgb * _Color.rgb + hc;
}
vec4 jg_droplet_frag() {
    vec3 c = 1.0 - jg_droplet_c(v_extra.xyz, v_uv);
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(c, _Metallic, specColor, omr);
    vec3 col = jg_lit(diff, specColor, omr, _Glossiness, 1.0, normalize(v_normal), v_world) + c;
    return vec4(jg_unity_fog(col, v_world), 1.0);
}
