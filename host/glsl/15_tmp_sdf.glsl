// @id 15
// @const TMP_SDF
// @unity TextMeshPro/Distance Field
// @unity TextMeshPro/Distance Field Overlay
// @vs tmp_sdf
// @state premul cull=off zwrite=0 queue=3000 ztest=always
// @param _FaceColor 0
// @param _OutlineColor 1
// @param _FaceTex_ST 2
// @param _OutlineTex_ST 3
// @param _ClipRect 4
// @param _FaceUVSpeedX 5.x
// @param _FaceUVSpeedY 5.y
// @param _OutlineUVSpeedX 5.z
// @param _OutlineUVSpeedY 5.w
// @param _OutlineSoftness 6.x
// @param _OutlineWidth 6.y
// @param _FaceDilate 6.z
// @param _ScaleRatioA 6.w
// @param _WeightNormal 7.x
// @param _WeightBold 7.y
// @param _VertexOffsetX 7.z
// @param _VertexOffsetY 7.w
// @param _MaskSoftnessX 8.x
// @param _MaskSoftnessY 8.y
// @param _GradientScale 8.z
// @param _ScaleX 8.w
// @param _ScaleY 9.x
// @param _PerspectiveFilter 9.y
// @param _Sharpness 9.z
// @param _TextureWidth 9.w
// @param _TextureHeight 10.x
// @param _ScaleRatioB 10.y
// @param _ScaleRatioC 10.z
// @param _CullMode 10.w
// @kw UNITY_UI_CLIP_RECT 15.x
// @kw UNITY_UI_ALPHACLIP 15.y
// @tex _MainTex 0
// @tex _FaceTex 1
// @tex _OutlineTex 2
// @default _ClipRect -32767 -32767 32767 32767
// @src TextMeshPro_Distance_Field p0.0 fragment b7 / b8 (UNITY_UI_ALPHACLIP) / b9 (UNITY_UI_CLIP_RECT), vertex b1
// The game's TMP SDF materials use no BEVEL/GLOW/UNDERLAY keywords, so only the base program is
// translated (face + outline + softness). Premultiplied output.
in vec4 v_tparam;
in vec4 v_tmask;
in vec4 v_ttex;
void main() {
    float sd = texture(_MainTex, v_uv).a;
    if (sd - v_tparam.x < 0.0) discard;
    float S = v_tparam.y;
    float d0 = (v_tparam.z - sd) * S;
    float ow = _OutlineWidth * _ScaleRatioA * S;
    float outlineFade = sqrt(min(ow, 1.0)) * clamp(d0 + ow * 0.5, 0.0, 1.0);
    float t = u_globals[7].y;
    vec4 oc = texture(_OutlineTex, v_ttex.zw + vec2(_OutlineUVSpeedX, _OutlineUVSpeedY) * t) * _OutlineColor;
    oc.rgb *= oc.a;
    vec4 ft = texture(_FaceTex, v_ttex.xy + vec2(_FaceUVSpeedX, _FaceUVSpeedY) * t);
    vec4 fc = vec4(v_color.rgb * _FaceColor.rgb * ft.rgb, ft.a * _FaceColor.a);
    fc.rgb *= fc.a;
    vec4 c = mix(fc, oc, outlineFade);
    float soft = _OutlineSoftness * _ScaleRatioA * S;
    c *= 1.0 - clamp((d0 - ow * 0.5 + soft * 0.5) / (1.0 + soft), 0.0, 1.0);
    if (UNITY_UI_CLIP_RECT) {
        vec2 m = clamp((_ClipRect.zw - _ClipRect.xy - abs(v_tmask.xy)) * v_tmask.zw, 0.0, 1.0);
        c *= m.x * m.y;
    }
    if (UNITY_UI_ALPHACLIP && c.a - 0.001 < 0.0) discard;
    o_color = c * v_color.a;
}
