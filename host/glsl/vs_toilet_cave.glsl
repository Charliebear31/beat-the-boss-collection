// Volumetric/TheToiletCave vertex (dump p0.0 vertex b7): swell along the normal by
// min(dist(cam, world) * 0.001, 1)^3 * _SwellAmp * sin(sum(world) * _SwellFreq * 0.02 + _Time.z * 0.5).
void main() {
    vec3 w = jg_obj2world(a_pos);
    float f = min(length(u_cam.xyz - w) * 0.001, 1.0);
    float s = sin((w.x + w.y + w.z) * _SwellFreq * 0.02 + u_globals[7].z * 0.5);
    jg_vs_out(a_pos + a_normal * (f * f * f) * _SwellAmp * s, a_normal);
}
