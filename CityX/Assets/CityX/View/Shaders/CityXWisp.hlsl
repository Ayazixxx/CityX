// A PHANTOM'S TAIL (owner, 2026-12-17: "humanoid upper body, lower half animated whisping away"; of a tail cut off in hard edges: "shouldnt it
// like fade away into transparency?"; of one drawn all see-through: "make it connected to the body ... it looks like a separate object, also it
// looks like there is no celshade outline on the bottom half"; 2026-12-18, of a tube with wisps laid over it: "theres a visible line when it goes
// from solid to partly transparent", "the wraith's bottom looks better"; SourceArt/PhantomPerson, SpeciesBody, docs/PHANTOM.md). A material with
// _CITYX_WISP is the body's own, lit as the body is, and its tail is ONE skin, nothing of it lying over anything else of it:
//   * it comes apart into tongues, as a flame's: the mesh is cut along the lines between them and says of each point which tongue it is on, where
//     across it, and how far down it from where the tongues part (its second coordinates, the lightmap's: nothing that bends has a lightmap). The
//     gap between two tongues opens from nothing where they part and widens until each is a point, its edge worn ragged by noise that runs
//     down the tongue and off its tip.
//   * it waves, slowly, on the graphics card (owner, 2026-12-18: "make the whisp strands hanging off ... kind of animated waving like slowly
//     moving ... like a ghost trail"): each tongue snakes, a wave running down it to its tip, every tongue at its own place in the beat, and
//     the whole tail drifts from side to side below its top, a slower wave running down its length. Its bones swing it besides (TailSway).
//   * it thins away to nothing: whole where it leaves the trunk, then evenly more see-through down its length, and each tongue to its own tip,
//     its edges ever softer: by its end a tongue is a streak of mist, not a shape (the enemy's tail, which the owner liked better, has no
//     edge anywhere). As it thins its outline goes soft too, let go first where its surface turns away from the eye, and its shading with
//     it: mist has no dark side, so the thinner it is the more it is lit as if all of it faced the light.
// It is drawn by two materials on the same mesh, and where the one hands over to the other nothing changes. The SOLID one draws what is still
// whole with the body, among the solid things, and marks its depth and its normals further down than that, to where little is left
// (CITYX_WISP_LINED): so the game's black lines run on down the tail from the trunk's, one body, and it writes beside its normals how much
// lighter they are to be drawn (CityXOutlineInk), so they thin away with it. The SEE-THROUGH one (_SURFACE_TYPE_TRANSPARENT) draws the rest,
// with the see-through things, after the lines, both sides of it (the far tongues show between the near ones), and draws those lines over
// itself again as they were drawn on the world, or it would cover its own. CityXWispDepth marks its depth first wherever there is much of it
// (CITYX_WISP_HIDES), so that there only the nearest of it is drawn.
#ifndef CITYX_WISP_INCLUDED
#define CITYX_WISP_INCLUDED

// Where the tail's paint is in the body's (SourceArt/PhantomPerson/game_data.py): from the tail's top to its tip across the picture.
#define CITYX_WISP_ALONG_FROM 0.004
#define CITYX_WISP_ALONG 0.992
// How many tongues it has (tail.py), and how far inside its own share of the first coordinate a tongue's two edges are (game_data.py).
#define CITYX_WISP_TONGUES 7.0
#define CITYX_WISP_EDGE 0.02
#define CITYX_WISP_GOLDEN 0.6180339887

// How far a tongue's tip swings, metres, and how fast, radians a second (a wave every four seconds); how many radians further on in the wave
// its tip is than its root (most of an S along it); and how soon down it the swing grows (1: evenly; 2: all of it near the tip, which is
// where nothing is left to see).
#define CITYX_WISP_SWING 0.2
#define CITYX_WISP_RATE 1.5
#define CITYX_WISP_WAVE 5.0
#define CITYX_WISP_SWINGS 1.3
// The whole tail's drift: how far its end goes to either side, metres, how fast, radians a second, how many radians further on its end is
// than its top, and how far down its length it begins.
#define CITYX_WISP_DRIFT 0.1
#define CITYX_WISP_DRIFT_RATE 1.05
#define CITYX_WISP_DRIFT_WAVE 4.2
#define CITYX_WISP_DRIFTS_FROM 0.15

