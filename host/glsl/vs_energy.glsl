// Custom/Energy vertex (dump Custom_Energy p0.0 vertex b7): wave displacement
// amp = _WaveAmp * (0.5 + 0.5 sin(_WaveLocalFreq * sum(obj) + _WaveSpeed * _Time.z + _WaveFreq * sum(world)))
//       + _WaveMinAmp, along _WaveNormShare * normal + (1 - _WaveNormShare); q as Droplet.
void main() {
    vec3 w = jg_obj2world(a_pos);
    vec3 q = w * 0.333333 + 2.0 * a_pos;
    float ph = (a_pos.x + a_pos.y + a_pos.z) * _WaveLocalFreq + _WaveSpeed * u_globals[7].z + _WaveFreq * (w.x + w.y + w.z);
    float amp = _WaveAmp * (sin(ph) * 0.5 + 0.5) + _WaveMinAmp;
    vec3 dir = _WaveNormShare * a_normal + (1.0 - _WaveNormShare);
    jg_vs_out(a_pos + dir * amp, a_normal);
    v_uv = a_uv * _MainTex_ST.xy + _MainTex_ST.zw;
    v_extra = vec4(q, 1.0);
}
