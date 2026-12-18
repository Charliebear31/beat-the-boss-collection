// @id 36
// @const HSV_NORMAL_BLENDED
// @unity Custom/HSVNormalBlended
// @lib unity skyfog
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _Blend 2.x
// @param _Glossiness 2.y
// @param _Metallic 2.z
// @param _HSVOffsetA 3
// @param _HSVOffsetB 4
// @param _ValArgsA 5
// @param _ValArgsB 6
// @tex _MainTex 0
// @tex _Tex2 1
// @src Custom_HSVNormalBlended p0.0 FORWARDBASE fragment b39, vertex b7
// NewWorld_Blended's HSV ground without the rock texture (dungeon floors): A/B weights from a triangle wave
// of (colour.r + colour.g + colour.b + _Blend); Metallic and Smoothness scaled by a triangle wave of 3v.
float jg_tri(float x) { float s = x >= -x ? 1.0 : -1.0; return s * fract(x * s); }
void main() {
    vec2 uv = v_uv * _MainTex_ST.xy + _MainTex_ST.zw;
    float u = 0.5 - jg_tri(v_color.r + _Blend + v_color.g + v_color.b);
    float wb = abs(2.0 * u); // (not 2.0 * abs(x): CafeGLSL drops the abs, NOTES.md)
    float wa = 1.0 - abs(2.0 * u);
    vec4 hsvo = _HSVOffsetA * wa + _HSVOffsetB * wb;
    vec4 va = _ValArgsA * wa + _ValArgsB * wb;
    vec4 c = texture(_MainTex, uv) * wa + texture(_Tex2, uv) * wb;
    float ny2 = v_normal.y * v_normal.y;
    va.w *= 1.0 - ny2;
    float s = sin(v_color.r * hsvo.w + va.w);
    float k = 0.5 * s + 1.0;
    float x = c.r * (1.0 - k) + c.g * k;
    float y = c.b * (1.0 - k) + c.a * k;
    float v = x * ny2 + y * (1.0 - ny2);
    float ss = v * v * (3.0 - 2.0 * v);
    float hue = -(((s + 1.0) * ss * 0.075 + va.w * 0.15) * va.x);
    float sat = (1.0 - abs(2.0 * v - 1.0)) * va.y * 0.75;
    vec3 albedo = jg_hsv2rgb(hsvo.xyz + vec3(hue, sat, va.z * ss));
    float w = abs(jg_tri(v * 3.0) - 0.5);
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, w * _Metallic, specColor, omr);
    vec3 col = jg_lit(diff, specColor, omr, w * _Glossiness, 1.0, normalize(v_normal), v_world);
    o_color = vec4(jg_final(col, v_world), 1.0);
}
