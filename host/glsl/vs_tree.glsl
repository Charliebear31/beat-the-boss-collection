// Custom/TreeStandard vertex (dump p0.0 vertex b7): sway. q = (x, y^2, z) * 0.9 + world * 0.1;
// a = (sin(sum(q) * _Frequency + _Time.x * _Speed) + 1) / 2 * _Amp + _MinAmp; pos += (a x, a y, 0.1 a z).
void main() {
    vec3 q = vec3(a_pos.x, a_pos.y * a_pos.y, a_pos.z) * 0.9 + jg_obj2world(a_pos) * 0.1;
    float a = (sin((q.x + q.y + q.z) * _Frequency + u_globals[7].x * _Speed) + 1.0) * 0.5 * _Amp + _MinAmp;
    vec3 d = a * a_pos;
    jg_vs_out(a_pos + vec3(d.x, d.y, d.z * 0.1), a_normal);
    v_uv = a_uv * _MainTex_ST.xy + _MainTex_ST.zw;
}
