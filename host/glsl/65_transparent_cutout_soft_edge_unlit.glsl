// @id 65
// @const TRANSPARENT_CUTOUT_SOFT_EDGE_UNLIT
// @unity Transparent/Cutout/Soft Edge Unlit
// @state opaque cull=off zwrite=1 queue=2450
// @param _Color 0
// @param _MainTex_ST 1
// @param _Cutoff 2.x
// @tex _MainTex 0
// @default _Color 1 1 1 1
// @default _MainTex_ST 1 1 0 0
// @default _Cutoff 0.5
// BTB: ported from the GLES program in BTB2's data (btb/work/btb2/shaders/builtin_f000__Transparent_Cutout_Soft_Edge_Unlit.shader),
// first pass: col = _Color * tex2D(_MainTex, uv * _MainTex_ST); discard when col.a < _Cutoff; Cull Off.
// The second pass ("RequireOption"="SoftVegetation", blended soft edge) does not run: every quality level the
// game can use (Fastest = m_CurrentQuality 0, Android default Simple) has softVegetation 0.
void main() {
    vec4 col = _Color * texture(_MainTex, v_uv * _MainTex_ST.xy + _MainTex_ST.zw);
    if (col.a - _Cutoff < 0.0) discard;
    o_color = col;
}
