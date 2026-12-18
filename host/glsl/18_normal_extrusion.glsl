// @id 18
// @const NORMAL_EXTRUSION
// @unity Example/Normal Extrusion
// @lib unity skyfog
// @vs normal_extrusion
// @state opaque cull=back zwrite=1 queue=2000
// @param _MainTex_ST 0
// @param _MinAmp 1.x
// @param _Amp 1.y
// @param _Speed 1.z
// @param _Frequency 1.w
// @tex _MainTex 0
// @src Example_Normal_Extrusion p0.0 FORWARDBASE fragment b40 (DIRECTIONAL LIGHTPROBE_SH), vertex b10
// Compiled for shader model 2, so Unity used BRDF3_Unity_PBS (Smoothness 0, Metallic 0): direct =
// (diffColor + LUT * 16 * 0.220916) * light * NdotL, with unity_NHxRoughness at perceptual roughness 1 =
// normalized Blinn-Phong with exponent 0 = 1/pi (the LUT texture itself is not available);
// indirect = SH * diffColor + probe (mip 6) * 0.220916.
void main() {
    vec3 albedo = texture(_MainTex, v_uv).rgb;
    vec3 n = normalize(v_normal);
    vec3 diff = albedo * 0.779084;
    float nl = clamp(dot(n, u_globals[0].xyz), 0.0, 1.0);
    vec3 direct = (diff + 0.31831 * 0.220916) * u_globals[1].rgb * nl;
    vec3 col = direct + jg_sh9(n) * diff + u_globals[15].rgb * 0.220916;
    o_color = vec4(jg_final(col, v_world), 1.0);
}
