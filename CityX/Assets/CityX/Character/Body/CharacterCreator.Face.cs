using CityX.Core;

namespace CityX.Character
{
    /// <summary>
    /// The premade parts of the face on the body being made; where the eyes are is in CharacterCreator.Eyes, their pupils in .Pupils (owner,
    /// 2026-12-15: "you could equip no eyes, mouth etc no facial features and just use the war paint feature"). What is drawn goes on under them:
    /// the brush knows the round head, which every mouth at rest is.
    /// </summary>
    public sealed partial class CharacterCreator
    {
        private FaceLook _face = FaceLook.None;

        /// <summary>The face as the body has it: a part its species cannot have is not worn, though it comes back with one that can.</summary>
        public FaceLook Face => _face.On(Species);

        public void SetFace(FaceLook face)
        {
            _face = face;
            _pupil.Take(face.DrawnPupil);
            ShowThePupil(finished: false);
            WearTheFace();
        }

        /// <summary>Gives the body one of Core.Mouths, which opens and shuts once to show that it does.</summary>
        public void SetMouth(string mouth)
        {
            _face.Mouth = mouth;
            WearTheFace();
            FaceMouth worn = FaceMouth.On(gameObject);
            if (worn != null)
            {
                worn.Do(MouthMotion.Shown);
            }
        }

        private void WearTheFace()
        {
            FaceParts.Wear(gameObject, _face, OwnEyes());
        }
    }
}
