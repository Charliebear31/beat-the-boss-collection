// Custom/VertexDamage(Transparent) vertex (dump Custom_VertexDamage p0.0 vertex b7): dents
// d = 0.5 - frac((z+y, z+x, y+x) * _Frequency), pos += d * _Amp; the vertex colour is darkened by the dent
// depth: colour.rgb * max(1 - 4 (sum(d) * _Amp)^2, 0.1). uv: _MainTex_ST in v_uv, _BumpMap_ST in v_extra.
void main() {
    vec3 d = 0.5 - fract(vec3(a_pos.z + a_pos.y, a_pos.z + a_pos.x, a_pos.y + a_pos.x) * _Frequency);
    jg_vs_out(a_pos + d * _Amp, a_normal);
    float s = (d.x + d.y + d.z) * _Amp;
    v_color = vec4(a_color.rgb * max(1.0 - 4.0 * s * s, 0.1), a_color.a);
    v_uv = a_uv * _MainTex_ST.xy + _MainTex_ST.zw;
    v_extra = vec4(a_uv * _BumpMap_ST.xy + _BumpMap_ST.zw, 0.0, 0.0);
}
