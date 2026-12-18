// @id 56
// @const PARTICLES_ADDITIVE
// @unity Particles/Additive
// @state add cull=off zwrite=0 queue=3000
// @param _TintColor 0
// @param _MainTex_ST 1
// @tex _MainTex 0
// @default _TintColor 0.5 0.5 0.5 0.5
// @default _MainTex_ST 1 1 0 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/builtin_Particles_Additive.shader, Unity 4 built-in, fileID 200).
// AlphaTest Greater 0.01 (Unity 4 GLES emulates it with a discard). ColorMask RGB only drops alpha writes.
void main() {
    vec4 c = 2.0 * v_color * _TintColor * texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw);
    if (c.a <= 0.01) discard;
    o_color = c;
}