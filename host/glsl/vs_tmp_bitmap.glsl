// TextMeshPro/Bitmap vertex (dump TextMeshPro_Bitmap p0.0 vertex b1): pixel-snapped quads, colour * _FaceColor,
// face uv unpacked from texcoord1.x (here a_normal.x, see vs_tmp_mobile.glsl).
out vec4 v_tmask;
out vec2 v_tface;
void main() {
    vec2 sp = u_globals[24].xy;
    vec2 p = a_pos.xy + vec2(_VertexOffsetX, _VertexOffsetY) + vec2(0.5) / sp; // UnityPixelSnap half-pixel (w = 1)
    vec3 w = jg_obj2world(vec3(p, a_pos.z));
    vec4 clip = u_proj * (u_view * vec4(w, 1.0));
    vec2 hs = sp * 0.5;
    clip.xy = roundEven(clip.xy / clip.w * hs) / hs * clip.w;
    gl_Position = clip;
    v_world = w;
    v_normal = vec3(0.0, 0.0, -1.0);
    v_uv = a_uv;
    v_color = a_color * _FaceColor;
    float hi = floor(a_normal.x * 0.000244);
    v_tface = vec2(hi, a_normal.x - hi * 4096.0) * _FaceTex_ST.xy * 0.001953 + _FaceTex_ST.zw;
    vec4 r = clamp(_ClipRect, -2e10, 2e10);
    v_tmask.xy = p * 2.0 - r.xy - r.zw;
    vec2 ps = clip.w / abs(vec2(u_proj[0][0], u_proj[1][1]) * sp);
    v_tmask.zw = 0.25 / (vec2(_MaskSoftnessX, _MaskSoftnessY) * 0.25 + ps);
    v_extra = vec4(0.0);
}
