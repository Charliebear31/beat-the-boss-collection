// @id 29
// @const UNLIT_JUICE_TITLE
// @unity Unlit/JuiceTitle
// @lib unity
// @vs juice_title
// @state addone cull=back zwrite=0 queue=3000
// @param _MinAmp 0.x
// @param _Amp 0.y
// @param _Speed 0.z
// @param _Frequency 0.w
// @param _ColorSpeed 1.x
// @param _ColorFrequency 1.y
// @param _WobbleAmp 1.z
// @param _WobbleSpeed 1.w
// @param _WobbleFrequency 2.x
// @param _WobTime 2.y
// @param _Fade 2.z
// @src Unlit_JuiceTitle p0.0 fragment b7 / b8 (FOG_LINEAR) / b9 (FOG_EXP2), vertex b2
void main() { o_color = vec4(jg_unity_fog(v_color.rgb, v_world), 1.0); }