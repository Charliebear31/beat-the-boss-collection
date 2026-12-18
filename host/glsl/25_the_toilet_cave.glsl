// @id 25
// @const THE_TOILET_CAVE
// @unity Volumetric/TheToiletCave
// @lib unity skyfog turb volumetric cave
// @vs toilet_cave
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
// @param _Speed 3.z
// @param _SwellAmp 3.w
// @param _SwellFreq 4.x
// @src Volumetric_TheToiletCave p0.0 FORWARDBASE fragment b39 (= TheCave), vertex b7 (swell)
void main() { o_color = jg_cave_frag(v_world, _Speed); }