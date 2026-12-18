// Shared pieces of the Volumetric/* surface shaders (dump Volumetric_* p0.0 FORWARDBASE fragment b39).
// m = 1 - (sin(a) + 1) / 2, the band value every one of them derives from the noise turbulence.
float jg_vol_m(float a) { return 1.0 - (sin(a) + 1.0) * 0.5; }
// The caves' colour: HSV with S = 0.2, V = 1 at hue h / 2 (Unity's HsvToRgb K = (1, 2/3, 1/3) form).
vec3 jg_cave_albedo(float h) {
    vec3 k = clamp(abs(fract(h * 0.5 + vec3(1.0, 0.666667, 0.333333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
    return (k - 1.0) * 0.2 + 1.0;
}
