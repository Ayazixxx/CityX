using UnityEngine;

namespace CityX.View
{
    /// <summary>
    /// Everything the sky looks like at a given moment, as a pure function of
    /// the time of day. Ported from city/day_night_cycle.gd.
    ///
    /// A PURE FUNCTION, WITH THE APPLYING DONE ELSEWHERE. The Godot original
    /// computed and applied in one _process, which meant the only way to ask
    /// "what does dusk look like" was to sit and wait for dusk. Every value
    /// here can be sampled at any moment of the cycle instantly, which is what
    /// makes a 34-minute cycle testable at all.
    ///
    /// The sun and moon share one rotation axis and stay exactly 180 degrees
    /// apart, so they trace the same arc and whichever is above the horizon
    /// lights the world while the other fades out -- rather than both
    /// contributing at once, which reads as a physically wrong double noon.
    /// </summary>
    public static class SkyCycle
    {
        public const float DaySeconds = 20.0f * 60.0f;
        public const float NightSeconds = 14.0f * 60.0f;
        public const float CycleSeconds = DaySeconds + NightSeconds;

        /// <summary>
        /// Mid-morning rather than the exact instant of sunrise, so the world
        /// opens somewhere lit instead of at the dimmest moment of the day.
        /// </summary>
        public const float StartSeconds = DaySeconds * 0.25f;

        /// <summary>
        /// Carried from the massing scene's fixed sun, so noon shadows still
        /// fall the direction the concrete was tuned to look right under.
        /// </summary>
        public const float AzimuthDegrees = 145.0f;

        /// <summary>
        /// Daylight is WARM. Godot's original sun here was a blue lamp, which
        /// against a blue ambient and a navy sky produced exactly the flat cold
        /// "engine default" look. Real midday sun lands slightly warm of white;
        /// the BLUE in an outdoor scene belongs to the sky filling the shadows.
        /// Warm key against cool fill is most of what reads as real lighting.
        /// </summary>
        public static readonly Color SunColour = new Color(1.0f, 0.955f, 0.885f);

        public static readonly Color SunsetSunColour = new Color(1.0f, 0.55f, 0.32f);
        // A paler blue than it was (0.62, 0.72, 1.0): moonlight reads as cold, not as a blue floodlight (2026-10-09 lighting pass).
        public static readonly Color MoonColour = new Color(0.70f, 0.78f, 1.0f);

        /// <summary>
        /// Godot's own SUN_ENERGY, restored.
        ///
        /// This sat at 1.15 for one stated reason: with no tonemapping in the
        /// pipeline, anything much above 1 drove every sunlit face to flat
        /// white and the concrete read as painted render. That reason is gone
        /// -- the pipeline tonemaps now -- and the cap was costing the thing it
        /// was protecting. A key light barely above its own fill cannot make
        /// contrast, and a city with no contrast is the flat look this pass is
        /// about. Values above 1 are meaningful again: the renderer works in
        /// HDR and the curve brings the highlights back down with a roll-off
        /// instead of clipping them.
        /// </summary>
        public const float SunIntensityNoon = 1.9f;   // 2.4 until the shade's fill was raised (AmbientDayEnergy): with the fill, the sunlit side is as bright as it was

        /// <summary>
        /// Real moonlight is about a millionth of sunlight, which is far too
        /// dim to see by. This is a legibility number, not a physical one.
        /// (2026-10-09: raised to 0.3 on the research line that night should "feel dark without being dark", and rejected by the owner the same
        /// day -- a moonlit grey-blue city: "at nighttime it needs to be darker", "it should be almost pitch black at night like minecraft". Now
        /// only the faintest outline; the light at night is the lit rooms and the lamps over powered doors.)
        /// </summary>
        public const float MoonIntensityPeak = 0.06f;

        /// <summary>
        /// Keeps the golden hour actually lit. A straight sin() falls off so
        /// fast that the interesting half-hour either side of the horizon is
        /// already dark by the time the sun looks low.
        /// </summary>
        public const float ElevationFalloffExponent = 0.55f;

        /// <summary>
        /// How wide, in sine-of-elevation, the sunset glow reaches either side
        /// of the horizon. It peaks at BOTH crossings, because sunrise and
        /// sunset are the same physical moment in opposite directions.
        /// </summary>
        public const float SunsetHalfWidth = 0.3f;

