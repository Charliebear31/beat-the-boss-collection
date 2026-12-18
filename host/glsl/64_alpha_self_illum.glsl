// @id 64
// @const ALPHA_SELF_ILLUM
// @unity AlphaSelfIllum
// @state alpha cull=back zwrite=1 queue=3000
// @param _Color 0
// @param _MainTex_ST 1
// @tex _MainTex 0
// @default _Color 1 1 1 1
// @default _MainTex_ST 1 1 0 0
// BTB: ported from the GLES program in BTB2's data (btb/work/btb2/shaders/sharedas__AlphaSelfIllum.shader):
// tex2D(_MainTex, uv * _MainTex_ST) * _Color, Blend SrcAlpha OneMinusSrcAlpha, ZWrite and Cull left at
// Unity's defaults (On, Back), Queue Transparent.
void main() { o_color = texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw) * _Color; }
