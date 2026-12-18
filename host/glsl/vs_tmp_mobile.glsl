// TextMeshPro/Mobile/Distance Field vertex (dump TextMeshPro_Mobile_Distance_Field p0.0 vertex b4,
// OUTLINE_ON UNDERLAY_ON). TMP's texcoord1 (x = packed face uv, y = scale, negative = bold) comes in
// a_normal.xy: the host vertex has one uv set and text quads all face -Z, so the normal is taken as (0,0,-1).
out vec4 v_face;     // faceColor (premultiplied)
out vec4 v_outline;  // lerp(face, outline, outline fade)
out vec4 v_tparam;   // x scale, y/z outline edges, w face edge
out vec4 v_tmask;    // clip rect: xy = 2p - min - max, zw softness factor
out vec4 v_tul;      // underlay uv (xy), vertex alpha (z)
out vec2 v_tulp;     // underlay scale, edge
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
    vec4 fc = vec4(a_color.rgb, 1.0) * _FaceColor;
    vec4 face = vec4(fc.rgb * fc.a, _FaceColor.a);
    vec4 oc = vec4(_OutlineColor.rgb * _OutlineColor.a, _OutlineColor.a) - face;
    vec3 viewDir = normalize(u_cam.xyz - w);
    vec3 nw = normalize(jg_obj2world_dir(vec3(0.0, 0.0, -1.0)));
    vec2 ps = clip.w / (abs(vec2(u_proj[0][0], u_proj[1][1]) * u_globals[24].xy) * vec2(_ScaleX, _ScaleY));
    v_tmask.zw = 0.25 / (vec2(_MaskSoftnessX, _MaskSoftnessY) * 0.25 + ps);
    float scale = inversesqrt(dot(ps, ps)) * (abs(uv2.y) * _GradientScale * (_Sharpness + 1.0));
    float lo = (1.0 - _PerspectiveFilter) * abs(scale);
    float sp = abs(dot(nw, viewDir)) * (scale - lo) + lo;
    float S = u_proj[3][3] == 0.0 ? sp : scale;
    float S2 = S / (_OutlineSoftness * _ScaleRatioA * S + 1.0);
    float hw = _OutlineWidth * _ScaleRatioA * 0.5;
    float fade = sqrt(min(S2 * hw * 2.0, 1.0));
    v_face = face;
    v_outline = face + oc * fade;
    vec4 r = clamp(_ClipRect, -2e10, 2e10);
    v_tmask.xy = p.xy * 2.0 - r.xy - r.zw;
    float bold = uv2.y <= 0.0 ? 1.0 : 0.0;
    float weight = (mix(_WeightNormal, _WeightBold, bold) * 0.25 + _FaceDilate) * _ScaleRatioA;
    float bias = 0.5 - weight * 0.5;
    float e = bias * S2 - 0.5;
    v_tparam = vec4(S2, e - hw * S2, e + hw * S2, e);
    vec4 ua = vec4(_UnderlaySoftness, _UnderlayDilate, _UnderlayOffsetX, _UnderlayOffsetY) * _ScaleRatioC;
    v_tul = vec4(a_uv - ua.zw * _GradientScale / vec2(_TextureWidth, _TextureHeight), a_color.a, 0.0);
    float S3 = S / (ua.x * S + 1.0);
    v_tulp = vec2(S3, -(ua.y * 0.5) * S3 + (bias * S3 - 0.5));
    v_extra = vec4(0.0);
}