        // --- ambient, now Godot's own numbers rather than the port's.
        // ---
        // --- THIS IS MOST OF WHY THE TWO BUILDS LOOKED DIFFERENT. The port
        // --- filled the world with a bright, near-grey ambient about three
        // --- times Godot's, and day_night_cycle.gd names precisely what that
        // --- does: a high uniform ambient floods every crevice and erases the
        // --- shading gradient that makes a surface read as solid. Flat, in
        // --- other words -- and a city of plain concrete boxes has less
        // --- tolerance for that than almost anything else would.
        // ---
        // --- Godot's fill is a fifth as bright and properly BLUE, because
        // --- outdoors that is physically what ambient light IS: the sky dome
        // --- filling in everything the sun does not reach directly. The sun
        // --- does the lighting; this only fills. Warm key against cool fill is
        // --- most of what reads as real lighting at all.
        // ---
        // --- COLOUR AND ENERGY STAY APART, as Godot keeps them, because they
        // --- are tuned against each other: the blue is strong and the
        // --- brightness is low, and multiplying them together into one colour
        // --- would hide that and invite somebody to "fix" the dimness later.

        // --- THE SHADE IS A COLOUR, NOT THE DARK (2026-12-11). The fill above was Godot's, a fifth of this, under a sun that shaded smoothly.
        // --- With the cel look a surface is lit or it is not, and at that fill whatever was not (a street in a tower's shadow, the side
        // --- of a body, every room by day) came out at about four tenths of the lit side's brightness on the screen: murk (owner: "it leaves a
        // --- lot of darks spots where you dont want them"; "both indoor and outdoor lighting is flawed"). Drawn and stylised games hold the
        // --- shade at six or seven tenths of the light, cool against it, and the form is carried by the hard edge and the lines, which a
        // --- brighter fill does not soften. Still blue, and the sun a little lower to keep the sunlit side where it was.

        public static readonly Color AmbientDayColour = new Color(0.62f, 0.74f, 0.98f);
        public const float AmbientDayEnergy = 0.8f;

        public static readonly Color AmbientNightColour = new Color(0.12f, 0.15f, 0.28f);

        /// <summary>
        /// Almost nothing (0.09 until 2026-10-09). Owner: night "should be almost pitch black at night like minecraft" -- away from a real light
        /// (a lit room, a lamp over a door) the city is near black, and the 0.09 fill read as a grey-blue wash over everything.
        /// </summary>
        public const float AmbientNightEnergy = 0.65f;   // a gamma colour: what the city gets is about its square, a faint glow

        public static readonly Color SunsetTint = new Color(1.0f, 0.4f, 0.16f);

        /// <summary>How far the sunset tint pulls the ambient fill.</summary>
        public const float SunsetAmbientWeight = 0.5f;

        /// <summary>
        /// The glow is concentrated near the horizon, so the overhead sky takes
        /// less of it than the horizon does.
        /// </summary>
        public const float SunsetTopWeight = 0.45f;

        // --- THE DAY'S BLUE. Owner, 2026-12-15: "make the sky during daytime a more pretty shade of blue it looks a bit greyish. make it
        // --- like the real world blue sky". Godot's sky (the LowSun colours below) was one middling blue from a few degrees up to the
        // --- zenith over a grey-white foot. Now it is a strong, clean blue that stays blue nearly to the
        // --- rooftops. A first version that lightened all the way down, as a real sky does, was too pale: what is seen between towers is the low
        // --- sky (owner: "did you make the sky whiter? i wanted it bluer"). A low sun keeps the old sky, whose sunsets the owner has not asked to change.

        public static readonly Color SkyHorizonDay = new Color(0.40f, 0.69f, 1.0f);
        public static readonly Color SkyHorizonNight = new Color(0.04f, 0.05f, 0.10f);

        // --- the dome itself. Godot's own day_night_cycle.gd drives all of
        // --- this every frame and the port had none of it, because the port
        // --- had no sky at all -- just a flat clear colour behind the city.

