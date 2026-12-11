#ifndef CITYX_FINISH_INCLUDED
#define CITYX_FINISH_INCLUDED

// THE PAINT'S FINISH (Character/Body/PaintFinish.cs, docs/PAINT_FINISH.md; owner, 2026-12-08, after ModNation Racers' creator: "id like
// to be able to paint yellow teeth and then use the metallic slider to make them shiny"). A painted body has a second picture beside its
// paint, the finish map: for every texel how much it is metal (red), rubber (green), cloth (blue) and plastic (alpha). The four mix:
//   metal: the paint mirrors a bright sky over a darker ground, split at a hard horizon that slides as the body or the eye turns (the
//     chrome of a cartoon), and a light on it leaves one small, bright highlight tinted by the paint. The horizon sits low, so what
//     faces the eye mirrors the sky: a small painted thing made metal (a tooth) comes out brighter, not darker. The top half of the
//     slider is polish (CityXFinishPolish; owner, 2026-12-08: "can we make the max metallic shine even shinier"): a white-hot gleam
//     along the horizon over a darker ground, edges that turn white as they turn from the eye, and a bigger highlight with a glow
//     round it, bright enough for the game's bloom (the creator's own camera has none, so all of it reads without). And metal mirrors
//     the light there really is (owner, 2026-12-08: "can it actually bounce off light ingame or reflect it somehow"): over the horizon
//     the real sky's colours (CityXFinishMirror: pale blue by day, orange at sunset, next to nothing at night), on its shade side as
//     on its lit one; and a lamp's highlight is the lamp's own colour at nearly full strength well out into its reach
//     (CityXFinishGlint), so the lamps a body passes slide over it one after another;
//   plastic: the paint keeps its own colour all over (no mirror: a little metal is dull metal, not plastic), and a light leaves one
//     tight, pure white highlight with a crisp edge: a small dot with a little plastic (a matt toy), a bigger and brighter one with
//     all of it, and then a thin pale line round its edges too (a glossy figure, a helmet);
//   rubber: soft where metal and plastic are hard (owner, 2026-12-08: "make the rubber more "rubberlike""; what tells rubber from
//     plastic is a highlight that is wide, dull and fades out, where plastic's is tight, white and edged, and light that seems to go
//     a little way into it). A light leaves a wide glow that fades out with no edge, in a paler tone of the paint, and nothing
//     brighter in the middle of it: an eraser (owner, 2026-12-08, of a white core it had near the slider's end: "the rubber effect in
//     mod nation is like an eraser", "get rid of when it turns like white reflective the grey is fine"); the edge between its lit
//     and shade sides is a gradient, not a line; and its shade side is lifted a little, as by light through it;
//   cloth: no highlight of any kind (owner, 2026-12-08: "the cloth more "clothlike""; what games draw cloth by is no shine, light
//     wrapped round past the edge of the shade, a sheen of fuzz at grazing angles, and the weave itself). A weave of threads over
//     and under each other, each rounded (the paint's own texels, faded out with distance before it can shimmer); light that wraps
//     round into the shade side over a soft edge; a paler fuzz where the surface turns away from the eye; and a shade side less
//     dark (CityXFinishSoftens).
// In the creator a third picture, _FinishPick, is 1 where the select tool has a texel picked, which shimmers so that what is picked is
// seen.
//
// A body with no finish (nearly all of them) pays for none of this: the map is read, and the finish lit, only on a material whose
// _ClearCoatMask is on. That float is URP Lit's own, in its per-material buffer and never read by Lit (it is ComplexLit's): a float of
// this file's own would sit outside that buffer and take every CityX/Lit material out of the SRP batcher. At 2 the creator's picked
// picture is read as well (PaintFinish.LitAndPicked).

// Metal, rubber, cloth, plastic. Set by CityXInitializeLitSurface; nothing where there is no finish map (CityX/Facade).
static half4 cityxFinish = half4(0.0, 0.0, 0.0, 0.0);
// 1 where the creator's select tool has this point picked.
static half cityxFinishPicked = 0.0;
// Cloth's weave at this point: 1 on a thread that lies under its neighbours, 0 on one over them and wherever the threads are too fine to draw.
static half cityxFinishWeave = 0.0;

