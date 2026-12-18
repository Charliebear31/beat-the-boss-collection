// TextMeshPro/Distance Field vertex (dump TextMeshPro_Distance_Field p0.0 vertex b1). texcoord1 in a_normal.xy
// (see vs_tmp_mobile.glsl); normal taken as (0,0,-1).
out vec4 v_tparam;   // alphaClip, scale, bias, weight
out vec4 v_tmask;    // clip rect data
out vec4 v_ttex;     // face uv (xy), outline uv (zw)
void main() {
    vec2 uv2 = a_normal.xy;
    vec3 p = vec3(a_pos.xy + vec2(_VertexOffsetX, _VertexOffsetY), a_pos.z);
    vec3 w = jg_obj2world(p);
    vec4 clip = u_proj * (u_view * vec4(w, 1.0));
    gl_Position = clip;
    v_world = w;
    v_normal = vec3(0.0, 0.0, -1.0);
    v_uv = a_uv;
    v_color = a_color;
    vec2 ps = clip.w / (abs(vec2(u_proj[0][0], u_proj[1][1]) * u_globals[24].xy) * vec2(_ScaleX, _ScaleY));
    v_tmask.zw = 0.25 / (vec2(_MaskSoftnessX, _MaskSoftnessY) * 0.25 + ps);
    float scale = inversesqrt(dot(ps, ps)) * (abs(uv2.y) * _GradientScale * (_Sharpness + 1.0));
    float lo = abs(scale) * (1.0 - _PerspectiveFilter);
    vec3 nw = normalize(jg_obj2world_dir(vec3(0.0, 0.0, -1.0)));
    float sp = abs(dot(nw, normalize(u_cam.xyz - w))) * (scale - lo) + lo;
    float S = u_proj[3][3] == 0.0 ? sp : scale;
    float bold = uv2.y <= 0.0 ? 1.0 : 0.0;
    float weight = (mix(_WeightNormal, _WeightBold, bold) * 0.25 + _FaceDilate) * _ScaleRatioA * 0.5;
    float h = 0.5 / S;
    float ac = (1.0 - _OutlineWidth * _ScaleRatioA - _OutlineSoftness * _ScaleRatioA) * 0.5 - h - weight;
    v_tparam = vec4(ac, S, h + (0.5 - weight), weight);
    vec4 r = clamp(_ClipRect, -2e10, 2e10);
    v_tmask.xy = p.xy * 2.0 - r.xy - r.zw;
    float hi = floor(uv2.x * 0.000244);
    vec2 up = vec2(hi, uv2.x - hi * 4096.0) * 0.001953;
    v_ttex = vec4(up * _FaceTex_ST.xy + _FaceTex_ST.zw, up * _OutlineTex_ST.xy + _OutlineTex_ST.zw);
    v_extra = vec4(0.0);
}
