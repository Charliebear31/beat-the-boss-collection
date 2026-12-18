// @id 41
// @const KINO_FOG
// @unity Hidden/Kino/Fog
// @vs sky
// @state opaque cull=off zwrite=0 queue=5000 ztest=always
// @param _FogColor 0
// @param _DistanceOffset 1.x
// @param _Density 1.y
// @param _LinearGrad 1.z
// @param _LinearOffs 1.w
// @kw FOG_LINEAR 15.x
// @kw FOG_EXP 15.y
// @kw RADIAL_DIST 15.z
// @tex _MainTex 0
// @tex _CameraDepthTexture 1
// @src Hidden_Kino_Fog p0.0 fragment b13 (FOG_LINEAR) / b17 (FOG_EXP2) / b19 (FOG_EXP2 RADIAL_DIST), vertex b1
// Kino/Fog.cs image effect (JG_TestRoom 1, JG_ToiletRealm): distance fog from the depth buffer.
// _MainTex = the frame, _CameraDepthTexture = its depth (GL window depth 0..1); u_globals[25] = (near, far).
// FOG_EXP2 when neither FOG_LINEAR nor FOG_EXP. USE_SKYBOX (fade to a cubemap) is not translated.
// Cheaper on Wii U: the same factor per object (see PIECE.md), no depth texture.
void main() {
    float zd = texture(_CameraDepthTexture, v_uv).r;
    float n = u_globals[25].x, f = u_globals[25].y;
    float eye = 2.0 * n * f / (f + n - (zd * 2.0 - 1.0) * (f - n));
    if (zd >= 1.0) eye = f;
    // v_extra.xyz = the world-space view ray with view z = 1 (vs_sky), so |ray| * eye depth = distance.
    float dist = RADIAL_DIST ? eye * length(v_extra.xyz) : eye;
    dist = max(dist - n - _DistanceOffset, 0.0);
    float fog;
    if (FOG_LINEAR) fog = dist * _LinearGrad + _LinearOffs;
    else if (FOG_EXP) fog = exp2(-dist * _Density);
    else { float e = dist * _Density; fog = exp2(-e * e); }
    vec4 c = texture(_MainTex, v_uv);
    o_color = mix(_FogColor, c, clamp(fog, 0.0, 1.0));
}
