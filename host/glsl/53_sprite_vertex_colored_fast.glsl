// @id 53
// @const SPRITE_VERTEX_COLORED_FAST
// @unity Sprite/Vertex Colored, Fast
// @state alpha cull=off zwrite=0 queue=3000
// @tex _MainTex 0
// BTB: fixed function only (export Shader/Sprite Vertex Colored_ Fast.shader): combine texture * primary.
void main() { o_color = texture(_MainTex, v_uv) * v_color; }