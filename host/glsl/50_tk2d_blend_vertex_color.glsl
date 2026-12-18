// @id 50
// @const TK2D_BLEND_VERTEX_COLOR
// @unity tk2d/BlendVertexColor
// @state alpha cull=off zwrite=0 queue=3000
// @tex _MainTex 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/tk2d_BlendVertexColor.shader, LOD 110).
void main() { o_color = texture(_MainTex, v_uv) * v_color; }