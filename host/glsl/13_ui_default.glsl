// @id 13
// @const UI_DEFAULT
// @unity UI/Default
// @vs ui
// @state premul cull=off zwrite=0 queue=3000 ztest=always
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
// @kw UNITY_UI_CLIP_RECT 15.x
// @kw UNITY_UI_ALPHACLIP 15.y
// @tex _MainTex 0
// @default _Color 1 1 1 1
// @default _ClipRect -32767 -32767 32767 32767
// @default _StencilComp 8
// @default _ColorMask 15
// @src unity_builtin_extra UI/Default p0 fragment b7 / b8 (UNITY_UI_ALPHACLIP) / b9 (UNITY_UI_CLIP_RECT), vertex b1
// The default uGUI material (CanvasRenderer without a material). Output is premultiplied (Blend One
// OneMinusSrcAlpha); vertex alpha is quantised to 1/255 steps as compiled. ZTest = unity_GUIZTestMode
// (Always for screen-space canvases). Stencil masking (Mask component) is not done by the host.
void main() {
    vec4 c = vec4(v_color.rgb, roundEven(v_color.a * 255.0) * 0.003922);
    c *= texture(_MainTex, v_uv) + _TextureSampleAdd;
    if (UNITY_UI_CLIP_RECT) {
        vec2 m = clamp((_ClipRect.zw - _ClipRect.xy - abs(v_extra.xy)) * v_extra.zw, 0.0, 1.0);
        c.a *= m.x * m.y;
    }
    if (UNITY_UI_ALPHACLIP && c.a - 0.001 < 0.0) discard;
    o_color = vec4(c.rgb * c.a, c.a);
}
