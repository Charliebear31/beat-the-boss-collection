// @id 52
// @const TK2D_SOLID_VERTEX_COLOR
// @unity tk2d/SolidVertexColor
// @state opaque cull=off zwrite=1 queue=2000
// @tex _MainTex 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/tk2d_SolidVertexColor.shader, LOD 110).
void main() { o_color = texture(_MainTex, v_uv) * v_color; }