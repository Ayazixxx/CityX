// A DRINK SEEN THROUGH ITS BOTTLE (docs/PHIZZ_CAN.md; owner, 2026-11-23: "make the glass bottle full of piss yellow liquid and when you drink its, it visually
// lowers until empty"). The bottles' glass is opaque, so the game's black line is drawn round it (a see-through one gets none and reads as a smudge): the
// drink is the glass itself coloured below the liquid's level. The level is a height in the world, so it stays level as the bottle tips, and it goes down
// as the bottle is drunk (BottledDrink sets it per bottle, on its own renderers; never set, the level is below everything and nothing shows). And the
// surface leans as the bottle is moved (_CityXLiquidTilt, LiquidSlosh; owner, 2026-12-09: "moving liquid on the inside"): its rise a metre along the
// world's x and z, about a point in the middle of the drink.
#ifndef CITYX_LIQUID_INCLUDED
#define CITYX_LIQUID_INCLUDED

float _CityXLiquidLevel;
// xy: the surface's rise for each metre along the world's x and z; zw: the world x and z it leans about. Never set, it is level.
float4 _CityXLiquidTilt;
half4 _CityXLiquidColour;

// How far under the level the top of the drink shows lighter, metres: its surface.
#define CITYX_LIQUID_SURFACE 0.012

void CityXApplyLiquid(inout SurfaceData surfaceData, float3 positionWS)
{
    float below = _CityXLiquidLevel + dot(_CityXLiquidTilt.xy, positionWS.xz - _CityXLiquidTilt.zw) - positionWS.y;
    if (below > 0.0)
    {
        half surface = below < CITYX_LIQUID_SURFACE ? 1.0h : 0.0h;
        surfaceData.albedo = lerp(_CityXLiquidColour.rgb, min(_CityXLiquidColour.rgb * 1.25h, 1.0h), surface);
    }
}

#endif