        /// <summary>
        /// Saturated overhead, pale toward the horizon. That gradient is
        /// aerial perspective: more atmosphere between you and the horizon
        /// scatters more light back, and it is what stops a sky reading as a
        /// painted backdrop.
        /// </summary>
        public static readonly Color SkyTopDay = new Color(0.04f, 0.38f, 0.95f);

        /// <summary>The sky's blue under a low sun: what the sunset's colours are laid over.</summary>
        public static readonly Color LowSunHorizon = new Color(0.64f, 0.76f, 0.91f);
        public static readonly Color LowSunTop = new Color(0.22f, 0.42f, 0.82f);

        /// <summary>The gradient's curve under a low sun (city.tscn's own sky_curve): the blue from a few degrees up.</summary>
        public const float LowSunGradientCurve = 0.09f;

        public static readonly Color SkyTopNight = new Color(0.015f, 0.02f, 0.05f);
        public static readonly Color GroundBottomDay = new Color(0.16f, 0.16f, 0.18f);
        public static readonly Color GroundBottomNight = new Color(0.015f, 0.015f, 0.03f);

        /// <summary>
        /// The dome's BRIGHTNESS, separate from its colour, and dropped hard
        /// at night. Two reasons, both Godot's own: a night sky sitting at
        /// daytime luminance survives the tonemap curve and stays visibly
        /// bright, and -- since the sky is what the world reflects -- it would
        /// go on lighting the city like an overcast afternoon at midnight.
        /// </summary>
        public const float SkyEnergyDay = 1.0f;

        /// <summary>
        /// The night dome's brightness (0.15 until 2026-10-09). Low enough that the sky is near black and, since the haze takes its colour from
        /// the sky, that the far city does not fade into a grey veil at night ("the greyish hue that appears when you distance yourself from
        /// light"). The stars and the moon's disc have their own brightness and still show.
        /// </summary>
        public const float SkyEnergyNight = 0.05f;

        // --- THE NIGHT DOME, apart from the air. Owner, 2026-12-01, with a cartoon city under a full moon and a night skyline seen from a
        // --- train: "make the sky a blue black gradient like this instead of just dark". The dome alone takes these at night: a deep blue at
        // --- the horizon going up to blue-black overhead, the gradient spread over the whole sky (DomeCurveNight), not a band at its foot.
        // --- The air (the haze, the fog, the camera's clear colour) and the fill light keep the near-black night above, so the city at night
        // --- is dark shapes with lit windows against a blue sky, and the "greyish hue" of a lit night haze (2026-10-09) stays gone. By day
        // --- the dome and the air are one, as they always were.

        /// <summary>
        /// The night dome at the horizon: a dark, saturated blue. The owner, 2026-12-01, three times: of 0.10, 0.17, 0.56 "get rid of the light
        /// blue visible at the bottom it should be dark blue all the way to the bottom and get darker maybe even to black"; of 0.03, 0.06, 0.40
        /// "i want the lightest the blue goes at night to be a bit darker, it still reads as daylight kinda", "toward the bottom its still a tad
        /// too light". The last ten degrees over the horizon go on down to the near-black night air, which the haze closes the sky's foot onto.
        /// </summary>
        public static readonly Color DomeHorizonNight = new Color(0.015f, 0.03f, 0.22f);

        /// <summary>The night dome overhead: blue-black.</summary>
        public static readonly Color DomeTopNight = new Color(0.005f, 0.010f, 0.05f);

        /// <summary>The night dome's brightness: its colours are its brightness, as the reference's flat painted sky is.</summary>
        public const float DomeEnergyNight = 1.0f;

        /// <summary>
        /// The night dome's gradient curve (the day's is <see cref="SkyGradientCurve"/>). At
        /// 0.5 the blue fades over the whole sky: a third of the way to black ten degrees up, half at thirty, nearly all at sixty.
        /// </summary>
        public const float DomeCurveNight = 0.5f;

        /// <summary>The ground half of the dome is dimmer than the sky half.</summary>
        public const float GroundEnergyRatio = 0.6f;

        /// <summary>
        /// How wide the sun's disc is, in degrees. Not the real 0.53: a disc
        /// that small is a couple of pixels and reads as a stuck highlight
        /// rather than as the sun.
        /// </summary>
        public const float SunAngularRadius = 1.0f;

