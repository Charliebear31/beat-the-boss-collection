// @id 30
// @const UNLIT_UNLIT_JUICE
// @unity Unlit/Unlit Juice
// @lib unity turb
// @state addone cull=back zwrite=0 queue=3000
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
// @src Unlit_Unlit_Juice p0.0 fragment b3, vertex b1
// The Droplet colour unlit: out = (1 - (hue colour + _Color.rgb, _Color.a)) * min(distance / 10, 1),
// Blend One One. _MainTex / _Glossiness / _Metallic are declared but not read.
void main() {
    vec3 wp = v_world;
    float a = (u_globals[7].y * _RotateSpeed + wp.y) * _SinScale;
    float s1 = sin(a * 0.25 + jg_turbulence(_NoiseTex, wp / _TurbScale * 0.25) * _Turbulence) + 1.0;
    vec3 c = jg_hue2rgb(s1 * _ColorAmp * 0.5 + _Hue) * (sin(s1 * 4.0) + 0.5) * _ColorStrength + _Color.rgb;
    o_color = (1.0 - vec4(c, _Color.a)) * min(length(u_cam.xyz - wp) * 0.1, 1.0);
}