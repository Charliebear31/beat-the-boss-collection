// @id 16
// @const TMP_MOBILE_SDF
// @unity TextMeshPro/Mobile/Distance Field
// @unity TextMeshPro/Mobile/Distance Field Overlay
// @vs tmp_mobile
// @state premul cull=off zwrite=0 queue=3000 ztest=always
// @param _FaceColor 0
// @param _OutlineColor 1
// @param _UnderlayColor 2
// @param _ClipRect 3
// @param _FaceDilate 4.x
// @param _OutlineSoftness 4.y
// @param _OutlineWidth 4.z
// @param _ScaleRatioA 4.w
// @param _WeightNormal 5.x
// @param _WeightBold 5.y
// @param _VertexOffsetX 5.z
// @param _VertexOffsetY 5.w
// @param _MaskSoftnessX 6.x
// @param _MaskSoftnessY 6.y
// @param _GradientScale 6.z
// @param _ScaleX 6.w
// @param _ScaleY 7.x
// @param _PerspectiveFilter 7.y
// @param _Sharpness 7.z
// @param _TextureWidth 7.w
// @param _TextureHeight 8.x
// @param _ScaleRatioC 8.y
// @param _UnderlayOffsetX 8.z
// @param _UnderlayOffsetY 8.w
// @param _UnderlayDilate 9.x
// @param _UnderlaySoftness 9.y
// @param _ScaleRatioB 9.z
// @param _CullMode 9.w
// @kw OUTLINE_ON 15.x
// @kw UNDERLAY_ON 15.y
// @kw UNITY_UI_CLIP_RECT 15.z
// @kw UNITY_UI_ALPHACLIP 15.w
// @kw UNDERLAY_INNER 14.x
// @tex _MainTex 0
// @default _ClipRect -32767 -32767 32767 32767
// @src TextMeshPro_Mobile_Distance_Field p0.0 fragment b18 / b19 (OUTLINE_ON) / b20 (OUTLINE_ON UNDERLAY_ON) / b24.. (UNITY_UI_CLIP_RECT), vertex b4
// Premultiplied output (Blend One OneMinusSrcAlpha). ZTest unity_GUIZTestMode, Cull _CullMode.
// "Overlay" is the same program with ZTest Always.
in vec4 v_face;
in vec4 v_outline;
in vec4 v_tparam;
in vec4 v_tmask;
in vec4 v_tul;
in vec2 v_tulp;
void main() {
    float d = texture(_MainTex, v_uv).a * v_tparam.x;
    vec4 c = v_face * clamp(d - v_tparam.w, 0.0, 1.0);
    if (OUTLINE_ON) {
        c = mix(v_outline, v_face, clamp(d - v_tparam.z, 0.0, 1.0));
        c *= clamp(d - v_tparam.y, 0.0, 1.0);
    }
    if (UNDERLAY_ON) {
        float du = texture(_MainTex, v_tul.xy).a * v_tulp.x;
        c += vec4(_UnderlayColor.rgb * _UnderlayColor.a, _UnderlayColor.a) * clamp(du - v_tulp.y, 0.0, 1.0) * (1.0 - c.a);
    }
    if (UNDERLAY_INNER) { // (TMP source form; no game material uses it, not checked against a program)
        float du = texture(_MainTex, v_tul.xy).a * v_tulp.x;
        c += vec4(_UnderlayColor.rgb * _UnderlayColor.a, _UnderlayColor.a) * (1.0 - clamp(du - v_tulp.y, 0.0, 1.0))
             * clamp(d - v_tparam.w, 0.0, 1.0) * (1.0 - c.a);
    }
    if (UNITY_UI_CLIP_RECT) {
        vec2 m = clamp((_ClipRect.zw - _ClipRect.xy - abs(v_tmask.xy)) * v_tmask.zw, 0.0, 1.0);
        c *= m.x * m.y;
    }
    if (UNITY_UI_ALPHACLIP && c.a - 0.001 < 0.0) discard;
    o_color = c * v_tul.z;
}
