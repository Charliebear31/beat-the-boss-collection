// "Skybox/Sky Fog" (SkyFog.cs image effect, LightingSystem.UpdateSkyMaterial params), translated from
// dump/Skybox_Sky_Fog p0.0 fragment b5 (full sky) and b6 (SIMPLE_SKY). The original is a post effect over
// the depth buffer: out = scene * f^1.5 + (1 - f) * sky(viewRay). Here the same math runs per object
// (d = distance from the camera, what the effect reconstructs from depth), and the sky shader draws sky(dir)
// behind everything (f = 0 there). The _SkyCubemap term needs a sky texture: per object it is left out
// (cube = 0), the background sky shader samples it as a lat-long map.

// Fog factor f (1 = clear): min(linear fade, exp2 falloff) on d = max(dist - near - _DistanceOffset, 0).
float jg_skyfog_factor(float dist) {
    vec4 A = u_globals[18];
    vec4 B = u_globals[19];
    float d = max(dist - u_globals[20].w - A.x, 0.0);
    float lin = 1.0 - clamp((d - A.w) / B.x, 0.0, 1.0);
    float e = max(d + A.z, 0.0) * A.y;
    return min(lin, exp2(-e * e));
}

// sky colour for a view direction; f = fog factor of the pixel, cube = _SkyCubemap sample (rgb) or 0.
vec3 jg_sky_color(vec3 dir, float f, vec3 cube) {
    if (u_globals[22].w > 1.5) return u_globals[5].rgb; // SIMPLE_SKY: _SimpleColor
    vec4 B = u_globals[19];
    vec4 ax = u_globals[21];
    float hue = ax.w * (dir.x * dir.y * dir.z) + ax.x * dir.x + ax.y * dir.y + ax.z * dir.z;
    float val = (cos(dir.y * 3.141593) + 1.0) * B.w * 0.5 + B.z;
    vec3 hsv = vec3(hue, 0.0, val) + u_globals[20].xyz;
    hsv.x = f * B.y + hsv.x;
    cube *= u_globals[23].xyz;
    float ns = clamp((0.1 - f) * 10.0, 0.0, 1.0);
    float w = abs(0.5 - fract(cube.y * 5.0 + u_globals[7].x * 6.0));
    vec3 c3 = ns * vec3(cube.x, w, cube.z);
    hsv.x = (1.0 - cube.z * ns) * hsv.x + 2.0 * c3.y * c3.z + (c3.x * 0.1 - 0.05);
    hsv.z += c3.z;
    float dn = c3.y * 200.0;
    float dither = (dn >= -dn ? fract(dn) : -fract(dn)) * 0.005;
    return jg_hsv2rgb(hsv) + dither;
}

// _WarpArgs: the cubemap lookup direction (the original warps the ray before sampling).
vec3 jg_sky_warp(vec3 dir) {
    vec4 wa = u_globals[22];
    vec3 r = 0.5 - fract(dir.zxy * wa.y + wa.x * u_globals[7].x);
    vec3 wave = abs(2.0 * r) * abs(2.0 * r) * (3.0 - abs(4.0 * r)); // (k * abs(x) avoided: CafeGLSL, NOTES.md)
    return dir + wave * (wa.z / wa.y);
}

// Apply to an opaque object's final colour (ImageEffectOpaque: transparent objects are drawn after it).
vec3 jg_skyfog(vec3 c, vec3 world) {
    if (u_globals[22].w < 0.5) return c;
    vec3 v = world - u_cam.xyz;
    float dist = length(v);
    float f = jg_skyfog_factor(dist);
    return c * exp2(log2(max(f, 1e-30)) * 1.5) + (1.0 - f) * jg_sky_color(v / max(dist, 1e-6), f, vec3(0.0));
}

// Unity fog then the sky fog effect, for opaque lit objects.
vec3 jg_final(vec3 c, vec3 world) { return jg_skyfog(jg_unity_fog(c, world), world); }
