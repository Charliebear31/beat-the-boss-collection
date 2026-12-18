// Unity built-in shading pieces as the game's compiled D3D11 shaders do them (Unity 2021.3, Gamma colour
// space, forward rendering, one directional light in the base pass). Translated from the disassembly in
// juice/wip/shaders/dump (e.g. Standard pass 0 FORWARDBASE fragment b195, Custom/NewWorld_Blended b41).
//
// Globals (u_globals, filled by core/src/engine/render.rs; layout in shader_table.rs GLOBAL_*):
//   0 _WorldSpaceLightPos0 (direction to the sun, w 0)   1 _LightColor0 (rgb, already * intensity)
//   2 UNITY_LIGHTMODEL_AMBIENT                          3 unity_FogColor
//   4 unity_FogParams (Unity: x dens/sqrt(ln2), y dens/ln2, z -1/(end-start), w end/(end-start))
//   5 sky top / _SimpleColor   6 sky horizon (DEV gradient sky)   7 _Time (t/20, t, 2t, 3t)
//   8..14 unity_SHAr SHAg SHAb SHBr SHBg SHBb SHC (ambient probe; LightingSystem's trilight ambient)
//   15 rgb: reflection probe radiance (stand-in for unity_SpecCube0, already HDR-decoded and * intensity),
//      w: Unity fog mode (0 off, 1 linear, 2 exp, 3 exp2)
//   16 point light 0 position xyz, w = 1/range^2 (0 = no light)   17 point light 0 colour
//   18 Sky Fog: _DistanceOffset, _Density, _ExpDistOffset, _LinDistMin
//   19 Sky Fog: _LinDistRange, _FogHueShift, _Exposure, _HorizonExposure
//   20 _HSVOffset xyz, w near clip plane (_ProjectionParams.y)
//   21 _AxiiHueShift   22 _WarpArgs xyz, w sky mode (0 = sky fog off, 1 = full sky, 2 = SIMPLE_SKY)
//   23 _CubemapMult xyz, w = 1 when a sky cubemap is bound (sky shader only)
//   24 _ScreenParams (w, h, 1 + 1/w, 1 + 1/h)   25 (near, far, 0, 0)
//   26 second directional light: direction to it (w 0)   27 its colour * intensity (0 = none)   28..31 free

float jg_pow5(float x) { float x2 = x * x; return x2 * x2 * x; }

// UnityCG LinearToGammaSpace (exact form, as in the disassembly: log/exp 0.416667, 1.055, -0.055).
vec3 jg_lin2gamma(vec3 c) { return max(1.055 * exp2(log2(max(c, vec3(0.0))) * 0.416667) - 0.055, vec3(0.0)); }

// ShadeSHPerPixel, gamma space: L0+L1 per pixel, L2 (per vertex in Unity, here per pixel), then to gamma.
vec3 jg_sh9(vec3 n) {
    vec4 n4 = vec4(n, 1.0);
    vec3 c = vec3(dot(u_globals[8], n4), dot(u_globals[9], n4), dot(u_globals[10], n4));
    vec4 b = n.xyzz * n.yzzx;
    c += vec3(dot(u_globals[11], b), dot(u_globals[12], b), dot(u_globals[13], b));
    c += u_globals[14].rgb * (n.x * n.x - n.y * n.y);
    return jg_lin2gamma(c);
}

// HSV -> RGB as the game's shaders inline it (frac, *6, abs, saturate; same constants as the asm).
vec3 jg_hsv2rgb(vec3 hsv) {
    vec3 k = clamp(abs(fract(hsv.x) * 6.0 + vec3(-3.0, -2.0, -4.0)) * vec3(1.0, -1.0, -1.0) + vec3(-1.0, 2.0, 2.0), 0.0, 1.0);
    return hsv.z * ((k - 1.0) * hsv.y + 1.0);
}

// Eye depth (Unity's fog coordinate: distance along the camera's forward axis).
float jg_eye_depth(vec3 world) { return (u_view * vec4(world, 1.0)).z; }

