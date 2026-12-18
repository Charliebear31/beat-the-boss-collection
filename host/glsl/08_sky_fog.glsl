// @id 8
// @const SKY_FOG
// @unity Skybox/Sky Fog
// @lib unity skyfog
// @vs sky
// @state opaque cull=off zwrite=0 queue=1000 ztest=always
// @tex _SkyCubemap 0
// @src Skybox_Sky_Fog p0.0 fragment b5 (full sky) / b6 (SIMPLE_SKY), vertex b1
// The background of the Sky Fog effect (the pixels with nothing drawn: depth = 1, fog factor 0). Draw it
// first, on a full-screen quad (a_pos.xy = -1..1). Everything else applies the fog per object (lib_skyfog).
// _SkyCubemap (LightingSystem.defaultSkyboxCubemap) is sampled as a lat-long 2D map when bound
// (u_globals[23].w = 1): the host has no cube textures, the converter unwraps the cubemap.
void main() {
    vec3 dir = normalize(v_extra.xyz);
    vec3 cube = u_globals[23].w > 0.5 ? jg_latlong(_SkyCubemap, normalize(jg_sky_warp(dir))) : vec3(0.0);
    o_color = vec4(jg_sky_color(dir, 0.0, cube), 1.0);
}