        /// <summary>
        /// The moon is about the same apparent size; a touch wider only
        /// because its light is dim enough that a soft edge never gets noisy.
        /// </summary>
        public const float MoonAngularRadius = 1.5f;

        /// <summary>
        /// How high the sun stands at noon, degrees: its path leans, as it does over any city away from the equator. Straight overhead (as it
        /// was until 2026-12-11) no wall in the city is ever in the sun at midday: every facade, every street front was in shade for the
        /// middle of the day, the ground and the roofs alone lit (owner: "it leaves a lot of darks spots where you dont want them").
        /// </summary>
        public const float NoonElevationDegrees = 64.0f;

        /// <summary>How far the path of the sun and the moon leans from the upright, degrees.</summary>
        public const float ArcLeanDegrees = 90.0f - NoonElevationDegrees;

        /// <summary>The sine of the highest the sun and the moon stand.</summary>
        public static readonly float PeakElevationSine = Mathf.Cos(ArcLeanDegrees * Mathf.Deg2Rad);

        /// <summary>
        /// The LIGHT of the sun or the moon never comes from lower than this, degrees, however low the body itself stands (its disc in the sky
        /// goes on down to the horizon): a shadow reaches height / tan(elevation) along the ground, without end as that nears zero, and the
        /// light fades to nothing on its way down anyway. Until 2026-12-11 a body under 20 degrees cast NO shadow instead, to be rid of the
        /// long ones: for the first and last of every day and night its light went straight through every building, onto streets and into
        /// rooms that should have been dark (owner: "lighting passing through walls showing where it should be dark").
        /// </summary>
        public const float LowestLightDegrees = 14.0f;

        /// <summary>Toward the sun (or the moon) at <paramref name="pitchDegrees"/> of its path, in the world: where its disc is in the sky.</summary>
        public static Vector3 TowardBody(float pitchDegrees)
        {
            return -(Quaternion.Euler(0.0f, AzimuthDegrees, ArcLeanDegrees) * Quaternion.Euler(-pitchDegrees, 0.0f, 0.0f) * Vector3.forward);
        }

        /// <summary>The way its light travels: from the body, or from <see cref="LowestLightDegrees"/> up over the same horizon when it is lower.</summary>
        public static Quaternion LightRotation(float pitchDegrees)
        {
            Vector3 toward = TowardBody(pitchDegrees);
            float lowest = Mathf.Sin(LowestLightDegrees * Mathf.Deg2Rad);
            if (toward.y < lowest)
            {
                var flat = new Vector3(toward.x, 0.0f, toward.z);
                flat = flat.sqrMagnitude > 1e-8f ? flat.normalized : Vector3.forward;
                toward = flat * Mathf.Cos(LowestLightDegrees * Mathf.Deg2Rad) + Vector3.up * lowest;
            }
            return Quaternion.LookRotation(-toward, Vector3.up);
        }

        /// <summary>
        /// How far the glow around a body reaches, in degrees. Reported
        /// directly as "the sun is too big" against the original 30 --
        /// wide enough, combined with GlowCurve's own inverted exponent (see
        /// its own doc comment), to wash a good third of the sky rather than
        /// read as a sun with a soft corona around it.
        /// </summary>
        public const float GlowRadiusDegrees = 6.0f;

        /// <summary>
        /// The glow's falloff exponent is the reciprocal of this -- CONFIRMED
        /// BACKWARDS FROM ITS OWN ORIGINAL COMMENT, not just retuned: with
        /// the exponent n = 1/GlowCurve, (1 - t^n) sits close to 1 (full
        /// brightness) for MOST of t in [0,1) whenever n is large, i.e.
        /// whenever GlowCurve is SMALL, and only drops sharply right at the
        /// outer edge -- a flat plateau then a cliff, not a glow tight
        /// against the disc. The old value (0.08, n=12.5) is exactly that
        /// plateau, which combined with GlowRadiusDegrees' own old 30 is
        /// what actually washed a third of the sky the original comment said
        /// this exponent was there to prevent. 1.0 is this shader's own
        /// Range(0.001, 1) ceiling -- the largest GlowCurve, smallest
        /// exponent, and so the tightest falloff this parameterisation can
        /// reach: a straight linear fade from the disc's own edge to
        /// GlowRadiusDegrees, not the old near-flat plateau.
        /// </summary>
        public const float GlowCurve = 1.0f;

