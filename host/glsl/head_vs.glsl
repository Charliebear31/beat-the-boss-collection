// Vertex head of every game shader. v_extra is a free varying for shaders that need one more (screen
// position, object-space position...); the common vertex shader writes the object-space position to it.
uniform mat4 u_proj;
uniform mat4 u_view;
uniform vec4 u_model[3];
uniform vec4 u_params[16];
uniform vec4 u_globals[32];
uniform vec4 u_cam;
in vec3 a_pos;
in vec3 a_normal;
in vec2 a_uv;
in vec4 a_color;
out vec3 v_world;
out vec3 v_normal;
out vec2 v_uv;
out vec4 v_color;
out vec4 v_extra;

vec3 jg_obj2world(vec3 p) { vec4 q = vec4(p, 1.0); return vec3(dot(u_model[0], q), dot(u_model[1], q), dot(u_model[2], q)); }
vec3 jg_obj2world_dir(vec3 n) { return vec3(dot(u_model[0].xyz, n), dot(u_model[1].xyz, n), dot(u_model[2].xyz, n)); }

// Standard outputs for an object-space position/normal (UnityObjectToClipPos, UnityObjectToWorldNormal for
// uniform scale).
void jg_vs_out(vec3 p, vec3 n) {
    vec3 w = jg_obj2world(p);
    v_world = w;
    v_normal = normalize(jg_obj2world_dir(n));
    v_uv = a_uv;
    v_color = a_color;
    v_extra = vec4(p, 1.0);
    gl_Position = u_proj * (u_view * vec4(w, 1.0));
}
