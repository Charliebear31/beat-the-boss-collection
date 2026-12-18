// @id 10
// @const DROPLET
// @unity Custom/Droplet
// @lib unity turb droplet
// @vs droplet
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
// @tex _MainTex 0
// @tex _NoiseTex 1
// @src Custom_Droplet p0.0 FORWARDBASE fragment b39 (DIRECTIONAL LIGHTPROBE_SH), vertex b7
// Surface: c = _MainTex * _Color + hue-cycling colour from the noise turbulence; Albedo = Emission = 1 - c
// (the compiled program inverts it). Transparent queue, Blend One OneMinusSrcAlpha, alpha 1.
void main() { o_color = jg_droplet_frag(); }
