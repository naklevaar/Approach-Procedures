#ifndef ISLAND_COMMON_INCLUDED
#define ISLAND_COMMON_INCLUDED

// City materials as Texture2DArrays (16 layers of 512px, imported from a 4x4 flipbook PNG).
// Layers have their own mip chains and repeat wrapping, so there is no tile bleeding or seams.
TEXTURE2D_ARRAY(_AtlasAlbedo);   SAMPLER(sampler_AtlasAlbedo);
TEXTURE2D_ARRAY(_AtlasEmission); SAMPLER(sampler_AtlasEmission);

#define ATLAS_TILE_PX 512.0

#define TILE_CONCRETE 10.0
#define TILE_GRASS    12.0
#define TILE_SAND     13.0
#define TILE_ROCK     14.0

half3 SampleAtlas(float2 uv, float tile)
{
    return SAMPLE_TEXTURE2D_ARRAY(_AtlasAlbedo, sampler_AtlasAlbedo, uv, floor(tile + 0.5)).rgb;
}

// Blurry sample for large-scale variation: never sharper than minLod, but still filtered
// properly with distance (a fixed LOD would alias into moire far away).
half3 SampleAtlasLod(float2 uv, float tile, float minLod)
{
    float2 dx = ddx(uv), dy = ddy(uv);
    float lod = max(minLod, 0.5 * log2(max(dot(dx, dx), dot(dy, dy)) * ATLAS_TILE_PX * ATLAS_TILE_PX));
    return SAMPLE_TEXTURE2D_ARRAY_LOD(_AtlasAlbedo, sampler_AtlasAlbedo, uv, floor(tile + 0.5), lod).rgb;
}

// Natural ground grass in world space, shared by the island terrain and the airport's grass so they
// match: fine grass, soft large-scale tone variation and drier yellow-brown patches.
half3 GrassGround(float2 w)
{
    half macro = saturate(SampleAtlasLod(w / 90.0, TILE_GRASS, 5.0).g * 1.6);
    half3 grass = SampleAtlas(w / 3.5, TILE_GRASS) * (0.6 + 0.8 * macro) * half3(0.86, 0.84, 0.66);
    half blot = SampleAtlasLod(w / 420.0, TILE_ROCK, 6.0).r * 0.6 + SampleAtlasLod(w / 130.0 + 0.37, TILE_ROCK, 6.0).r * 0.4;
    half dry = saturate((blot - 0.4) * 5.5);
    half3 dryGrass = lerp(grass * half3(1.2, 1.05, 0.65), SampleAtlas(w / 4.0, TILE_SAND) * half3(0.9, 0.82, 0.6), 0.35);
    return lerp(grass, dryGrass, dry * 0.85);
}

half3 SampleAtlasEmission(float2 uv, float tile)
{
    return SAMPLE_TEXTURE2D_ARRAY(_AtlasEmission, sampler_AtlasEmission, uv, floor(tile + 0.5)).rgb;
}

half3 VertexTint(half3 c)
{
    #if UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return SRGBToLinear(c);
    #endif
}

#endif
