// Custom/Fast Bubble vertex (dump Custom_Fast_Bubble p0.0 vertex b1): wobble along the normal, growing
// with distance (sqrt((dist - _FalloffOffset) / _FalloffDistance), max 1); world reflection vector out.
void main() {
    vec3 n = normalize(jg_obj2world_dir(a_normal));
    vec3 w = jg_obj2world(a_pos);
    vec3 v = normalize(u_cam.xyz - w);
    float f = min(sqrt(max(length(w - u_cam.xyz) - _FalloffOffset, 0.0) / _FalloffDistance), 1.0);
    float s = _Amp * sin((a_pos.x + a_pos.y + a_pos.z) * (_Freq * 3.0) + u_globals[7].x * 69.0 * _Speed) + _Offset;
    jg_vs_out(a_pos + a_normal * 0.2 * f * s, a_normal);
    v_world = w;
    v_extra = vec4(reflect(-v, n), 0.0);
}
