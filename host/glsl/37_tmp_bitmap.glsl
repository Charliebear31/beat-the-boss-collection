// @id 37
// @const TMP_BITMAP
// @unity TextMeshPro/Bitmap
// @vs tmp_bitmap
// @state alpha cull=off zwrite=0 queue=3000 ztest=always
// @param _FaceColor 0
// @param _FaceTex_ST 1
// @param _ClipRect 2
// @param _VertexOffsetX 3.x
// @param _VertexOffsetY 3.y
// @param _MaskSoftnessX 3.z
// @param _MaskSoftnessY 3.w
// @param _CullMode 4.x
// @kw UNITY_UI_CLIP_RECT 15.x
// @kw UNITY_UI_ALPHACLIP 15.y
// @tex _MainTex 0
// @tex _FaceTex 1
// @default _FaceColor 1 1 1 1
// @default _ClipRect -32767 -32767 32767 32767
// @src TextMeshPro_Bitmap p0.0 fragment b7, vertex b1
// rgb = _FaceTex * colour, alpha = _MainTex.a * colour.a; Blend SrcAlpha OneMinusSrcAlpha. The clip-rect /
// alpha-clip branches follow the TMP source (the game's bitmap fonts use neither).
in vec4 v_tmask;
in vec2 v_tface;
void main() {
    vec4 c = vec4(texture(_FaceTex, v_tface).rgb * v_color.rgb, texture(_MainTex, v_uv).a * v_color.a);
    if (UNITY_UI_CLIP_RECT) {
        vec2 m = clamp((_ClipRect.zw - _ClipRect.xy - abs(v_tmask.xy)) * v_tmask.zw, 0.0, 1.0);
        c.a *= m.x * m.y;
    }
    if (UNITY_UI_ALPHACLIP && c.a - 0.001 < 0.0) discard;
    o_color = c;
}
