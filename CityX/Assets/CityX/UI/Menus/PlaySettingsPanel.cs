using CityX.Core;

namespace CityX.UI
{
    /// <summary>The settings' CONTROLS AND SOUND page (docs/PLAY_SETTINGS.md): <see cref="PlayMenu"/>'s rows, put into force at once and saved.</summary>
    public sealed class PlaySettingsPanel : SteppedSettingsPanel
    {
        private PlayOptions _options = new PlayOptions();

        protected override int RowCount => PlayMenu.Rows.Length;

        protected override void Read() => _options = GameSettings.Load().Play;

        protected override void StepRow(int row, int direction)
        {
            PlayMenu.Step(_options, row, direction);
            GameSettingsData data = GameSettings.Load();
            data.Play = _options;
            data.UsePlay();
            GameSettings.Save(data);
        }

        protected override string ValueOf(int row) => PlayMenu.Rows[row].ValueOf(_options);

        protected override string DescriptionOf(int row) => PlayMenu.Rows[row].Description;
    }
}
