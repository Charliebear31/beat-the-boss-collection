// @id 28
// @const UNLIT_JUICE_LOCAL_OPAQUE
// @unity Unlit/JuiceLocal Opaque
// @lib unity skyfog
// @vs juice
// @define JG_JUICE_WORLD false
// @state opaque cull=back zwrite=1 queue=2000
// @param _MinAmp 0.x
// @param _Amp 0.y
// @param _Speed 0.z
// @param _Frequency 0.w
// @param _ColorSpeed 1.x
// @param _ColorFrequency 1.y
// @src Unlit_JuiceLocal_Opaque p0.0 fragment b7, vertex b2 (object position)
void main() { o_color = vec4(jg_final(v_color.rgb, v_world), 1.0); }
