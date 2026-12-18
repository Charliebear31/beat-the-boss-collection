// @id 7
// @const PARTICLES_STANDARD_UNLIT
// @unity Particles/Standard Unlit
// @lib unity
// @state alpha cull=off zwrite=0 queue=3000
// @param _Color 0
// @param _MainTex_ST 1
// @param _EmissionColor 2
// @param _ColorAddSubDiff 3
// @param _CameraFadeParams 4
// @param _Mode 5.x
// @param _SrcBlend 5.y
// @param _DstBlend 5.z
// @param _ZWrite 5.w
// @param _Cutoff 6.x
// @param _ColorMode 6.y
// @param _Cull 6.z
// @param _BlendOp 6.w
// @kw _ALPHABLEND_ON 15.x
// @kw _COLORADDSUBDIFF_ON 15.y
// @kw _FADING_ON 15.z
// @kw _EMISSION 15.w
// @kw _ALPHATEST_ON 14.x
// @kw _ALPHAPREMULTIPLY_ON 14.y
// @kw _ALPHAMODULATE_ON 14.z
// @kw _COLOROVERLAY_ON 14.w
// @kw _COLORCOLOR_ON 13.x
// @tex _MainTex 0
// @tex _EmissionMap 1
// @default _Color 1 1 1 1
// @default _EmissionColor 0 0 0 1
// @default _ColorAddSubDiff 0 0 0 0
// @default _CameraFadeParams 0 1 0 0
// @default _Mode 0
// @default _SrcBlend 1
// @default _DstBlend 0
// @default _ZWrite 1
// @default _Cutoff 0.5
// @default _ColorMode 0
// @default _Cull 2
// @src globalgamemanagers.assets Particles/Standard Unlit p0 fragment b85 (opaque) b86 (_ALPHABLEND_ON) b88 (+_COLORADDSUBDIFF_ON) b89 (+_FADING_ON) b90 (+_EMISSION), vertex b37
// Vertex colour = the particle colour (the particle mesh's COLOR). Render state from _SrcBlend/_DstBlend/
// _ZWrite/_Cull (shader_table::blend_from_factors). SOFTPARTICLES_ON (depth texture) is not done.
// _COLOROVERLAY_ON / _COLORCOLOR_ON are kept as Unity's UnityStandardParticles colour modes.
vec3 jg_overlay(vec3 a, vec3 b) {
    return mix(1.0 - 2.0 * (1.0 - a) * (1.0 - b), 2.0 * a * b, step(a, vec3(0.5)));
}
void main() {
    vec4 c = texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw) * _Color;
    vec4 vc = v_color;
    if (_COLORADDSUBDIFF_ON) {
        c.rgb += vc.rgb * _ColorAddSubDiff.x;
        c.rgb = mix(c.rgb, abs(c.rgb), _ColorAddSubDiff.y);
        c.a *= vc.a;
    } else if (_COLOROVERLAY_ON) {
        c.rgb = jg_overlay(c.rgb, vc.rgb);
        c.a *= vc.a;
    } else if (_COLORCOLOR_ON) {
        // Unity: HSV of the texture with the hue/saturation of the vertex colour (approximated here as tint).
        c *= vc;
    } else {
        c *= vc;
    }
    if (_FADING_ON) c.a *= clamp((jg_eye_depth(v_world) - _CameraFadeParams.x) * _CameraFadeParams.y, 0.0, 1.0);
    if (_EMISSION) c.rgb += texture(_EmissionMap, v_uv * _MainTex_ST.xy + _MainTex_ST.zw).rgb * _EmissionColor.rgb;
    if (_ALPHATEST_ON && c.a - _Cutoff < 0.0) discard;
    if (_ALPHAPREMULTIPLY_ON) c.rgb *= c.a;
    if (_ALPHAMODULATE_ON) c.rgb = mix(vec3(1.0), c.rgb, c.a);
    if (!_ALPHABLEND_ON && !_ALPHAPREMULTIPLY_ON && !_ALPHAMODULATE_ON && !_ALPHATEST_ON) c.a = 1.0;
    o_color = vec4(jg_unity_fog(c.rgb, v_world), c.a);
}