// What metal mirrors, as shares of the paint's own colour: the sky at the horizon and overhead, the ground just under the horizon and
// underfoot. And how wide the horizon's edge is, in the mirrored direction's height.
#define CITYX_METAL_SKY_LOW 1.45
#define CITYX_METAL_SKY_HIGH 1.0
#define CITYX_METAL_GROUND_HIGH 0.62
#define CITYX_METAL_GROUND_LOW 0.85
#define CITYX_METAL_HORIZON 0.03
// The mirrored direction's height at which the horizon lies.
#define CITYX_METAL_HORIZON_AT -0.3
// Polish: the metal amount it starts at (it is full at 1). Polished full, the ground just under the horizon is this share of the
// paint; a gleam this far up from the horizon goes this far toward white; the edges go toward white from this far off facing the eye
// to this far (1 - N.V), by this much; the highlight shows from this cosine and is this strong (over 1: it blooms), with a glow round
// it this much wider (in the cosine) and this strong.
#define CITYX_POLISH_FROM 0.5
#define CITYX_POLISH_GROUND_HIGH 0.38
#define CITYX_POLISH_GLEAM_HEIGHT 0.16
#define CITYX_POLISH_GLEAM 0.85
#define CITYX_POLISH_RIM_FROM 0.62
#define CITYX_POLISH_RIM_FULL 0.9
#define CITYX_POLISH_RIM 0.7
#define CITYX_POLISH_SHINE_AT 0.95
#define CITYX_POLISH_SHINE 3.0
#define CITYX_POLISH_GLOW_WIDTH 0.07
#define CITYX_POLISH_GLOW 0.45
// The real sky in the metal: how much of it unpolished metal mirrors and polished metal does, how much of the paint's colour is in it,
// and the day sky mirrored where none is set (the creator).
#define CITYX_MIRROR_PLAIN 0.2
#define CITYX_MIRROR_POLISHED 0.45
#define CITYX_MIRROR_TINT 0.9
#define CITYX_MIRROR_DAY_HORIZON half3(0.78, 0.86, 1.0)
#define CITYX_MIRROR_DAY_TOP half3(0.32, 0.52, 0.95)
// A lamp's highlight on metal is full once this many times its light at the surface reaches 1.
#define CITYX_METAL_LAMP_REACH 8.0

// The sky metal mirrors (View/Lighting/SkyMirror.cs): the dome's colours at its horizon and overhead, a 1 where one is set.
half4 _CityXMirrorHorizon;
half4 _CityXMirrorTop;
// Metal's highlight: the cosine between the surface and the halfway direction at which it shows, half its edge, how strong, and how much
// of the paint's colour is in it.
#define CITYX_METAL_SHINE_AT 0.975
#define CITYX_METAL_SHINE_EDGE 0.006
#define CITYX_METAL_SHINE 1.3
#define CITYX_METAL_SHINE_TINT 0.5
// Plastic's highlight: the cosine it shows from with a little plastic (a dot) and with all of it, half its edge, how strong at each,
// and the slider amount by which it is all there. Its edge line, on the top half of the slider: how far off facing the eye it lies
// (1 - N.V), half its edge, and how far toward white the paint goes on it.
#define CITYX_PLASTIC_SHINE_DOT 0.992
#define CITYX_PLASTIC_SHINE_BIG 0.955
#define CITYX_PLASTIC_SHINE_EDGE 0.003
#define CITYX_PLASTIC_SHINE_LITTLE 0.6
#define CITYX_PLASTIC_SHINE_ALL 1.6
#define CITYX_PLASTIC_SHINE_IN 0.15
#define CITYX_PLASTIC_RIM_FROM 0.3
#define CITYX_PLASTIC_RIM_AT 0.74
#define CITYX_PLASTIC_RIM_EDGE 0.02
#define CITYX_PLASTIC_RIM 0.75
// Plastic's glaze: with no light on it at all a glossy thing still mirrors the sky, which is how it is known for plastic in the shade
// (owner, 2026-12-11: "even on plastic100 it doesnt look noticeable enough ingame especially when you are in shade"). What turns the
// eye's line up past this height shows the sky as a pale glaze with a crisp edge, this much of it at the slider's end, this far
// toward white.
#define CITYX_PLASTIC_GLAZE_AT 0.42
#define CITYX_PLASTIC_GLAZE_EDGE 0.035
#define CITYX_PLASTIC_GLAZE 0.65
#define CITYX_PLASTIC_GLAZE_WHITE 0.55
// Rubber's glow: the cosine it fades out at with a little rubber and with all of it (the more rubber, the wider), how strong, and how
// much of the paint's colour is in it.
#define CITYX_RUBBER_GLOW_NARROW 0.93
#define CITYX_RUBBER_GLOW_WIDE 0.74
#define CITYX_RUBBER_GLOW 0.5
#define CITYX_RUBBER_GLOW_TINT 0.45
// How much wider than the cel line the edge between rubber's lit side and its shade side is (in the light, 0 to 1), and cloth's; how
// far round into the shade cloth's light wraps (in N.L); and how far toward its lit side rubber's shade side is lifted.
#define CITYX_RUBBER_SOFT_EDGE 0.3
#define CITYX_CLOTH_SOFT_EDGE 0.22
#define CITYX_CLOTH_WRAP 0.2
#define CITYX_RUBBER_SOFTENS 0.14
// Cloth's fuzz: how far off facing the eye it starts and is full (1 - N.V), and how far toward white the paint goes there.
#define CITYX_CLOTH_FUZZ_FROM 0.35
#define CITYX_CLOTH_FUZZ_FULL 0.85
#define CITYX_CLOTH_FUZZ 0.3
// How much darker cloth is where it faces the eye squarely than at its edges: fibres seen end on, the look of felt and velvet.
#define CITYX_CLOTH_FACE_ON 0.14
// Its weave: threads across the whole paint atlas each way (a thread is four texels, a finger's width on the 2.6 m body: seen from where the creator stands), how much darker a thread lying under is, and how
// many threads to a pixel it takes for the weave to be gone.
#define CITYX_CLOTH_THREADS float2(192.0, 448.0)
#define CITYX_CLOTH_WEAVE 0.34
#define CITYX_CLOTH_WEAVE_GONE 0.7
// How far toward its lit side cloth's shade side is lifted.
#define CITYX_CLOTH_SOFTENS 0.15
// What is picked: how far toward a contrasting tone it goes at rest, how much more at the top of its beat, and the beat's speed.
#define CITYX_PICKED_REST 0.38
#define CITYX_PICKED_BEAT 0.2
#define CITYX_PICKED_SPEED 7.0

