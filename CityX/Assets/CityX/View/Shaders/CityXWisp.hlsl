// A PHANTOM'S TAIL (owner, 2026-12-17: "humanoid upper body, lower half animated whisping away"; of a tail cut off in hard edges: "shouldnt it
// like fade away into transparency?"; of one drawn all see-through: "make it connected to the body ... it looks like a separate object, also it
// looks like there is no celshade outline on the bottom half"; SourceArt/PhantomPerson, SpeciesBody, docs/PHANTOM.md). A material with
// _CITYX_WISP is the body's own, lit as the body is, and:
//   * its wisps are waved, on the graphics card: each point of one swings by how far it is from where the wisp leaves the tail, a wave running
//     down it to its tip, every wisp at its own place in the beat. The mesh carries both in its second coordinates (the lightmap's: nothing
//     that bends has a lightmap). The tail itself is not waved here: its bones swing it (TailSway).
//   * it thins away to nothing: whole where it leaves the trunk, then more and more see-through down its length, and each wisp to its own tip.
//     Not evenly (the Wraith's first tail did, and was "a tornado sitting beneath him"): streaks of noise running down it and off its end are
//     worn out of it first, so it frays into strands that drift away. And as it thins its outline goes soft: where its surface turns away from
//     the eye it is let go first, as mist has no edge.
// It is drawn twice, by two materials on the same mesh. The SOLID one draws what is still whole with the body, among the solid things, and
// marks its depth and its normals further down than that, to where little is left (CITYX_WISP_LINED): so the game's black lines run on down
// the tail from the trunk's, one body, and it writes beside its normals how much lighter they are to be drawn (CityXOutline), so they thin away
// with it. The SEE-THROUGH one (_SURFACE_TYPE_TRANSPARENT) draws the rest, with the see-through things, after the lines. Where a point is on
// the tail is where its paint is: the paint's coordinates say it.
#ifndef CITYX_WISP_INCLUDED
#define CITYX_WISP_INCLUDED

// Where the tail's paint is in the body's (SourceArt/PhantomPerson/game_data.py): from the tail's top to its tip across the picture, and round
// it up the rows no skin uses, as shares of the picture.
#define CITYX_WISP_ALONG_FROM 0.004
#define CITYX_WISP_ALONG 0.992
#define CITYX_WISP_ROUND_FROM (512.5 / 1792.0)
#define CITYX_WISP_ROUND (67.0 / 1792.0)

// How far a wisp's tip swings, metres, and how fast, radians a second; how many radians further on in the wave its tip is than its root.
#define CITYX_WISP_SWING 0.075
#define CITYX_WISP_RATE 2.1
#define CITYX_WISP_WAVE 3.4

// The tail is whole down to the first of these, of its length, and gone by the second; a wisp likewise along its own.
#define CITYX_WISP_WHOLE_TO 0.26
#define CITYX_WISP_GONE_AT 1.0
#define CITYX_WISP_OWN_WHOLE_TO 0.3
// The streaks: how many there are round the tail, how long each is drawn out along it (both in the noise's own cells), how fast they run
// down it, cells a second, and how soft their edges are.
#define CITYX_WISP_STREAKS_ROUND 1.15
#define CITYX_WISP_STREAKS_ALONG 3.2
#define CITYX_WISP_RUNS 0.55
#define CITYX_WISP_SOFT 0.16
// What is left of a strand where the tail is all but gone, of what it was whole; how far a surface has to face the eye (the cosine) to be
// drawn in full once the tail has thinned, its outline fading from there; and under how little of it nothing is drawn.
#define CITYX_WISP_STRAND 0.45
#define CITYX_WISP_FACES 0.6
#define CITYX_WISP_NOTHING 0.02
// Over this much of it the tail is solid, and the solid material's; the black lines are drawn in full down to the first of these and are
// gone by the second, where its depth and normals are marked no further.
#define CITYX_WISP_SOLID 0.995
#define CITYX_WISP_LINES_FULL 0.8
#define CITYX_WISP_LINED 0.3
// How much lighter a line is drawn is written beside the normals as this share of it at most: everything else writes 0 there, and a
// picture with nothing there at all reads 1, which CityXOutline takes for nothing written.
#define CITYX_WISP_UNLINED_MOST 0.9

