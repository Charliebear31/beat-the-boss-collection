// @id 2
// @const NEW_WORLD_BLENDED
// @unity Custom/NewWorld_Blended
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
// @tex _Tex1 1
// @tex _Tex2 2
// @tex _Tex3 3
// @src Custom_NewWorld_Blended p0.0 FORWARDBASE fragment b39/b41 (DIRECTIONAL LIGHTPROBE_SH [SHADOWS_SCREEN]), vertex b7
// Overworld/cave/dungeon ground. The four textures are used as grey channels (r,g,b,a of the A/B blend and
// the rock texture), mixed by the world normal and the mesh colours (NewWorld.GenMeshData), then the
// result goes through HSV. _Color and _Tex1 are declared but the compiled program never reads them.
// Shadows (SHADOWS_SCREEN) are not done: attenuation 1.
void main() {
    vec2 uv = v_uv * _MainTex_ST.xy + _MainTex_ST.zw;
    vec3 nw = v_normal;
    float tri = 1.0 - abs(2.0 * _Blend - 1.0); // (not 2.0 * abs(x): CafeGLSL drops the abs, NOTES.md)
    float t = _Blend * (1.0 - tri) + tri * v_color.r;
    vec4 hsvo = mix(_HSVOffsetA, _HSVOffsetB, t);
    vec4 va = mix(_ValArgsA, _ValArgsB, t);
    vec4 c = mix(texture(_MainTex, uv), texture(_Tex2, uv), t);
    vec4 t3 = texture(_Tex3, uv);
    float ny2 = nw.y * nw.y;
    va.w *= 1.0 - ny2;
    float s = sin(v_color.r * hsvo.w + va.w);
    float g = max(ny2 * ny2 * v_color.a * (t3.a * 0.25 + 0.75) - 0.5, 0.0) * 2.0;
    float g2 = g * g;
    float k = 0.5 * s + 1.0;
    float x = c.r * (1.0 - k) + c.g * k;
    float y = c.b * (1.0 - k) + c.a * k;
    float v = (x * ny2 + y * (1.0 - ny2)) * (1.0 - g2) + (t3.r + t3.g + t3.b) * 0.333333 * g2;
    float ss = v * v * (3.0 - 2.0 * v);
    float hue = -((s + 1.0) * ss * 0.075 + va.w * 0.15) * va.x - t3.r * g2 * 0.15;
    float sat = (1.0 - abs(2.0 * v - 1.0)) * va.y * 0.75;
    vec3 albedo = jg_hsv2rgb(hsvo.xyz + vec3(hue, sat, va.z * ss));

    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo, _Metallic, specColor, omr);
    vec3 col = jg_lit(diff, specColor, omr, _Glossiness, 1.0, normalize(nw), v_world);
    o_color = vec4(jg_final(col, v_world), 1.0);
}
