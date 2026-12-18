// @id 60
// @const PARTICLES_ADDITIVE_LAYER
// @unity Particles/Additive_Layer
// @state add cull=off zwrite=0 queue=3001
// @param _TintColor 0
// @param _MainTex_ST 1
// @tex _MainTex 0
// @default _TintColor 0.5 0.5 0.5 0.5
// @default _MainTex_ST 1 1 0 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/Particles_Additive_Layer.shader, the game's own; Queue Transparent+1). AlphaTest Greater 0.01.
void main() {
    vec4 c = 2.0 * v_color * _TintColor * texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw);
    if (c.a <= 0.01) discard;
    o_color = c;
}