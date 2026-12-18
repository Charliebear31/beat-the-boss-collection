// Unlit/JuiceTitle vertex (dump Unlit_JuiceTitle p0.0 vertex b2): the title logo swirls in. In polar form
// (angle a, radius r of the object xy), with rn = min(r * 0.395257, 1):
//   fade = 0.5 - 0.5 cos(pi * sat(2 _Fade - rn)); a += 2 pi fade
//   a += _WobbleAmp * (1 - rn / 3) * sin(-(_WobTime - rn * _WobbleFrequency) * _WobbleSpeed / 2pi)
//   pos = fade * ((cos a, sin a, 0) * r + normal * juice amplitude); colour as the Juice family.
void main() {
    float ang = atan(a_pos.y, a_pos.x);
    float r = length(a_pos.xy);
    float rn = min(r * 0.395257, 1.0);
    float fade = 0.5 - 0.5 * cos(clamp(_Fade * 2.0 - rn, 0.0, 1.0) * 3.141593);
    ang += fade * 6.283185;
    ang += (1.0 - rn * 0.333333) * sin(-((_WobTime - rn * _WobbleFrequency) * _WobbleSpeed * 0.159155)) * _WobbleAmp;
    float s = a_pos.x + a_pos.y + a_pos.z;
    float amp = (sin(u_globals[7].x * _Speed + s * _Frequency) + 1.0) * _Amp * 0.5 + _MinAmp;
    vec3 p = (vec3(cos(ang), sin(ang), 0.0) * r + a_normal * amp) * fade;
    float c = u_globals[7].x * _ColorSpeed + s * _ColorFrequency;
    vec3 k = clamp(abs(fract(c * 0.2 + vec3(1.0, 0.666667, 0.333333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
    jg_vs_out(p, a_normal);
    v_color = vec4((k - 1.0) * ((sin(c) + 1.0) * 0.35 + 0.3) + 1.0, 1.0);
}
