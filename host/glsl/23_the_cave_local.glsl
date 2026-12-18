// @id 23
// @const THE_CAVE_LOCAL
// @unity Volumetric/TheCave_Local
// @lib unity skyfog turb volumetric cave
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _Glossiness 2.x
// @param _Metallic 2.y
// @param _HueScale 2.z
// @param _SinScale 2.w
// @param _Turbulence 3.x
// @param _TurbScale 3.y
// @tex _MainTex 0
// @tex _NoiseTex 1
// @src Volumetric_TheCave_Local p0.0 FORWARDBASE fragment b39, vertex b7 (object position, no _Speed)
void main() { o_color = jg_cave_frag(v_extra.xyz, 1.0); }