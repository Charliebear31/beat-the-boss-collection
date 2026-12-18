// @id 61
// @const GUI_TEXT
// @unity GUI/Text Shader
// @state alpha cull=off zwrite=0 queue=3000 ztest=always
// @param _Color 0
// @param _MainTex_ST 1
// @tex _MainTex 0
// @default _Color 1 1 1 1
// @default _MainTex_ST 1 1 0 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/builtin_GUI_Text_Shader.shader): colour = vertex * _Color, alpha * font texture alpha.
void main() {
    vec4 c = v_color * _Color;
    o_color = vec4(c.rgb, c.a * texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw).a);
}