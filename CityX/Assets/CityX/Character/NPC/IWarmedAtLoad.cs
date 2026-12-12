namespace CityX.Character
{
    /// <summary>
    /// A mind whose every-frame code can be run once by hand on a body made and thrown away as the city loads, so that it is compiled
    /// there and not in the first frame a real one lives (MobSpawner.WarmTheHobos; the hobos' is SwordsmanBrain).
    /// </summary>
    public interface IWarmedAtLoad
    {
        void ThinkOnce();
    }
}
