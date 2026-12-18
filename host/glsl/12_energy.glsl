// @id 12
// @const ENERGY
// @unity Custom/Energy
// @lib unity turb droplet
// @vs energy
// @state premul cull=back zwrite=0 queue=3000
// @param _Color 0
// @param _MainTex_ST 1
// @param _Glossiness 2.x
// @param _Metallic 2.y
// @param _SinScale 2.z
// @param _Turbulence 2.w
// @param _TurbScale 3.x
// @param _Hue 3.y
// @param _ColorStrength 3.z
// @param _ColorAmp 3.w
// @param _RotateSpeed 4.x
// @param _WaveAmp 4.y
// @param _WaveMinAmp 4.z
// @param _WaveFreq 4.w
// @param _WaveLocalFreq 5.x
// @param _WaveNormShare 5.y
// @param _WaveSpeed 5.z
// @tex _MainTex 0
// @tex _NoiseTex 1
// @src Custom_Energy p0.0 FORWARDBASE fragment b39 (same program as Droplet), vertex b7 (wave)
void main() { o_color = jg_droplet_frag(); }
