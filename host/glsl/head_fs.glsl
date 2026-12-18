// Fragment head of every game shader (the host prepends "#version 330 core").
uniform mat4 u_proj;
uniform mat4 u_view;
uniform vec4 u_model[3];
uniform vec4 u_params[16];
uniform vec4 u_globals[32];
uniform vec4 u_cam;
uniform sampler2D u_tex0;
uniform sampler2D u_tex1;
uniform sampler2D u_tex2;
uniform sampler2D u_tex3;
uniform sampler2D u_tex4;
uniform sampler2D u_tex5;
uniform sampler2D u_tex6;
uniform sampler2D u_tex7;
in vec3 v_world;
in vec3 v_normal;
in vec2 v_uv;
in vec4 v_color;
in vec4 v_extra;
out vec4 o_color;

vec3 jg_obj2world_dir_fs(vec3 n) { return vec3(dot(u_model[0].xyz, n), dot(u_model[1].xyz, n), dot(u_model[2].xyz, n)); }
// A Unity cubemap sampled as a lat-long 2D map (the host has 2D textures only; the asset converter
// unwraps cubemaps: u = atan2(x, z) / 2pi + 0.5, v = asin(y) / pi + 0.5).
vec3 jg_latlong(sampler2D t, vec3 d) {
    vec2 uv = vec2(atan(d.x, d.z) * 0.159155 + 0.5, asin(clamp(d.y, -1.0, 1.0)) * 0.31831 + 0.5);
    return texture(t, uv).rgb;
}