        /// <summary>The day's gradient from the horizon up: nearly half way to the zenith's blue ten degrees up, nearly all at thirty.</summary>
        public const float SkyGradientCurve = 0.2f;

        /// <summary>city.tscn's own ground_curve.</summary>
        public const float GroundGradientCurve = 0.02f;

        /// <summary>The sky at one moment. Everything a renderer needs, nothing else.</summary>
        public readonly struct State
        {
            public readonly float SunPitchDegrees;
            public readonly float MoonPitchDegrees;
            public readonly float SunElevationSine;
            public readonly float MoonElevationSine;

            /// <summary>0 at full night, 1 at full day, smoothed across dusk.</summary>
            public readonly float Daylight;

            /// <summary>1 when the sun sits on the horizon, 0 well clear of it.</summary>
            public readonly float SunsetAmount;

            public readonly Color SunColour;
            public readonly float SunIntensity;
            public readonly Color MoonColour;
            public readonly float MoonIntensity;

            /// <summary>
            /// The fill light, already multiplied by its energy -- one value a
            /// renderer can take straight. Uniform, as Godot's is: a real sky
            /// dome is not uniform, but the tuning that stops this washing the
            /// city flat was done against a uniform one.
            /// </summary>
            public readonly Color AmbientColour;

            /// <summary>
            /// Also the camera's background and the fog. They must stay equal:
            /// matching them is the whole trick that hides the streamed world's
            /// loaded-chunk edge, and letting them drift makes that boundary
            /// visible again at every dawn and dusk.
            /// </summary>
            public readonly Color HorizonColour;

            /// <summary>The dome overhead. Its horizon end is HorizonColour.</summary>
            public readonly Color SkyTopColour;

            /// <summary>The dome underneath, which is what a rooftop reflects.</summary>
            public readonly Color GroundBottomColour;

            /// <summary>
            /// The dome's own sky half: its horizon, its zenith, its brightness and its gradient curve. By day these are the air's own
            /// (<see cref="HorizonColour"/>, <see cref="SkyTopColour"/>, <see cref="SkyEnergy"/>, <see cref="SkyGradientCurve"/>); at night
            /// the dome alone is the blue-black gradient and the air stays near black.
            /// </summary>
            public readonly Color DomeHorizonColour;
            public readonly Color DomeTopColour;
            public readonly float DomeEnergy;
            public readonly float DomeCurve;

            /// <summary>The air's own gradient curve (the haze's sky): the day's, or a low sun's.</summary>
            public readonly float SkyCurve;

            public readonly float SkyEnergy;
            public readonly float GroundEnergy;

            public readonly bool SunCastsShadow;
            public readonly bool MoonCastsShadow;

            public State(float sunPitch, float moonPitch, float sunElevation, float moonElevation,
                float daylight, float sunset, Color sunColour, float sunIntensity,
                Color moonColour, float moonIntensity, Color ambient,
                Color horizon, Color skyTop, Color groundBottom,
                float skyEnergy, float groundEnergy, bool sunShadow, bool moonShadow,
                Color domeHorizon, Color domeTop, float domeEnergy, float domeCurve, float skyCurve)
            {
                SkyCurve = skyCurve;
                DomeHorizonColour = domeHorizon;
                DomeTopColour = domeTop;
                DomeEnergy = domeEnergy;
                DomeCurve = domeCurve;
                SkyTopColour = skyTop;
                GroundBottomColour = groundBottom;
                SkyEnergy = skyEnergy;
                GroundEnergy = groundEnergy;
                SunPitchDegrees = sunPitch;
                MoonPitchDegrees = moonPitch;
                SunElevationSine = sunElevation;
                MoonElevationSine = moonElevation;
                Daylight = daylight;
                SunsetAmount = sunset;
                SunColour = sunColour;
                SunIntensity = sunIntensity;
                MoonColour = moonColour;
                MoonIntensity = moonIntensity;
                AmbientColour = ambient;
                HorizonColour = horizon;
                SunCastsShadow = sunShadow;
                MoonCastsShadow = moonShadow;
            }

            public bool IsDaytime => SunElevationSine > 0.0f;
        }

