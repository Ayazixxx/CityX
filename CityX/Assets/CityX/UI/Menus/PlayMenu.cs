using System;
using CityX.Core;

namespace CityX.UI
{
    /// <summary>The rows of the settings' CONTROLS AND SOUND page (docs/PLAY_SETTINGS.md), shown by <see cref="PlaySettingsPanel"/>.</summary>
    public static class PlayMenu
    {
        public static readonly MenuRow<PlayOptions>[] Rows =
        {
            Percent("MOUSE SENSITIVITY", PlayOptions.SensitivityChoices, "How far the view turns as the mouse moves.",
                options => options.MouseSensitivity, (options, value) => options.MouseSensitivity = value),
            Percent("STICK SENSITIVITY", PlayOptions.SensitivityChoices, "How fast a controller's right stick turns the view.",
                options => options.StickSensitivity, (options, value) => options.StickSensitivity = value),
            new MenuRow<PlayOptions>("INVERT LOOK", new[] { "OFF", "ON" }, "Push up to look down, pull down to look up.",
                options => options.InvertLook ? 1 : 0, (options, choice) => options.InvertLook = choice == 1),
            Percent("EFFECTS VOLUME", PlayOptions.PartChoices, "Footsteps, guns, rain, the city: everything but music and voices.",
                options => options.EffectsVolume, (options, value) => options.EffectsVolume = value),
            Percent("VOICE VOLUME", PlayOptions.PartChoices, "How loud other players talking are.",
                options => options.VoiceVolume, (options, value) => options.VoiceVolume = value),
            Percent("CAMERA SHAKE", PlayOptions.PartChoices, "How much hits and explosions shake the picture.",
                options => options.CameraShake, (options, value) => options.CameraShake = value),
        };

        /// <summary>The row's choice one step along (<paramref name="direction"/> 1 or -1). Not round at the ends: a step past the loudest is not silence.</summary>
        public static void Step(PlayOptions options, int row, int direction)
        {
            MenuRow<PlayOptions> stepped = Rows[row];
            int wanted = stepped.Get(options) + direction;
            if (stepped.Steps == 2)
            {
                wanted = (wanted + 2) % 2;   // on or off: either arrow changes it
            }
            stepped.Set(options, Math.Min(Math.Max(wanted, 0), stepped.Steps - 1));
        }

        private static MenuRow<PlayOptions> Percent(string name, int[] choices, string description, Func<PlayOptions, int> get, Action<PlayOptions, int> set)
        {
            return new MenuRow<PlayOptions>(name, Array.ConvertAll(choices, choice => choice == 0 ? "OFF" : choice + "%"), description,
                options => Array.IndexOf(choices, get(options)), (options, choice) => set(options, choices[choice]));
        }
    }
}