// The tail is whole down to the first of these, of its length, and as thin as its length makes it by the second: that much of it is left
// there. Each tongue then thins along its own length to nothing at its tip, whole down to this far along it.
#define CITYX_WISP_WHOLE_TO 0.2
#define CITYX_WISP_THIN_BY 0.95
#define CITYX_WISP_THINNEST 0.55
#define CITYX_WISP_OWN_WHOLE_TO 0.3
// The gap between two tongues: how slowly it opens (1: a straight V; more: a narrower one that widens late), and how soon after they
// part its edge has come in to the tongue's own line, of a tongue's length.
#define CITYX_WISP_GAP 1.3
#define CITYX_WISP_PARTED_BY 0.12
// A tongue's edge: how soft it is where the tongues part and at its tip, of half its width.
#define CITYX_WISP_SOFT 0.1
#define CITYX_WISP_SOFT_AT_TIP 0.5
// The noise that wears it into strands: how many of its cells lie across a tongue and down one (long streaks), how fast they run down it,
// cells a second, how far they move the edge at most, of half its width, and how far down a tongue that is reached.
#define CITYX_WISP_WORN_ACROSS 2.6
#define CITYX_WISP_WORN_DOWN 1.7
#define CITYX_WISP_RUNS 0.45
#define CITYX_WISP_WORN 0.5
#define CITYX_WISP_WORN_BY 0.5
// How far a surface has to face the eye (the cosine) to be drawn in full once the tail has thinned, its outline fading from there; and
// under how little of it nothing is drawn.
#define CITYX_WISP_FACES 0.6
#define CITYX_WISP_NOTHING 0.02
// Over this much of it the tail is solid, and the solid material's; the black lines are drawn in full down to the first of these and are
// gone by the second, where its depth and normals are marked no further.
#define CITYX_WISP_SOLID 0.995
#define CITYX_WISP_LINES_FULL 0.9
#define CITYX_WISP_LINED 0.5
// And they are gone this far down a tongue: where the tongues part, a line round the gap between two was a black dash.
#define CITYX_WISP_LINES_DOWN_TO 0.2
// Where this much of it is there, what is behind it of itself is not drawn (CityXWispDepth); thinner, its layers lie over each other softly.
#define CITYX_WISP_HIDES 0.4
// It is lit as mist, all of it as if facing the light, by the time this little of it is left; and it throws a shadow down to where
// this much of its length is left, which is where its tongues part.
#define CITYX_WISP_MIST_BY 0.5
#define CITYX_WISP_SHADOW_TO 0.9
// How much lighter a line is drawn is written beside the normals as this share of it at most: everything else writes 0 there, and a
// picture with nothing there at all reads 1, which CityXOutlineInk takes for nothing written.
#define CITYX_WISP_UNLINED_MOST 0.9

// paint, place: the mesh's coordinates, how far down the tail a point is (across the paint), and which tongue with where across it and how
// far down it.
float3 CityXWispWaved(float3 positionOS, float2 paint, float2 place)
{
#if defined(_CITYX_WISP)
    float along = saturate((paint.x - CITYX_WISP_ALONG_FROM) / CITYX_WISP_ALONG);
    float t = _Time.y * CITYX_WISP_DRIFT_RATE;
    float3 drift = float3(sin(t - along * CITYX_WISP_DRIFT_WAVE), 0.3 * sin(t * 0.77 - along * CITYX_WISP_DRIFT_WAVE * 0.7 + 1.3), 0.0)
        * (CITYX_WISP_DRIFT * smoothstep(CITYX_WISP_DRIFTS_FROM, 1.0, along));

    float down = max(place.y, 0.0);
    float beat = frac(floor(place.x * CITYX_WISP_TONGUES) * CITYX_WISP_GOLDEN) * 6.2831853;
    t = _Time.y * CITYX_WISP_RATE;
    float3 swing = float3(sin(t + beat - down * CITYX_WISP_WAVE),
        0.35 * sin(t * 1.31 + beat * 1.7 - down * CITYX_WISP_WAVE * 0.6),
        cos(t * 0.83 + beat * 2.3 - down * CITYX_WISP_WAVE * 0.8));
    return positionOS + drift + swing * (CITYX_WISP_SWING * pow(down, CITYX_WISP_SWINGS));
#else
    return positionOS;
#endif
}

float2 CityXWispSlope(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030));
    p += dot(p, p.yx + 33.33);
    float turn = frac((p.x + p.y) * p.x) * 6.2831853;
    return float2(cos(turn), sin(turn));
}

