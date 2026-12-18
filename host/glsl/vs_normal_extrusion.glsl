// Example/Normal Extrusion vertex (dump Example_Normal_Extrusion p0.0 vertex b10): push along the normal by
// _MinAmp + (sin(sum(world) * _Frequency + _Time.x * _Speed) + 1) * _Amp * 0.5.
void main() {
    vec3 w = jg_obj2world(a_pos);
    float a = (sin((w.x + w.y + w.z) * _Frequency + u_globals[7].x * _Speed) + 1.0) * _Amp * 0.5 + _MinAmp;
    jg_vs_out(a_pos + a_normal * a, a_normal);
    v_uv = a_uv * _MainTex_ST.xy + _MainTex_ST.zw;
}