        /// <summary>
        /// The sky at <paramref name="seconds"/> into the cycle. Wraps, so any
        /// value is valid including negative ones.
        /// </summary>
        public static State At(float seconds)
        {
            float time = Mathf.Repeat(seconds, CycleSeconds);

            float sunPitch = SunPitchDegrees(time);
            float moonPitch = sunPitch - 180.0f;

            // The sine of a body's elevation, given a rotation whose x is the
            // pitch about this axis, works out to -sin(pitch). Godot's version
            // checked this numerically against eight angles round the circle
            // rather than assuming it, and the same identity holds here.
            // (Times the lean of the path: TowardBody.)
            float sunElevation = -Mathf.Sin(sunPitch * Mathf.Deg2Rad) * PeakElevationSine;
            float moonElevation = -Mathf.Sin(moonPitch * Mathf.Deg2Rad) * PeakElevationSine;

            float sunIntensity = SunIntensityNoon *
                Mathf.Pow(Mathf.Clamp01(sunElevation / PeakElevationSine), ElevationFalloffExponent);
            float moonIntensity = MoonIntensityPeak *
                Mathf.Pow(Mathf.Clamp01(moonElevation / PeakElevationSine), ElevationFalloffExponent);

            // Smoothed across a band straddling the horizon, so dusk shifts
            // gradually instead of the whole world's ambient snapping the
            // instant the sun's own intensity reaches zero.
            float daylight = Smoothstep(-0.15f, 0.15f, sunElevation);
            float sunset = 1.0f - Smoothstep(0.0f, SunsetHalfWidth, Mathf.Abs(sunElevation));

            Color sunColour = Color.Lerp(SunColour, SunsetSunColour, sunset);

            Color ambient = Color.Lerp(AmbientNightColour, AmbientDayColour, daylight);
            ambient = Color.Lerp(ambient, SunsetTint, sunset * SunsetAmbientWeight);
            ambient = Dim(ambient, Mathf.Lerp(AmbientNightEnergy, AmbientDayEnergy, daylight));

            Color horizonDay = Color.Lerp(SkyHorizonDay, LowSunHorizon, sunset);
            Color topDay = Color.Lerp(SkyTopDay, LowSunTop, sunset);
            float curveDay = Mathf.Lerp(SkyGradientCurve, LowSunGradientCurve, sunset);

            Color horizon = Color.Lerp(SkyHorizonNight, horizonDay, daylight);
            horizon = Color.Lerp(horizon, SunsetTint, sunset);

            // The zenith takes LESS of the sunset than the horizon does, by the
            // same weight the ambient uses. A real sunset is a band low in the
            // sky; tinting the whole dome evenly reads as a colour filter over
            // the world rather than as a sun going down.
            Color skyTop = Color.Lerp(SkyTopNight, topDay, daylight);
            skyTop = Color.Lerp(skyTop, SunsetTint, sunset * SunsetTopWeight);

            Color groundBottom = Color.Lerp(GroundBottomNight, GroundBottomDay, daylight);
            groundBottom = Color.Lerp(groundBottom, SunsetTint, sunset * SunsetTopWeight);

            float skyEnergy = Mathf.Lerp(SkyEnergyNight, SkyEnergyDay, daylight);
            float groundEnergy =
                Mathf.Lerp(SkyEnergyNight, SkyEnergyDay * GroundEnergyRatio, daylight);

            // The dome's own sky: the night's blue-black gradient through dusk into the day's, the sunset's band over both.
            Color domeHorizon = Color.Lerp(DomeHorizonNight, horizonDay, daylight);
            domeHorizon = Color.Lerp(domeHorizon, SunsetTint, sunset);
            Color domeTop = Color.Lerp(DomeTopNight, topDay, daylight);
            domeTop = Color.Lerp(domeTop, SunsetTint, sunset * SunsetTopWeight);
            float domeEnergy = Mathf.Lerp(DomeEnergyNight, SkyEnergyDay, daylight);
            float domeCurve = Mathf.Lerp(DomeCurveNight, curveDay, daylight);

            // ONLY THE BODY ACTUALLY ABOVE THE HORIZON CASTS. A light at zero
            // intensity still runs its shadow pass, so leaving both enabled
            // renders two overlapping shadow directions blended together
            // wherever both are even slightly up. That was a real bug in the
            // Godot build, reported as "there should just be one shadow".
            return new State(sunPitch, moonPitch, sunElevation, moonElevation,
                daylight, sunset, sunColour, sunIntensity, MoonColour, moonIntensity,
                ambient, horizon, skyTop, groundBottom, skyEnergy, groundEnergy,
                sunElevation > 0.0f, moonElevation > 0.0f,
                domeHorizon, domeTop, domeEnergy, domeCurve, curveDay);
        }

