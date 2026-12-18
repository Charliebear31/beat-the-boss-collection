// uGUI vertex (UI/Default 2021.3, dump unity_builtin_extra UI_Default p0 vertex b1 / UNITY_UI_CLIP_RECT
// variant): colour * _Color, TRANSFORM_TEX, and the RectMask2D soft-clip data in v_extra:
// xy = 2 * pos - clipMin - clipMax, zw = 0.25 / (0.25 * softness + |pixel size|).
// The including shader defines _Color, _MainTex_ST, _ClipRect, _UIMaskSoftnessX/Y.
void main() {
    vec3 w = jg_obj2world(a_pos);
    vec4 clip = u_proj * (u_view * vec4(w, 1.0));
    gl_Position = clip;
    v_world = w;
    v_normal = vec3(0.0, 0.0, -1.0);
    v_color = a_color * _Color;
    v_uv = a_uv * _MainTex_ST.xy + _MainTex_ST.zw;
    vec2 ps = clip.w / abs(vec2(u_proj[0][0], u_proj[1][1]) * u_globals[24].xy);
    vec4 r = clamp(_ClipRect, -2e10, 2e10);
    v_extra = vec4(a_pos.xy * 2.0 - r.xy - r.zw, 0.25 / (0.25 * vec2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(ps)));
}
