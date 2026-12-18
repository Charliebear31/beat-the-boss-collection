// @id 57
// @const PARTICLES_ADDITIVE_SOFT
// @unity Particles/Additive (Soft)
// @state softadd cull=off zwrite=0 queue=3000
// @param _MainTex_ST 1
// @tex _MainTex 0
// @default _MainTex_ST 1 1 0 0
// BTB: ported from the GLES program in the game's own data (btb/work/btb1/shaders/builtin_Particles_Additive__Soft_.shader, fileID 202). Blend One OneMinusSrcColor.
void main() {
    vec4 c = v_color * texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw);
    c.rgb *= c.a;
    o_color = c;
}