// UNITY_APPLY_FOG for FOG_LINEAR / FOG_EXP / FOG_EXP2 (mode in u_globals[15].w).
vec3 jg_unity_fog(vec3 c, vec3 world) {
    float mode = u_globals[15].w;
    if (mode < 0.5) return c;
    float z = max(jg_eye_depth(world), 0.0);
    vec4 p = u_globals[4];
    float f;
    if (mode < 1.5) f = z * p.z + p.w;
    else if (mode < 2.5) f = exp2(-z * p.y);
    else { float e = z * p.x; f = exp2(-e * e); }
    return mix(u_globals[3].rgb, c, clamp(f, 0.0, 1.0));
}

// UnityStandardBRDF BRDF1_Unity_PBS with UnityGI (no lightmaps, reflection probe = constant), gamma space.
// diffColor/specColor/oneMinusReflectivity from jg_metallic_setup / jg_specular_setup.
// specHighlights: 0 for _SPECULARHIGHLIGHTS_OFF.
vec3 jg_brdf1x(vec3 diffColor, vec3 specColor, float oneMinusReflectivity, float smoothness, vec3 n, vec3 viewDir,
               vec3 lightDir, vec3 lightColor, vec3 giDiffuse, vec3 giSpecular, float specHighlights) {
    float pr = 1.0 - smoothness;
    vec3 h = lightDir + viewDir;
    h *= inversesqrt(max(dot(h, h), 0.001));
    float nv = abs(dot(n, viewDir));
    float nl = clamp(dot(n, lightDir), 0.0, 1.0);
    float nh = clamp(dot(n, h), 0.0, 1.0);
    float lh = clamp(dot(lightDir, h), 0.0, 1.0);
    // Disney diffuse
    float fd90m1 = 2.0 * lh * lh * pr - 0.5;
    float diffuseTerm = (1.0 + fd90m1 * jg_pow5(1.0 - nl)) * (1.0 + fd90m1 * jg_pow5(1.0 - nv)) * nl;
    // Smith-joint GGX visibility, GGX distribution
    float a = max(pr * pr, 0.002);
    float V = 0.5 / (nl * (nv * (1.0 - a) + a) + nv * (nl * (1.0 - a) + a) + 1e-5);
    float a2 = a * a;
    float d = (nh * a2 - nh) * nh + 1.0;
    float D = a2 * 0.31831 / (d * d + 1e-7);
    float specularTerm = sqrt(max(V * D * 3.141593, 1e-4)) * nl; // gamma space
    specularTerm *= dot(specColor, specColor) != 0.0 ? specHighlights : 0.0;
    float surfaceReduction = 1.0 - 0.28 * a * pr;
    float grazing = clamp(smoothness + (1.0 - oneMinusReflectivity), 0.0, 1.0);
    vec3 F = specColor + (1.0 - specColor) * jg_pow5(1.0 - lh);
    return diffColor * (giDiffuse + lightColor * diffuseTerm) + specularTerm * lightColor * F
         + surfaceReduction * giSpecular * mix(specColor, vec3(grazing), jg_pow5(1.0 - nv));
}
vec3 jg_brdf1(vec3 diffColor, vec3 specColor, float oneMinusReflectivity, float smoothness, vec3 n, vec3 viewDir,
              vec3 lightDir, vec3 lightColor, vec3 giDiffuse, vec3 giSpecular) {
    return jg_brdf1x(diffColor, specColor, oneMinusReflectivity, smoothness, n, viewDir, lightDir, lightColor,
                     giDiffuse, giSpecular, 1.0);
}

// Forward-add point light (Unity's _LightTexture0 falloff approximated as 1/(1+25 d^2) faded to 0 at range).
vec3 jg_brdf1_point(vec3 diffColor, vec3 specColor, float oneMinusReflectivity, float smoothness, vec3 n,
                    vec3 viewDir, vec3 world) {
    vec4 lp = u_globals[16];
    if (lp.w <= 0.0) return vec3(0.0);
    vec3 dl = lp.xyz - world;
    float d2 = dot(dl, dl) * lp.w;
    if (d2 >= 1.0) return vec3(0.0);
    float atten = (1.0 / (1.0 + 25.0 * d2)) * clamp((1.0 - d2) * 5.0, 0.0, 1.0);
    return jg_brdf1(diffColor, specColor, oneMinusReflectivity, smoothness, n, viewDir, normalize(dl),
                    u_globals[17].rgb * atten, vec3(0.0), vec3(0.0));
}

