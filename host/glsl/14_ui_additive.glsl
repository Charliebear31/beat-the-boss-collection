// @id 14
// @const UI_ADDITIVE
// @unity UI/Additive
// @vs ui
// @state add cull=off zwrite=0 queue=3000 ztest=always
// @param _Color 0
// @param _MainTex_ST 1
// @param _ClipRect 2
// @param _TextureSampleAdd 3
// @param _UIMaskSoftnessX 4.x
// @param _UIMaskSoftnessY 4.y
// @param _Stencil 4.z
// @param _StencilComp 4.w
// @param _ColorMask 5.x
// @param _UseUIAlphaClip 5.y
// @kw UNITY_UI_ALPHACLIP 15.y
// @tex _MainTex 0
// @default _ClipRect -32767 -32767 32767 32767
// @src UI_Additive p0.0 fragment b4 / b5 (UNITY_UI_ALPHACLIP), vertex b1
// Blend SrcAlpha One; hard RectMask2D clip (UnityGet2DClipping: step on the object-space position).
void main() {
    vec4 c = (texture(_MainTex, v_uv) + _TextureSampleAdd) * v_color;
    // v_extra.xy = 2 * pos - min - max: inside the rect <=> |v_extra.xy| <= max - min.
    vec2 inside = step(abs(v_extra.xy), _ClipRect.zw - _ClipRect.xy);
    c.a *= inside.x * inside.y;
    if (UNITY_UI_ALPHACLIP && c.a - 0.001 < 0.0) discard;
    o_color = c;
}
