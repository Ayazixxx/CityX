#ifndef CITYX_SCALES_INCLUDED
#define CITYX_SCALES_INCLUDED

// A LIZARD PERSON'S SCALES, A CYCLOPS'S SLIMY FLESH AND A PLASTIVORE'S BONES (owner, 2026-12-15; SourceArt/LizardPerson, CyclopsPerson, PlastivorePerson), under whatever is painted on
// them. One picture holds what they do to the light (red, green: the bend of the surface across and along it), how light they are beside the
// paint (blue, 0.5 for neither) and how dry (alpha: 1 for scales, 0 for slime). The skin
// has it laid out as its paint is, round and round a limb; the hands, the tail and the claws have places of their own in it, finer, which the
// mesh carries in its second coordinates (the lightmap's: nothing that bends has a lightmap). Both come through one interpolator, the skin's as
// they are and the others' CITYX_SCALES_OWN_PLACE further on.
//
// There are no tangents on the body: which way the picture lies on the surface is read off how both change across the screen.

TEXTURE2D(_ScalesMap);
SAMPLER(sampler_ScalesMap);

#define CITYX_SCALES_OWN_PLACE 8.0
// How many times the picture can be halved: 2048 across.
#define CITYX_SCALES_SIZES 11.0
// Less of the picture than this from one pixel to the next, squared, is no change at all (an iris has one place all over): only rounding, which
// says nothing of how the picture lies.
#define CITYX_SCALES_STILL 1e-10
// Where the skin's scales are in the picture: the corner and the size, as shares of it (SourceArt/LizardPerson/scales.py).
#define CITYX_SCALES_SKIN_AT float2(16.0 / 2048.0, 16.0 / 2048.0)
#define CITYX_SCALES_SKIN_SIZE float2(768.0 / 2048.0, 1792.0 / 2048.0)

// A mesh with no places of its own (the head) is handed its paint's again in their stead: Unity fills a missing second set with the first.
float2 CityXScalesPlace(float2 paint, float2 ownPlace)
{
    return any(ownPlace > 0.0) && any(ownPlace != paint) ? ownPlace + CITYX_SCALES_OWN_PLACE : paint;
}

// Slime: how much of its bend the plain light takes (all of it, and the shade's edge wobbles over every muscle). Then its two glints, each seen
// where the surface turns so far up and to the right of facing the eye: the cosine it shows from, half its edge. They hang on the eye, not on a
// lamp, so there is one on every muscle wherever it stands. They are laid on as paint, before the light: a glint is as bright as a white thing
// would be there, and there is none in the dark.
#define CITYX_SLIME_DULL 0.45
// The glints are read off a softer copy of the picture than the light is, no finer than this one of its smaller sizes: off the full one their
// edges are as ragged as every fine line of the muscles under them.
#define CITYX_SLIME_SOFT 2.5
#define CITYX_SLIME_GLINT_AT float2(0.50, -0.34)
#define CITYX_SLIME_GLINT float2(0.972, 0.006)
#define CITYX_SLIME_GLINT_COLOUR half3(1.0, 0.93, 0.91)
#define CITYX_SLIME_SECOND_AT float2(-0.42, 0.55)
#define CITYX_SLIME_SECOND float2(0.985, 0.004)
// The second is the paint's own colour, this much brighter.
#define CITYX_SLIME_SECOND_LIFT 1.4

half CityXSlimeGlint(float3 normal, float3 toEye, float3 over, float3 side, float2 at, float2 shown)
{
    half facing = dot(normal, normalize(toEye + over * at.x + side * at.y));
    half edge = max(shown.y, fwidth(facing));
    return smoothstep(shown.x - edge, shown.x + edge, facing);
}

half3 CityXSlime(half3 paint, half wet, float3 normal, float3 toEye)
{
    float3 side = cross(float3(0.0, 1.0, 0.0), -toEye);
    side = normalize(dot(side, side) > 1e-4 ? side : float3(1.0, 0.0, 0.0));
    float3 over = cross(-toEye, side);
    paint *= lerp(1.0, CITYX_SLIME_SECOND_LIFT, wet * CityXSlimeGlint(normal, toEye, over, side, CITYX_SLIME_SECOND_AT, CITYX_SLIME_SECOND));
    return lerp(paint, CITYX_SLIME_GLINT_COLOUR, wet * CityXSlimeGlint(normal, toEye, over, side, CITYX_SLIME_GLINT_AT, CITYX_SLIME_GLINT));
}

// <normal> bent as the picture says, its ways across and along the surface being <alongU> and <square>.
float3 CityXBent(half2 bend, float3 alongU, float3 square, float3 normal)
{
    bend = bend * 2.0 - 1.0;
    return normalize(alongU * bend.x + square * bend.y + normal * sqrt(saturate(1.0 - dot(bend, bend))));
}

half4 CityXScaledFragment(float2 place, InputData inputData, SurfaceData surfaceData)
{
    float2 across = ddx(place), down = ddy(place);
    float2 at = place - CITYX_SCALES_OWN_PLACE;
    if (place.x < CITYX_SCALES_OWN_PLACE * 0.5)
    {
        // The paint goes round a limb and starts again, its picture does not: the size of the step is taken before it is wrapped.
        at = CITYX_SCALES_SKIN_AT + float2(frac(place.x), saturate(place.y)) * CITYX_SCALES_SKIN_SIZE;
        across *= CITYX_SCALES_SKIN_SIZE;
        down *= CITYX_SCALES_SKIN_SIZE;
    }
    half4 scale = SAMPLE_TEXTURE2D_GRAD(_ScalesMap, sampler_ScalesMap, at, across, down);
    half wet = 1.0 - scale.a;
    surfaceData.albedo *= scale.b * 2.0;

    float3 stepAcross = ddx(inputData.positionWS), stepDown = ddy(inputData.positionWS);
    float turned = across.x * down.y - down.x * across.y;
    float3 alongU = (stepAcross * down.y - stepDown * across.y) * (turned < 0.0 ? -1.0 : 1.0);
    float3 alongV = (stepDown * across.x - stepAcross * down.x) * (turned < 0.0 ? -1.0 : 1.0);
    float3 normal = inputData.normalWS, slimed = normal;
    float size = max(dot(across, across), dot(down, down));
    alongU -= normal * dot(normal, alongU);
    float reach = dot(alongU, alongU);
    if (reach > 1e-20 && size > CITYX_SCALES_STILL)
    {
        alongU *= rsqrt(reach);
        float3 square = cross(normal, alongU);
        square *= dot(square, alongV) < 0.0 ? -1.0 : 1.0;
        inputData.normalWS = normalize(lerp(CityXBent(scale.rg, alongU, square, normal), normal, wet * (1.0 - CITYX_SLIME_DULL)));
        float soft = max(0.5 * log2(max(size, 1e-12)) + CITYX_SCALES_SIZES, CITYX_SLIME_SOFT);
        slimed = CityXBent(SAMPLE_TEXTURE2D_LOD(_ScalesMap, sampler_ScalesMap, at, soft).rg, alongU, square, normal);
    }
    surfaceData.albedo = CityXSlime(surfaceData.albedo, wet, slimed, inputData.viewDirectionWS);
    return CityXLitFragment(inputData, surfaceData);
}

#endif