// Legacy Lambert surface shaders (LightingLambert + ShadeSH9): albedo * (light * max(N.L, 0) + SH), plus the
// forward-add point light as Lambert. n is the interpolated (unnormalised) world normal as compiled.
vec3 jg_lambert(vec3 albedo, vec3 n, vec3 world) {
    vec3 c = albedo * u_globals[1].rgb * max(dot(n, u_globals[0].xyz), 0.0) + albedo * jg_sh9(normalize(n));
    vec4 lp = u_globals[16];
    if (lp.w > 0.0) {
        vec3 dl = lp.xyz - world;
        float d2 = dot(dl, dl) * lp.w;
        float atten = d2 < 1.0 ? (1.0 / (1.0 + 25.0 * d2)) * clamp((1.0 - d2) * 5.0, 0.0, 1.0) : 0.0;
        c += albedo * u_globals[17].rgb * atten * max(dot(normalize(n), normalize(dl)), 0.0);
    }
    return c;
}

// Metallic workflow (UnityStandardUtils DiffuseAndSpecularFromMetallic, gamma dielectric spec 0.220916).
vec3 jg_metallic_setup(vec3 albedo, float metallic, out vec3 specColor, out float oneMinusReflectivity) {
    specColor = mix(vec3(0.220916), albedo, metallic);
    oneMinusReflectivity = 0.779084 - metallic * 0.779084;
    return albedo * oneMinusReflectivity;
}

// Specular workflow (EnergyConservationBetweenDiffuseAndSpecular, SpecularStrength = max channel).
vec3 jg_specular_setup(vec3 albedo, vec3 specColor, out float oneMinusReflectivity) {
    oneMinusReflectivity = 1.0 - max(max(specColor.r, specColor.g), specColor.b);
    return albedo * oneMinusReflectivity;
}

// The surface shader / Standard forward base pass: sun + ambient probe + reflection + one point light.
vec3 jg_lit(vec3 diffColor, vec3 specColor, float oneMinusReflectivity, float smoothness, float occlusion,
            vec3 n, vec3 world) {
    vec3 viewDir = normalize(u_cam.xyz - world);
    vec3 c = jg_brdf1(diffColor, specColor, oneMinusReflectivity, smoothness, n, viewDir, u_globals[0].xyz,
                      u_globals[1].rgb, jg_sh9(n) * occlusion, u_globals[15].rgb * occlusion);
    return c + jg_brdf1_point(diffColor, specColor, oneMinusReflectivity, smoothness, n, viewDir, world);
}

// Normal from a tangent-space normal map without vertex tangents: cotangent frame from screen derivatives
// (the host vertex has no tangent; Unity's TBN comes from the mesh tangents). UnpackScaleNormal as Unity:
// x *= w covers both BC5 (w = 1) and DXT5nm (x in alpha) exports.
vec3 jg_unpack_normal(vec4 p, float scale) {
    vec2 xy = vec2(p.x * p.w, p.y) * 2.0 - 1.0;
    xy *= scale;
    return vec3(xy, sqrt(1.0 - clamp(dot(xy, xy), 0.0, 1.0)));
}
vec3 jg_perturb_normal(vec3 n, vec3 world, vec2 uv, vec3 tn) {
    vec3 dp1 = dFdx(world), dp2 = dFdy(world);
    vec2 duv1 = dFdx(uv), duv2 = dFdy(uv);
    vec3 dp2perp = cross(dp2, n), dp1perp = cross(n, dp1);
    vec3 t = dp2perp * duv1.x + dp1perp * duv2.x;
    vec3 b = dp2perp * duv1.y + dp1perp * duv2.y;
    float invmax = inversesqrt(max(max(dot(t, t), dot(b, b)), 1e-20));
    return normalize(t * (tn.x * invmax) + b * (tn.y * invmax) + n * tn.z);
}