#if defined(CITYX_FINISH_MAP)
TEXTURE2D(_FinishMap);
SAMPLER(sampler_FinishMap);
TEXTURE2D(_FinishPick);

// URP's InitializeStandardLitSurfaceData, and the finish under the same point of the paint. CityX/Lit's forward pass calls this in its place.
void CityXInitializeLitSurface(float2 uv, out SurfaceData surfaceData)
{
    InitializeStandardLitSurfaceData(uv, surfaceData);
    // (Out here: a pixel's neighbours must all work it out for it to be known how fine the threads are.)
    float2 threads = uv * CITYX_CLOTH_THREADS;
    float2 fine = fwidth(threads);
    [branch] if (_ClearCoatMask > 0.5)
    {
        cityxFinish = SAMPLE_TEXTURE2D_LOD(_FinishMap, sampler_FinishMap, uv, 0);
        [branch] if (_ClearCoatMask > 1.5)
        {
            cityxFinishPicked = SAMPLE_TEXTURE2D_LOD(_FinishPick, sampler_FinishMap, uv, 0).r;
        }
        // A plain weave: every other thread runs the other way, over its neighbours; each is rounded, dark down its two edges.
        float2 thread = floor(threads);
        float2 within = frac(threads);
        half across = fmod(thread.x + thread.y, 2.0) > 0.5 ? within.x : within.y;
        half edge = abs(across * 2.0 - 1.0);
        cityxFinishWeave = edge * edge * saturate(1.0 - max(fine.x, fine.y) / CITYX_CLOTH_WEAVE_GONE);
    }
}
#endif

bool CityXFinished()
{
    return any(cityxFinish > 0.004);
}

// How polished the metal is: none up to CITYX_POLISH_FROM of the slider, all of it at the slider's end.
half CityXFinishPolish()
{
    return smoothstep(CITYX_POLISH_FROM, 1.0, cityxFinish.r);
}

