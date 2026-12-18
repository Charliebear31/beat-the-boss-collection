// @id 5
// @const STANDARD
// @unity Standard
// @lib unity skyfog standard
// @state opaque cull=back zwrite=1 queue=2000
// @param _Color 0
// @param _MainTex_ST 1
// @param _EmissionColor 2
// @param _DetailAlbedoMap_ST 3
// @param _Cutoff 4.x
// @param _Glossiness 4.y
// @param _GlossMapScale 4.z
// @param _Metallic 4.w
// @param _BumpScale 5.x
// @param _OcclusionStrength 5.y
// @param _DetailNormalMapScale 5.z
// @param _Parallax 5.w
// @param _Mode 6.x
// @param _SrcBlend 6.y
// @param _DstBlend 6.z
// @param _ZWrite 6.w
// @param _UVSec 7.x
// @param _SpecularHighlights 7.y
// @param _GlossyReflections 7.z
// @param _SmoothnessTextureChannel 7.w
// @kw _NORMALMAP 15.x
// @kw _EMISSION 15.y
// @kw _METALLICGLOSSMAP 15.z
// @kw _DETAIL_MULX2 15.w
// @kw _ALPHATEST_ON 14.x
// @kw _ALPHABLEND_ON 14.y
// @kw _ALPHAPREMULTIPLY_ON 14.z
// @kw _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A 14.w
// @kw _SPECULARHIGHLIGHTS_OFF 13.x
// @kw _GLOSSYREFLECTIONS_OFF 13.y
// @tex _MainTex 0
// @tex _BumpMap 1
// @tex _EmissionMap 2
// @tex _OcclusionMap 3
// @tex _MetallicGlossMap 4
// @tex _DetailAlbedoMap 5
// @tex _DetailNormalMap 6
// @tex _DetailMask 7
// @default _Color 1 1 1 1
// @default _Cutoff 0.5
// @default _Glossiness 0.5
// @default _GlossMapScale 1
// @default _Metallic 0
// @default _BumpScale 1
// @default _OcclusionStrength 1
// @default _DetailNormalMapScale 1
// @default _Parallax 0.02
// @default _EmissionColor 0 0 0 1
// @default _Mode 0
// @default _SrcBlend 1
// @default _DstBlend 0
// @default _ZWrite 1
// @default _UVSec 0
// @default _SpecularHighlights 1
// @default _GlossyReflections 1
// @default _SmoothnessTextureChannel 0
// @texdefault _BumpMap bump
// @texdefault _DetailNormalMap bump
// @texdefault _DetailAlbedoMap gray
// @src globalgamemanagers.assets Standard p0 FORWARDBASE fragment b198 / b194 (_EMISSION) / b193 (_NORMALMAP) / b195 (both), vertex b26
// Material _Mode / _SrcBlend / _DstBlend / _ZWrite set the render state (shader_table::blend_from_factors).
// Not done: _PARALLAXMAP, a second UV set (_UVSec 1 uses uv0), shadows, light probes proxy volumes.
void main() {
    vec2 uv = jg_std_uv();
    vec4 tex = texture(_MainTex, uv);
    float detailMask;
    vec4 albedo = jg_std_albedo(uv, tex, detailMask);
    float metallic = _Metallic;
    float smoothness = _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A ? tex.a * _GlossMapScale : _Glossiness;
    if (_METALLICGLOSSMAP) {
        vec4 mg = texture(_MetallicGlossMap, uv);
        metallic = mg.r;
        smoothness = (_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A ? tex.a : mg.a) * _GlossMapScale;
    }
    vec3 specColor;
    float omr;
    vec3 diff = jg_metallic_setup(albedo.rgb, metallic, specColor, omr);
    o_color = jg_std_finish(uv, diff, specColor, omr, smoothness, albedo.a, jg_std_normal(uv, detailMask));
}
