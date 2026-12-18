// @id 40
// @const SCREEN_FILTER_CLASSIC
// @unity Hidden/ScreenFilter
// @vs post
// @state opaque cull=off zwrite=0 queue=5000 ztest=always
// @param _Strength 0.x
// @param _Hurtness 0.y
// @tex _MainTex 0
// @src Hidden_ScreenFilter pass 0 "Saturate (Classic)" fragment b3 (the default "Filter" setting 0), vertex b1
// Post effect (ScreenFilter.cs OnRenderImage, Graphics.Blit): _MainTex = the frame. RGB -> HSV, the hue is
// pushed by over-bright values and by _Hurtness at the screen centre, saturation scaled by _Strength + 1,
// value lifted towards the edges when hurt. Needs the host to render the frame into a texture first.
// The other ten passes (Juicey, Juicey 2, Posterize, Depth, Plastic, Brightness/Saturation, Sea Sickness,
// Wiggly, Hueshift Edge Detect, None) are not translated.
void main() {
    vec4 c = texture(_MainTex, v_uv);
    vec4 p = c.g >= c.b ? vec4(c.gb, 0.0, -0.333333) : vec4(c.bg, -1.0, 0.666667);
    vec4 q = c.r >= p.x ? vec4(c.r, p.yzx) : vec4(p.xyw, c.r);
    float d = q.x - min(q.w, q.y);
    float H = abs(q.z + (q.w - q.y) / (d * 6.0));
    float S = d / q.x;
    float V = q.x;
    float over = max(V - 1.0, 0.0);
    H = over * sin(over * 0.001) + H;
    vec2 e = (v_uv - 0.5) * 2.0;
    e *= e;
    float vig = 1.0 - e.x * e.y;
    H = vig * _Hurtness * 1.5 + H;
    vec3 k = clamp(abs(fract(H + vec3(1.0, 0.666667, 0.333333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0) - 1.0;
    vec3 rgb = clamp(S * (_Strength + 1.0) + _Hurtness, 0.0, 1.0) * k + 1.0;
    float v2 = clamp((1.0 - (vig * 0.75 + 0.25)) * ((1.0 - V) * _Hurtness + _Hurtness * 0.5) + V, 0.0, 1.0);
    o_color = vec4(rgb * v2, c.a);
}