// The paint's own colour as the finish shows it under any light: metal's mirrored sky and ground, plastic's edge line, cloth's weave and fuzz.
half3 CityXFinishBody(half3 diffuse, half3 normalWS, half3 viewDirectionWS)
{
    half polish = CityXFinishPolish();
    half height = reflect(-viewDirectionWS, normalWS).y - CITYX_METAL_HORIZON_AT;
    half sky = lerp(CITYX_METAL_SKY_LOW, CITYX_METAL_SKY_HIGH, saturate(height / (1.0 - CITYX_METAL_HORIZON_AT)));
    half ground = lerp(lerp(CITYX_METAL_GROUND_HIGH, CITYX_POLISH_GROUND_HIGH, polish), CITYX_METAL_GROUND_LOW,
                       saturate(-height / (1.0 + CITYX_METAL_HORIZON_AT)));
    half over = smoothstep(-CITYX_METAL_HORIZON, CITYX_METAL_HORIZON, height);
    diffuse *= lerp(1.0, lerp(ground, sky, over), cityxFinish.r);

    half away = 1.0 - saturate(dot(normalWS, viewDirectionWS));
    half gleam = over * (1.0 - smoothstep(CITYX_POLISH_GLEAM_HEIGHT * 0.6, CITYX_POLISH_GLEAM_HEIGHT, height)) * CITYX_POLISH_GLEAM;
    half rim = smoothstep(CITYX_POLISH_RIM_FROM, CITYX_POLISH_RIM_FULL, away) * CITYX_POLISH_RIM;
    diffuse = lerp(diffuse, half3(1.0, 1.0, 1.0), max(gleam, rim) * polish);

    half edgeLine = smoothstep(CITYX_PLASTIC_RIM_AT - CITYX_PLASTIC_RIM_EDGE, CITYX_PLASTIC_RIM_AT + CITYX_PLASTIC_RIM_EDGE, away);
    diffuse = lerp(diffuse, half3(1.0, 1.0, 1.0), edgeLine * smoothstep(CITYX_PLASTIC_RIM_FROM, 1.0, cityxFinish.a) * CITYX_PLASTIC_RIM);

    diffuse *= 1.0 - cityxFinishWeave * cityxFinish.b * CITYX_CLOTH_WEAVE;
    diffuse *= 1.0 - (1.0 - away) * (1.0 - away) * cityxFinish.b * CITYX_CLOTH_FACE_ON;
    half fuzz = smoothstep(CITYX_CLOTH_FUZZ_FROM, CITYX_CLOTH_FUZZ_FULL, away) * cityxFinish.b * CITYX_CLOTH_FUZZ;
    return lerp(diffuse, half3(1.0, 1.0, 1.0), fuzz);
}

// The real sky as the metal mirrors it, over its horizon: light of its own, whatever lights the surface.
half3 CityXFinishMirror(half3 albedo, half3 normalWS, half3 viewDirectionWS)
{
    half height = reflect(-viewDirectionWS, normalWS).y - CITYX_METAL_HORIZON_AT;
    half over = smoothstep(-CITYX_METAL_HORIZON, CITYX_METAL_HORIZON, height);
    half3 horizon = _CityXMirrorHorizon.a > 0.5 ? _CityXMirrorHorizon.rgb : CITYX_MIRROR_DAY_HORIZON;
    half3 top = _CityXMirrorTop.a > 0.5 ? _CityXMirrorTop.rgb : CITYX_MIRROR_DAY_TOP;
    half3 sky = lerp(horizon, top, saturate(height / (1.0 - CITYX_METAL_HORIZON_AT)));
    half share = cityxFinish.r * lerp(CITYX_MIRROR_PLAIN, CITYX_MIRROR_POLISHED, CityXFinishPolish());
    half3 mirrored = sky * lerp(half3(1.0, 1.0, 1.0), albedo, CITYX_MIRROR_TINT) * (over * share);
    // Plastic's glaze: the sky itself, paler, over the paint (not tinted by it: the gloss is a coat on top).
    half reflectedUp = reflect(-viewDirectionWS, normalWS).y;
    half glaze = smoothstep(CITYX_PLASTIC_GLAZE_AT - CITYX_PLASTIC_GLAZE_EDGE, CITYX_PLASTIC_GLAZE_AT + CITYX_PLASTIC_GLAZE_EDGE, reflectedUp)
                 * cityxFinish.a * CITYX_PLASTIC_GLAZE;
    half skyBright = dot(horizon, half3(0.2126, 0.7152, 0.0722));
    return mirrored + lerp(horizon, half3(skyBright, skyBright, skyBright), CITYX_PLASTIC_GLAZE_WHITE) * glaze;
}

// A lamp's light as metal's highlight takes it: the lamp's own colour, at nearly full strength well out into its reach. As the paint
// takes it (the light's colour times how much of it arrives) a lamp a few metres off left no highlight to see.
half3 CityXFinishGlint(half3 lampColour, half arrives)
{
    half bright = max(lampColour.r, max(lampColour.g, lampColour.b));
    return lampColour / max(bright, 0.0001) * saturate(bright * arrives * CITYX_METAL_LAMP_REACH);
}

