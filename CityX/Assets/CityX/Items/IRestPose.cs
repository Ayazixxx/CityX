namespace CityX.Items
{
    /// <summary>
    /// An item whose model is posed by its own script, for when the script is switched off (InertModel: lying where it was dropped): it
    /// is asked once to stand as it rests. Wings fold; left as they were modelled, a dropped pair lay open, five metres across the street.
    /// </summary>
    public interface IRestPose
    {
        void PoseAtRest();
    }
}
