// UnityStandardCore fragForwardBaseInternal pieces shared by Standard and Standard (Specular setup), as the
// compiled programs do them (dump/player/globalgamemanagers.assets/Standard p0 FORWARDBASE b195, b198...).
// The including shader defines the material macros (_Color, _MainTex, ... and the keyword macros).

vec2 jg_std_uv() { return v_uv * _MainTex_ST.xy + _MainTex_ST.zw; }

// Albedo with _DETAIL_MULX2 (gamma: unity_ColorSpaceDouble = 2), alpha = tex.a * _Color.a.
vec4 jg_std_albedo(vec2 uv, vec4 tex, out float detailMask) {
    vec3 albedo = _Color.rgb * tex.rgb;
    detailMask = 1.0;
    if (_DETAIL_MULX2) {
        detailMask = texture(_DetailMask, uv).a;
        vec3 d = texture(_DetailAlbedoMap, v_uv * _DetailAlbedoMap_ST.xy + _DetailAlbedoMap_ST.zw).rgb;
        albedo *= mix(vec3(1.0), d * 2.0, detailMask);
    }
    return vec4(albedo, (_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A ? 1.0 : tex.a) * _Color.a);
}

// World normal: _NORMALMAP (+ detail normal) through the derivative tangent frame (no mesh tangents).
vec3 jg_std_normal(vec2 uv, float detailMask) {
    vec3 n = normalize(v_normal);
    if (!_NORMALMAP) return n;
    vec3 tn = jg_unpack_normal(texture(_BumpMap, uv), _BumpScale);
    if (_DETAIL_MULX2) {
        vec3 dn = jg_unpack_normal(texture(_DetailNormalMap, v_uv * _DetailAlbedoMap_ST.xy + _DetailAlbedoMap_ST.zw), _DetailNormalMapScale);
        tn = mix(tn, normalize(vec3(tn.xy + dn.xy, tn.z * dn.z)), detailMask);
    }
    return jg_perturb_normal(n, v_world, uv, tn);
}

// Shading + alpha modes + emission + fog. diff/spec/omr from the workflow setup, alpha from jg_std_albedo.
vec4 jg_std_finish(vec2 uv, vec3 diff, vec3 specColor, float omr, float smoothness, float alpha, vec3 n) {
    if (_ALPHATEST_ON && alpha - _Cutoff < 0.0) discard;
    float outA = 1.0;
    if (_ALPHAPREMULTIPLY_ON) { diff *= alpha; outA = 1.0 - omr + alpha * omr; }
    else if (_ALPHABLEND_ON) outA = alpha;
    float occ = mix(1.0, texture(_OcclusionMap, uv).g, _OcclusionStrength);
    vec3 viewDir = normalize(u_cam.xyz - v_world);
    vec3 giSpec = _GLOSSYREFLECTIONS_OFF ? vec3(0.0) : u_globals[15].rgb;
    vec3 c = jg_brdf1x(diff, specColor, omr, smoothness, n, viewDir, u_globals[0].xyz, u_globals[1].rgb,
                       jg_sh9(n) * occ, giSpec * occ, _SPECULARHIGHLIGHTS_OFF ? 0.0 : 1.0);
    c += jg_brdf1_point(diff, specColor, omr, smoothness, n, viewDir, v_world);
    if (_EMISSION) c += texture(_EmissionMap, uv).rgb * _EmissionColor.rgb;
    bool transparent = _ALPHABLEND_ON || _ALPHAPREMULTIPLY_ON;
    c = jg_unity_fog(c, v_world);
    if (!transparent) c = jg_skyfog(c, v_world);
    return vec4(c, outA);
}
