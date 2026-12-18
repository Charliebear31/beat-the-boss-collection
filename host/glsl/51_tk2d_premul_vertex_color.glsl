// @id 51
// @const TK2D_PREMUL_VERTEX_COLOR
// @unity tk2d/PremulVertexColor
// @state premul cull=off zwrite=0 queue=3000
// @tex _MainTex 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/tk2d_PremulVertexColor.shader, LOD 110). Blend One OneMinusSrcAlpha.
void main() { o_color = texture(_MainTex, v_uv) * v_color; }