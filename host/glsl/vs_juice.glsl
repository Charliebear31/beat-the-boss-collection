// Unlit/Juice family vertex (dump Unlit_Juice / Unlit_JuiceLocal / Unlit_JuiceLocal_Opaque p0.0 vertex b2):
// s = sum of the world (Juice) or object (JuiceLocal*) position (JG_JUICE_WORLD picks it);
// push along the normal by _MinAmp + (sin(s * _Frequency + _Time.x * _Speed) + 1) * _Amp / 2;
// colour = HSV(hue (s * _ColorFrequency + _Time.x * _ColorSpeed) * 0.2, sat 0.3 + 0.35 (1 + sin(same)), 1).
void main() {
    vec3 sp = JG_JUICE_WORLD ? jg_obj2world(a_pos) : a_pos;
    float s = sp.x + sp.y + sp.z;
    float amp = (sin(u_globals[7].x * _Speed + s * _Frequency) + 1.0) * _Amp * 0.5 + _MinAmp;
    float c = u_globals[7].x * _ColorSpeed + s * _ColorFrequency;
    vec3 k = clamp(abs(fract(c * 0.2 + vec3(1.0, 0.666667, 0.333333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
    jg_vs_out(a_pos + a_normal * amp, a_normal);
    v_color = vec4((k - 1.0) * ((sin(c) + 1.0) * 0.35 + 0.3) + 1.0, 1.0);
}
