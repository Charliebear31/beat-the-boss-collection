// Custom/Droplet vertex (dump Custom_Droplet p0.0 vertex b7): wobble along the normal by
// sin(2 * sum(q) + 3 * _Time.z) * 0.1, q = world * 1/3 + 2 * object position; q goes to the fragment.
void main() {
    vec3 q = jg_obj2world(a_pos) * 0.333333 + 2.0 * a_pos;
    float s = sin(2.0 * (q.x + q.y + q.z) + u_globals[7].z * 3.0);
    jg_vs_out(a_pos + a_normal * 0.1 * s, a_normal);
    v_uv = a_uv * _MainTex_ST.xy + _MainTex_ST.zw;
    v_extra = vec4(q, 1.0);
}
