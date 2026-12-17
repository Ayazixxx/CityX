using System;
using CityX.Core;

namespace CityX.UI
{
    /// <summary>
    /// The graphics page's rows (docs/GRAPHICS_SETTINGS.md): each a name, the choices it steps through with its arrows, and what it does and costs
    /// in a line for the player. Pure, so a test can step every row without a screen; <see cref="GraphicsSettingsPanel"/> shows them.
    /// </summary>
    public static class GraphicsMenu
    {
        public const int PresetRow = 0;

        public static readonly MenuRow<GraphicsOptions>[] Rows =
        {
            new MenuRow<GraphicsOptions>("QUALITY PRESET", new[] { "LOW", "MEDIUM", "HIGH", "CUSTOM" },
                "Sets every option below at once (not the resolution scale). HIGH is the game as it was made; LOW runs fastest.",
                options => (int)options.Preset, (options, choice) => options.Use((GraphicsPreset)choice), steps: 3),
            new MenuRow<GraphicsOptions>("RESOLUTION SCALE", new[] { "100%", "85%", "70%", "50%" },
                "Draws fewer pixels and stretches them to fill the screen, sharpened. The biggest saving on a slow graphics card; " +
                "the picture gets softer.",
                options => Array.IndexOf(GraphicsOptions.ResolutionScaleChoices, options.ResolutionScale),
                (options, choice) => options.ResolutionScale = GraphicsOptions.ResolutionScaleChoices[choice]),
            new MenuRow<GraphicsOptions>("SHADOWS", new[] { "LOW", "MEDIUM", "HIGH" },
                "How sharp the sun's shadows are, near and far. Cost: small to medium.",
                options => (int)options.Shadows, (options, choice) => options.Shadows = (ShadowDetail)choice),
            new MenuRow<GraphicsOptions>("ANTI-ALIASING", new[] { "OFF", "2X", "4X" },
                "Smooths the jagged edges of buildings and lines. Cost: medium.",
                options => Array.IndexOf(GraphicsOptions.AntiAliasingChoices, options.AntiAliasing),
                (options, choice) => options.AntiAliasing = GraphicsOptions.AntiAliasingChoices[choice]),
            new MenuRow<GraphicsOptions>("AMBIENT OCCLUSION", OffOn,
                "Darkens corners, creases and where things meet the ground. Cost: medium.",
                options => options.AmbientOcclusion ? 1 : 0, (options, choice) => options.AmbientOcclusion = choice == 1),
            new MenuRow<GraphicsOptions>("LIGHT SHAFTS", OffOn,
                "Sunbeams through the haze between the towers, by day. Cost: medium.",
                options => options.LightShafts ? 1 : 0, (options, choice) => options.LightShafts = choice == 1),
            new MenuRow<GraphicsOptions>("REFLECTIONS", OffOn,
                "The city mirrored in wet streets. Costs nothing until it rains, then a little.",
                options => options.Reflections ? 1 : 0, (options, choice) => options.Reflections = choice == 1),
        };

        private static string[] OffOn => new[] { "OFF", "ON" };

        /// <summary>The row's choice one step along (wrapping round, like the other settings' arrows).</summary>
        public static void Step(GraphicsOptions options, int row, int direction)
        {
            MenuRow<GraphicsOptions> stepped = Rows[row];
            int at = stepped.Get(options);
            int count = stepped.Steps;
            stepped.Set(options, ((at + direction) % count + count) % count);
        }
    }
}
