// @id 11
// @const DROPLETOID
// @unity Custom/Dropletoid
// @lib unity skyfog turb
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _Glossiness 2.x
// @param _Metallic 2.y
// @param _SinScale 2.z
// @param _Turbulence 2.w
// @param _TurbScale 3.x
// @param _Hue 3.y
// @param _ColorStrength 3.z
// @param _ColorAmp 3.w
// @param _RotateSpeed 4.x
// @tex _MainTex 0
// @tex _NoiseTex 1
// @src Custom_Dropletoid p0.0 FORWARDBASE fragment b39 (DIRECTIONAL LIGHTPROBE_SH), vertex b7
// World-space triplanar _MainTex (scale 0.01) blended with the Droplet colour by a band around the
// normal's y; the up/down weights use the sign tests exactly as compiled (w.x for y > 0, w.z for y < 0).
void main() {
    vec3 wp = v_world;
    vec3 objPos = vec3(u_model[0].w, u_model[1].w, u_model[2].w);
    vec3 n = v_normal;
    vec3 an = normalize(abs(n));
    vec3 w = an / dot(an, vec3(1.0));
    vec3 tri = (texture(_MainTex, wp.yz * 0.01).rgb * w.x + texture(_MainTex, wp.zx * 0.01).rgb * w.y
              + texture(_MainTex, wp.xy * 0.01).rgb * w.z) * _Color.rgb;
    float a = (u_globals[7].y * _RotateSpeed + length(wp - objPos) * 0.142857 + wp.y * 0.05) * _SinScale;
    float turb = jg_turbulence(_NoiseTex, wp * 0.1 / _TurbScale * 0.25);
    float s1 = sin(a * 0.25 + turb * _Turbulence) + 1.0;
    float m = 1.0 - min(abs(((s1 * 0.5 - 0.5) * 0.5 + n.y) * 1.25), 1.0); // (k * abs(x) avoided: CafeGLSL)
    float side = (w.x * (n.y > 0.0 ? 1.0 : 0.0) + w.y + w.z * (n.y < 0.0 ? 1.0 : 0.0)) * m;
    vec3 hc = jg_hue2rgb(side * 0.333333 + s1 * 0.5 * _ColorAmp + _Hue) * (sin(s1 * 4.0) + 0.5) * _ColorStrength;
    vec3 c = 1.0 - (texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw).rgb * _Color.rgb + hc);
    vec3 albedo = c * m + tri * (1.0 - m);
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, _Metallic, specColor, omr);
    vec3 col = jg_lit(diff, specColor, omr, _Glossiness, 1.0, normalize(n), wp) + c * (m * 0.25);
    o_color = vec4(jg_final(col, wp), 1.0);
}
