// Full-screen post-effect quad: a_pos.xy = clip-space corners (-1..1), a_uv = 0..1 (Graphics.Blit).
void main() {
    gl_Position = vec4(a_pos.xy, 0.0, 1.0);
    v_world = vec3(0.0);
    v_normal = vec3(0.0, 0.0, 1.0);
    v_uv = a_uv;
    v_color = a_color;
    v_extra = vec4(0.0);
}
