// @id 55
// @const MOBILE_PARTICLES_ALPHA
// @unity Mobile/Particles/Alpha Blended
// @state alpha cull=off zwrite=0 queue=3000
// @tex _MainTex 0
// BTB: fixed function only (export Shader/Mobile-Particle-Alpha.shader): texture * primary.
void main() { o_color = texture(_MainTex, v_uv) * v_color; }