float3 CityXWispWaved(float3 positionOS, float2 farAndBeat)
{
#if defined(_CITYX_WISP)
    float far = farAndBeat.x;
    float beat = farAndBeat.y * 6.2831853;
    float t = _Time.y * CITYX_WISP_RATE;
    float3 swing = float3(sin(t + beat - far * CITYX_WISP_WAVE),
        0.35 * sin(t * 1.31 + beat * 1.7 - far * CITYX_WISP_WAVE * 0.6),
        cos(t * 0.83 + beat * 2.3 - far * CITYX_WISP_WAVE * 0.8));
    return positionOS + swing * (CITYX_WISP_SWING * far * far);
#else
    return positionOS;
#endif
}

float CityXWispHash(float3 p)
{
    p = frac(p * 0.3183099 + float3(0.1, 0.17, 0.23));
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

// Smooth random in 0 to 1 over space.
float CityXWispNoise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(CityXWispHash(i + float3(0, 0, 0)), CityXWispHash(i + float3(1, 0, 0)), f.x),
                     lerp(CityXWispHash(i + float3(0, 1, 0)), CityXWispHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(CityXWispHash(i + float3(0, 0, 1)), CityXWispHash(i + float3(1, 0, 1)), f.x),
                     lerp(CityXWispHash(i + float3(0, 1, 1)), CityXWispHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// How much of the tail is there at this place of its paint, whichever way it is seen, 1 whole to 0 gone: farAndBeat as the mesh has it (0, 0 on
// the tail itself). And how far it still has to wear, 1 where nothing has gone yet.
half CityXWispWhole(float2 paint, float2 farAndBeat, out half left)
{
    float along = saturate((paint.x - CITYX_WISP_ALONG_FROM) / CITYX_WISP_ALONG);
    left = (1.0 - smoothstep(CITYX_WISP_WHOLE_TO, CITYX_WISP_GONE_AT, along)) * (1.0 - smoothstep(CITYX_WISP_OWN_WHOLE_TO, 1.0, farAndBeat.x));
    float worn = 1.0 - left;
    // Round a circle, so the streaks have no seam where the tail's paint has its own; a wisp's own are not those of the tail under it.
    float angle = (paint.y - CITYX_WISP_ROUND_FROM) / CITYX_WISP_ROUND * 6.2831853;
    float3 at = float3(cos(angle) * CITYX_WISP_STREAKS_ROUND + farAndBeat.y * 7.0, sin(angle) * CITYX_WISP_STREAKS_ROUND,
        along * CITYX_WISP_STREAKS_ALONG + farAndBeat.x * 1.3 - _Time.y * CITYX_WISP_RUNS);
    float streak = CityXWispNoise(at) * 0.6 + CityXWispNoise(at * 2.1 + 3.7) * 0.4;
    // A threshold that climbs as the tail wears: none of it is cut while it is whole, fewer and thinner strands are left the further down.
    float threshold = lerp(-CITYX_WISP_SOFT, 0.9, worn);
    return smoothstep(threshold - CITYX_WISP_SOFT, threshold + CITYX_WISP_SOFT, streak) * lerp(CITYX_WISP_STRAND, 1.0, left);
}

// The same as it is seen: edgeOn 0 where the surface faces the eye to 1 where it is seen edge-on, and let go there once it has thinned.
half CityXWispSeen(half whole, half left, half edgeOn)
{
    return whole * lerp(smoothstep(0.0, CITYX_WISP_FACES, 1.0 - saturate(edgeOn)), 1.0, left * left);
}

// What the solid material writes beside its normals: how much lighter the game's black lines are drawn there.
half CityXWispUnlined(half whole)
{
    return (1.0 - smoothstep(CITYX_WISP_LINED, CITYX_WISP_LINES_FULL, whole)) * CITYX_WISP_UNLINED_MOST;
}

// The shadow pass cuts by the paint's alpha: the tail throws one where more than half of it is there.
#if defined(_CITYX_WISP) && defined(CITYX_WISP_CUTS_ITS_SHADOW)
half4 CityXWispAlbedoAlpha(float2 uv, TEXTURE2D_PARAM(albedoAlphaMap, sampler_albedoAlphaMap))
{
    half4 colour = SampleAlbedoAlpha(uv, TEXTURE2D_ARGS(albedoAlphaMap, sampler_albedoAlphaMap));
    half left;
    colour.a = CityXWispWhole(uv, float2(0.0, 0.0), left);
    return colour;
}
#define SampleAlbedoAlpha(uv, map) CityXWispAlbedoAlpha(uv, map)
#endif

#endif
