#ifndef CITYX_SCALES_INCLUDED
#define CITYX_SCALES_INCLUDED

// A LIZARD PERSON'S SCALES (owner, 2026-12-15; SourceArt/LizardPerson), under whatever is painted on them. One picture holds what they do to
// the light (red, green: the bend of the surface across and along it) and how light they are beside the paint (blue, 0.5 for neither). The skin
// has it laid out as its paint is, round and round a limb; the hands, the tail and the claws have places of their own in it, finer, which the
// mesh carries in its second coordinates (the lightmap's: nothing that bends has a lightmap). Both come through one interpolator, the skin's as
// they are and the others' CITYX_SCALES_OWN_PLACE further on.
//
// There are no tangents on the body: which way the picture lies on the surface is read off how both change across the screen.

TEXTURE2D(_ScalesMap);
SAMPLER(sampler_ScalesMap);

#define CITYX_SCALES_OWN_PLACE 8.0
// Where the skin's scales are in the picture: the corner and the size, as shares of it (SourceArt/LizardPerson/scales.py).
#define CITYX_SCALES_SKIN_AT float2(16.0 / 2048.0, 16.0 / 2048.0)
#define CITYX_SCALES_SKIN_SIZE float2(768.0 / 2048.0, 1792.0 / 2048.0)

float2 CityXScalesPlace(float2 paint, float2 ownPlace)
{
    return any(ownPlace > 0.0) ? ownPlace + CITYX_SCALES_OWN_PLACE : paint;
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
    half3 scale = SAMPLE_TEXTURE2D_GRAD(_ScalesMap, sampler_ScalesMap, at, across, down).rgb;
    surfaceData.albedo *= scale.b * 2.0;

    float3 stepAcross = ddx(inputData.positionWS), stepDown = ddy(inputData.positionWS);
    float turned = across.x * down.y - down.x * across.y;
    float3 alongU = (stepAcross * down.y - stepDown * across.y) * (turned < 0.0 ? -1.0 : 1.0);
    float3 alongV = (stepDown * across.x - stepAcross * down.x) * (turned < 0.0 ? -1.0 : 1.0);
    float3 normal = inputData.normalWS;
    alongU -= normal * dot(normal, alongU);
    float reach = dot(alongU, alongU);
    if (reach > 1e-20)
    {
        alongU *= rsqrt(reach);
        float3 square = cross(normal, alongU);
        square *= dot(square, alongV) < 0.0 ? -1.0 : 1.0;
        half2 bend = scale.rg * 2.0 - 1.0;
        half out_ = sqrt(saturate(1.0 - dot(bend, bend)));
        inputData.normalWS = normalize(alongU * bend.x + square * bend.y + normal * out_);
    }
    return CityXLitFragment(inputData, surfaceData);
}

#endif
