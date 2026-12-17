using System;

namespace CityX.UI
{
    /// <summary>
    /// A row of a settings page (<see cref="SteppedSettingsPanel"/>): a name, the choices it steps through with its arrows, and what it does in a
    /// line for the player. Pure, so a test can step every row without a screen.
    /// </summary>
    public sealed class MenuRow<TOptions>
    {
        public readonly string Name;
        public readonly string[] Choices;

        /// <summary>How many of <see cref="Choices"/> the arrows step through (the graphics preset's CUSTOM is shown, never picked).</summary>
        public readonly int Steps;

        public readonly string Description;
        private readonly Func<TOptions, int> _get;
        private readonly Action<TOptions, int> _set;

        public MenuRow(string name, string[] choices, string description, Func<TOptions, int> get, Action<TOptions, int> set, int steps = 0)
        {
            Name = name;
            Choices = choices;
            Steps = steps > 0 ? steps : choices.Length;
            Description = description;
            _get = get;
            _set = set;
        }

        public int Get(TOptions options) => _get(options);

        public void Set(TOptions options, int choice) => _set(options, choice);

        /// <summary>What the row shows for <paramref name="options"/>.</summary>
        public string ValueOf(TOptions options)
        {
            int at = _get(options);
            return at >= 0 && at < Choices.Length ? Choices[at] : "?";
        }
    }
}
