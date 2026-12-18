// @id 27
// @const UNLIT_JUICE_LOCAL
// @unity Unlit/JuiceLocal
// @lib unity
// @vs juice
// @define JG_JUICE_WORLD false
// @state addone cull=back zwrite=0 queue=3000
// @param _MinAmp 0.x
// @param _Amp 0.y
// @param _Speed 0.z
// @param _Frequency 0.w
// @param _ColorSpeed 1.x
// @param _ColorFrequency 1.y
// @src Unlit_JuiceLocal p0.0 fragment b7, vertex b2 (object position)
void main() { o_color = vec4(jg_unity_fog(v_color.rgb, v_world), 1.0); }