// Smooth random over a plane, about -0.5 to 0.5: slopes at the corners of its cells (not heights, which leave square blots where they are cut).
float CityXWispNoise(float2 x)
{
    float2 i = floor(x);
    float2 f = frac(x);
    float2 w = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
    float a = dot(CityXWispSlope(i), f);
    float b = dot(CityXWispSlope(i + float2(1.0, 0.0)), f - float2(1.0, 0.0));
    float c = dot(CityXWispSlope(i + float2(0.0, 1.0)), f - float2(0.0, 1.0));
    float d = dot(CityXWispSlope(i + float2(1.0, 1.0)), f - float2(1.0, 1.0));
    return 0.7 * lerp(lerp(a, b, w.x), lerp(c, d, w.x), w.y);
}

// How much of the tail is left this far down its length, 1 whole, whichever tongue it is.
half CityXWispLeftAlong(float2 paint)
{
    return lerp(1.0, CITYX_WISP_THINNEST, smoothstep(CITYX_WISP_WHOLE_TO, CITYX_WISP_THIN_BY, saturate((paint.x - CITYX_WISP_ALONG_FROM) / CITYX_WISP_ALONG)));
}

// How much of the tail is there at this place of it, whichever way it is seen, 1 whole to 0 gone: paint and place as the mesh has them. And
// how far it still has to thin, 1 where nothing has gone yet.
half CityXWispWhole(float2 paint, float2 place, out half left)
{
    float tongues = place.x * CITYX_WISP_TONGUES;
    float tongue = floor(tongues);
    float across = (frac(tongues) - CITYX_WISP_EDGE) / (1.0 - 2.0 * CITYX_WISP_EDGE) * 2.0 - 1.0;   // -1 the tongue's one edge, 0 its middle, 1 its other
    float down = place.y;
    left = CityXWispLeftAlong(paint) * (1.0 - smoothstep(CITYX_WISP_OWN_WHOLE_TO, 1.0, down));

    float2 at = float2(across * CITYX_WISP_WORN_ACROSS + tongue * 7.31, down * CITYX_WISP_WORN_DOWN - _Time.y * CITYX_WISP_RUNS);
    float worn = (CityXWispNoise(at) * 0.65 + CityXWispNoise(at * 2.07 + 3.7) * 0.35) * 2.0 * CITYX_WISP_WORN * smoothstep(0.0, CITYX_WISP_WORN_BY, down);
    // Inside the tongue by this much of half its width: over 0 it is there. Nothing is cut above where the tongues part, the line between
    // two of them least of all, so the edge is laid outside the tongue there and comes in to its own line as the gap opens.
    float inside = 1.0 - abs(across) - pow(max(down, 0.0), CITYX_WISP_GAP) + worn;
    float soft = lerp(CITYX_WISP_SOFT, CITYX_WISP_SOFT_AT_TIP, down);
    float edge = lerp(-soft, soft, saturate(down / CITYX_WISP_PARTED_BY));
    return smoothstep(edge - soft, edge + soft, inside) * left;
}

// The same as it is seen: edgeOn 0 where the surface faces the eye to 1 where it is seen edge-on, and let go there once it has thinned.
half CityXWispSeen(half whole, half left, half edgeOn)
{
    return whole * lerp(smoothstep(0.0, CITYX_WISP_FACES, 1.0 - saturate(edgeOn)), 1.0, left * left);
}

// How far it is lit as mist is, 0 as the body is to 1 as if all of it faced the light.
half CityXWispMist(half left)
{
    return 1.0 - smoothstep(CITYX_WISP_MIST_BY, 1.0, left);
}

// What the solid material writes beside its normals: how much lighter the game's black lines are drawn there. down: how far down its tongue.
half CityXWispUnlined(half whole, float down)
{
    return max(1.0 - smoothstep(CITYX_WISP_LINED, CITYX_WISP_LINES_FULL, whole), smoothstep(0.0, CITYX_WISP_LINES_DOWN_TO, down)) * CITYX_WISP_UNLINED_MOST;
}

// The shadow pass cuts by the paint's alpha at a half, and has only the paint's coordinates.
#if defined(_CITYX_WISP) && defined(CITYX_WISP_CUTS_ITS_SHADOW)
half4 CityXWispAlbedoAlpha(float2 uv, TEXTURE2D_PARAM(albedoAlphaMap, sampler_albedoAlphaMap))
{
    half4 colour = SampleAlbedoAlpha(uv, TEXTURE2D_ARGS(albedoAlphaMap, sampler_albedoAlphaMap));
    colour.a = saturate(0.5 + CityXWispLeftAlong(uv) - CITYX_WISP_SHADOW_TO);
    return colour;
}
#define SampleAlbedoAlpha(uv, map) CityXWispAlbedoAlpha(uv, map)
#endif

#endif