        /// <summary>How much of its luminance a fully overcast sky keeps: a storm's cloud deck is a dark lid, not a bright one.</summary>
        public const float OvercastBrightness = 0.6f;

        /// <summary>The blue-grey of a storm cloud deck, as multipliers on the sky's own grey.</summary>
        public static readonly Color OvercastTint = new Color(0.96f, 1.0f, 1.08f);

        /// <summary>What a lightning flash turns the whole sky toward: a cold near-white.</summary>
        public static readonly Color LightningSkyColour = new Color(0.86f, 0.91f, 1.0f);

        /// <summary>How far a full-strength flash drags the sky toward <see cref="LightningSkyColour"/>.</summary>
        public const float LightningSkyWeight = 0.7f;

        /// <summary>
        /// A sky colour under weather. <paramref name="overcast"/> (0..1) drains
        /// its colour and brightness toward a dark blue-grey -- the clear blue,
        /// the orange of a sunset and the black-blue of a night all go to the
        /// same cloud lid, which is what cloud cover does. <paramref name="flash"/>
        /// (0..1) then throws it toward near-white for a lightning strike.
        /// Both 0 returns the colour untouched, so clear weather is exactly
        /// what SkyCycle computed.
        /// </summary>
        public static Color Weathered(Color colour, float overcast, float flash)
        {
            overcast = Mathf.Clamp01(overcast);
            flash = Mathf.Clamp01(flash);
            if (overcast <= 0.0f && flash <= 0.0f)
            {
                return colour;
            }

            float grey = colour.grayscale * OvercastBrightness;
            var cloud = new Color(grey * OvercastTint.r, grey * OvercastTint.g, grey * OvercastTint.b, colour.a);
            Color result = Color.Lerp(colour, cloud, overcast);
            return Color.Lerp(result, LightningSkyColour, flash * LightningSkyWeight);
        }

        /// <summary>
        /// The sun's pitch. Day and night are different LENGTHS but each is
        /// still half a turn, so the sun crosses the sky slower than it crosses
        /// back under it.
        /// </summary>
        public static float SunPitchDegrees(float time)
        {
            time = Mathf.Repeat(time, CycleSeconds);
            if (time < DaySeconds)
            {
                return -180.0f * (time / DaySeconds);
            }
            return -180.0f - 180.0f * ((time - DaySeconds) / NightSeconds);
        }

        /// <summary>
        /// A colour turned down by an energy multiplier, IN LINEAR SPACE.
        ///
        /// This is not fussiness. Brightness is a property of light, and light
        /// adds and scales linearly; an sRGB triple is a storage encoding with
        /// a curve baked into it, and multiplying that curve by 0.3 is not the
        /// same thing as letting through 30% of the light. Godot scales the
        /// linearised colour, so doing it the other way here landed the fill
        /// about three times too dark -- the first render of this pass came
        /// back with every shadowed facade crushed to near-black silhouette,
        /// and this was why.
        /// </summary>
        public static Color Dim(Color colour, float energy)
        {
            Color scaled = colour.linear * energy;
            scaled.a = 1.0f;
            return scaled.gamma;
        }

        /// <summary>
        /// Hermite smoothstep. Written out rather than using Mathf.SmoothStep,
        /// which clamps differently at its edges and would shift where dusk
        /// starts by a couple of minutes.
        /// </summary>
        private static float Smoothstep(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3.0f - 2.0f * t);
        }
    }
}
