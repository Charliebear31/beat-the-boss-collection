// Full-screen background: a_pos.xy is the clip-space corner (-1..1), drawn at the far plane. v_world is the
// camera position plus the world-space view ray (what SkyFog.cs passes as the frustum corner rays).
void main() {
    vec3 rv = vec3(a_pos.x / u_proj[0][0], a_pos.y / u_proj[1][1], 1.0);
    vec3 rw = vec3(dot(vec3(u_view[0][0], u_view[0][1], u_view[0][2]), rv),
                   dot(vec3(u_view[1][0], u_view[1][1], u_view[1][2]), rv),
                   dot(vec3(u_view[2][0], u_view[2][1], u_view[2][2]), rv));
    v_world = u_cam.xyz + rw;
    v_normal = vec3(0.0, 1.0, 0.0);
    v_uv = a_uv;
    v_color = a_color;
    v_extra = vec4(rw, 0.0);
    gl_Position = vec4(a_pos.xy, 1.0, 1.0);
}