// How far toward its lit side the finish lifts a surface's shade side: cloth scatters light round into its shade.
half CityXFinishSoftens()
{
    return saturate(cityxFinish.b * CITYX_CLOTH_SOFTENS + cityxFinish.g * CITYX_RUBBER_SOFTENS);
}

// How much wider than the cel line the edge between the lit side and the shade side is: rubber's and cloth's are gradients.
half CityXFinishSoftEdge()
{
    return cityxFinish.g * CITYX_RUBBER_SOFT_EDGE + cityxFinish.b * CITYX_CLOTH_SOFT_EDGE;
}

// How far round into the shade side the light wraps, in N.L: cloth's fibres pass it on.
half CityXFinishWrap()
{
    return cityxFinish.b * CITYX_CLOTH_WRAP;
}

// How much of a surface's own highlight (the rain's wet, a material's shine) the finish leaves: cloth has none.
half CityXFinishKeepsShine()
{
    return 1.0 - cityxFinish.b;
}

// The highlights one light leaves on the finish. <lightColour> is the light as it reaches the lit side (nothing on the shade side), and
// <glintColour> the same as metal's highlight takes it (CityXFinishGlint for a lamp).
half3 CityXFinishShine(half3 albedo, half3 lightColour, half3 glintColour, half3 normalWS, half3 lightDirectionWS, half3 viewDirectionWS)
{
    half NdotH = saturate(dot(normalWS, SafeNormalize(lightDirectionWS + viewDirectionWS)));

    half glowFrom = lerp(CITYX_RUBBER_GLOW_NARROW, CITYX_RUBBER_GLOW_WIDE, cityxFinish.g);
    half glow = saturate((NdotH - glowFrom) / (1.0 - glowFrom));
    half3 rubber = lerp(half3(1.0, 1.0, 1.0), albedo, CITYX_RUBBER_GLOW_TINT) * (glow * glow * cityxFinish.g * CITYX_RUBBER_GLOW);

    half polish = CityXFinishPolish();
    half metalAt = lerp(CITYX_METAL_SHINE_AT, CITYX_POLISH_SHINE_AT, polish);
    half metal = smoothstep(metalAt - CITYX_METAL_SHINE_EDGE, metalAt + CITYX_METAL_SHINE_EDGE, NdotH)
                 * cityxFinish.r * lerp(CITYX_METAL_SHINE, CITYX_POLISH_SHINE, polish);
    metal += smoothstep(metalAt - CITYX_POLISH_GLOW_WIDTH, metalAt, NdotH) * polish * CITYX_POLISH_GLOW;

    half plasticAt = lerp(CITYX_PLASTIC_SHINE_DOT, CITYX_PLASTIC_SHINE_BIG, cityxFinish.a);
    half plastic = smoothstep(plasticAt - CITYX_PLASTIC_SHINE_EDGE, plasticAt + CITYX_PLASTIC_SHINE_EDGE, NdotH)
                   * saturate(cityxFinish.a / CITYX_PLASTIC_SHINE_IN) * lerp(CITYX_PLASTIC_SHINE_LITTLE, CITYX_PLASTIC_SHINE_ALL, cityxFinish.a);

    half3 shine = rubber * lightColour + (lerp(half3(1.0, 1.0, 1.0), albedo, CITYX_METAL_SHINE_TINT) * metal + plastic) * glintColour;
    return shine * CityXFinishKeepsShine();
}

// The finish as URP's own lighting has it, with cel shading off.
void CityXFinishSurface(inout SurfaceData surfaceData)
{
    surfaceData.metallic = max(surfaceData.metallic, cityxFinish.r);
    surfaceData.smoothness = max(surfaceData.smoothness, max(cityxFinish.r * 0.9, max(cityxFinish.a * 0.85, cityxFinish.g * 0.45))) * CityXFinishKeepsShine();
}

// A lit colour where the creator's select tool has the paint picked: beating toward a tone that shows on it, dark on light paint and
// light on dark.
half3 CityXFinishPicked(half3 colour)
{
    half3 other = dot(colour, half3(0.299, 0.587, 0.114)) > 0.4 ? half3(0.1, 0.08, 0.02) : half3(1.0, 0.92, 0.6);
    return lerp(colour, other, cityxFinishPicked * (CITYX_PICKED_REST + CITYX_PICKED_BEAT * sin(_Time.y * CITYX_PICKED_SPEED)));
}

#endif
