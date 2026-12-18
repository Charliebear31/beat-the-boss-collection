// @id 54
// @const MOBILE_PARTICLES_ADDITIVE
// @unity Mobile/Particles/Additive
// @state add cull=off zwrite=0 queue=3000
// @tex _MainTex 0
// BTB: fixed function only (export Shader/Mobile-Particle-Add.shader): Blend SrcAlpha One, texture * primary.
void main() { o_color = texture(_MainTex, v_uv) * v_color; }