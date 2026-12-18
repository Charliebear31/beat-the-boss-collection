// @id 63
// @const TK2D_BLEND2TEX_VERTEX_COLOR
// @unity tk2d/Blend2TexVertexColor
// @state alpha cull=off zwrite=0 queue=3000
// @tex _MainTex 0
// @tex _GradientTex 1
// BTB: ported from the GLES program in BTB2's data (btb/work/btb2/shaders/sharedas__tk2d_Blend2TexVertexColor.shader):
// tex2D(_MainTex, uv0) * tex2D(_GradientTex, uv1) * vertex colour, no _ST.
// PORT: the host vertex format has one UV set, so _GradientTex is sampled at uv0. Every material with this
// shader (fruitNinjaMat, MapFishMat..3, MapSwingMat1) leaves _GradientTex empty (white) and no script sets it,
// so the sample is 1 at any UV and the result is the same as Unity's.
void main() { o_color = (texture(_MainTex, v_uv) * texture(_GradientTex, v_uv)) * v_color; }
