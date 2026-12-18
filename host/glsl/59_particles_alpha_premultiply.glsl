// @id 59
// @const PARTICLES_ALPHA_PREMULTIPLY
// @unity Particles/Alpha Blended Premultiply
// @state premul cull=off zwrite=0 queue=3000
// @param _MainTex_ST 1
// @tex _MainTex 0
// @default _MainTex_ST 1 1 0 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/builtin_Particles_Alpha_Blended_Premultiply.shader). Used by Default-Particle (fileID 10301).
void main() { o_color = v_color * texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw) * v_color.a; }