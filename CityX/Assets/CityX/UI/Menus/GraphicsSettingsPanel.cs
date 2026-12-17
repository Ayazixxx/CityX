using CityX.Core;
using CityX.View;

namespace CityX.UI
{
    /// <summary>The settings' graphics page (docs/GRAPHICS_SETTINGS.md): <see cref="GraphicsMenu"/>'s rows, put into force by <see cref="GraphicsQuality"/> and saved.</summary>
    public sealed class GraphicsSettingsPanel : SteppedSettingsPanel
    {
        private GraphicsOptions _options = new GraphicsOptions();

        protected override int RowCount => GraphicsMenu.Rows.Length;

        protected override void Read() => _options = GameSettings.Load().Graphics;

        protected override void StepRow(int row, int direction)
        {
            GraphicsMenu.Step(_options, row, direction);
            GraphicsQuality.Apply(_options);
            GameSettingsData data = GameSettings.Load();
            data.Graphics = _options.Clean();
            GameSettings.Save(data);
        }

        protected override string ValueOf(int row) => GraphicsMenu.Rows[row].ValueOf(_options);

        protected override string DescriptionOf(int row) => GraphicsMenu.Rows[row].Description;
    }
}
