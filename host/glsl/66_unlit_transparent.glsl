// @id 66
// @const UNLIT_TRANSPARENT
// @unity Unlit/Transparent
// @state alpha cull=back zwrite=0 queue=3000
// @param _MainTex_ST 0
// @tex _MainTex 0
// @default _MainTex_ST 1 1 0 0
// BTB: ported from the GLES program in BTB2's data (btb/work/btb2/shaders/builtin_f000__Unlit_Transparent.shader):
// tex2D(_MainTex, uv * _MainTex_ST), Blend SrcAlpha OneMinusSrcAlpha, ZWrite Off.
void main() { o_color = texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw); }
