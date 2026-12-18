// @id 17
// @const FAST_BUBBLE
// @unity Custom/Fast Bubble
// @vs fast_bubble
// @state addone cull=back zwrite=0 queue=3000
// @param _Color 0
// @param _Amp 1.x
// @param _Freq 1.y
// @param _Speed 1.z
// @param _Offset 1.w
// @param _FalloffDistance 2.x
// @param _FalloffOffset 2.y
// @tex _Cube 0
// @src Custom_Fast_Bubble p0.0 fragment b3, vertex b1
// Iridescent additive bubble: hue from the reflection angle, time, the cubemap's brightness and the object
// position. _Cube is a cubemap in Unity; here it is sampled as a lat-long 2D map (the converter unwraps
// it). Blend One One, alpha 0. _Color is declared but not read.
void main() {
    vec3 r = normalize(v_extra.xyz);
    vec3 cube = jg_latlong(_Cube, normalize(jg_obj2world_dir_fs(r)));
    float s = cube.r + cube.g + cube.b;
    vec3 d = v_world - u_cam.xyz;
    float dist = length(d);
    float fade = exp2(log2(max(1.0 - dist * 0.000667, 0.0)) * 1.5);
    vec3 vn = d / dist;
    float x = dot(r, -vn);
    x *= x;
    float y = length(vn + r) * 0.5;
    y *= y;
    float A = y * y * 0.8 + 0.2;
    vec3 objPos = vec3(u_model[0].w, u_model[1].w, u_model[2].w);
    float h = fract(x * 0.25 + u_globals[7].x * 10.0 + s + (objPos.x + objPos.y + objPos.z) * 0.01);
    vec3 k = vec3(clamp(abs(h * 6.0 - 3.0) - 1.0, 0.0, 1.0), clamp(2.0 - abs(h * 6.0 - 2.0), 0.0, 1.0),
                  clamp(2.0 - abs(h * 6.0 - 4.0), 0.0, 1.0));
    float m = (1.0 - A * A) * 0.25 + 0.25;
    o_color = vec4((k * m + (1.0 - m)) * (fade * A * A), 0.0);
}
