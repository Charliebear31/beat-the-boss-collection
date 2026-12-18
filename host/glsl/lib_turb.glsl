// The game's 3D value noise from a 2D noise texture (_NoiseTex) and its 6-octave turbulence, as the
// Custom/Droplet, Dropletoid, Energy, Volumetric/* shaders inline it: 256 z slices, slice offset
// (0.089844, 0.113281) in uv, linear between the two slices, octave i scaled by 2^i and weighted 2^-i.
float jg_tex_noise3(sampler2D t, vec3 p) {
    float z = fract(p.z) * 256.0;
    float zi = floor(z);
    float zf = fract(z);
    float a = texture(t, p.xy + zi * vec2(0.089844, 0.113281)).x;
    float b = texture(t, p.xy + (zi + 1.0) * vec2(0.089844, 0.113281)).x;
    return a + zf * (b - a);
}
float jg_turbulence(sampler2D t, vec3 p) {
    float s = 0.0;
    for (int i = 0; i < 6; i++) {
        float f = float(i);
        s += jg_tex_noise3(t, p * exp2(f)) * exp2(-f);
    }
    return s;
}
// Hue -> RGB with S = V = 1 (the shaders' inline frac/abs/saturate form).
vec3 jg_hue2rgb(float h) {
    return clamp(abs(fract(h) * 6.0 + vec3(-3.0, -2.0, -4.0)) * vec3(1.0, -1.0, -1.0) + vec3(-1.0, 2.0, 2.0), 0.0, 1.0);
}
