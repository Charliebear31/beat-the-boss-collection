// @id 58
// @const PARTICLES_ALPHA_BLENDED
// @unity Particles/Alpha Blended
// @unity Particles/Alpha Blended_IgnoreFog
// @state alpha cull=off zwrite=0 queue=3000
// @param _TintColor 0
// @param _MainTex_ST 1
// @tex _MainTex 0
// @default _TintColor 0.5 0.5 0.5 0.5
// @default _MainTex_ST 1 1 0 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/builtin_Particles_Alpha_Blended.shader, fileID 203). AlphaTest Greater 0.01 -> discard.
// Particles/Alpha Blended_IgnoreFog (the game's own copy, fixed function: _TintColor * primary, then
// texture * previous double, AlphaTest Greater 0.01) computes the same thing; fog is off in BTB anyway.
void main() {
    vec4 c = 2.0 * v_color * _TintColor * texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw);
    if (c.a <= 0.01) discard;
    o_color = c;
}