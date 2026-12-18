using CityX.Character;
using CityX.Core;
using UnityEngine;

namespace CityX.Wearables
{
    /// <summary>
    /// Trousers and shoes on a body that has no legs (a Phantom's tail of wisps: SpeciesTraits.HasLegs) are worn and not drawn. This watches the
    /// body they are on: should it become another species while they are worn (another player's copy is told what it is and what it wears in no
    /// fixed order), they dress it again.
    /// </summary>
    internal sealed class LegWear
    {
        private readonly System.Action _dressAgain;
        private SkinnedMeshRenderer _skin;

        public LegWear(System.Action dressAgain)
        {
            _dressAgain = dressAgain;
        }

        /// <summary>Worn on <paramref name="body"/> from now on. Returns whether it has legs to draw them on.</summary>
        public bool PutOn(GameObject body)
        {
            TakenOff();
            _skin = BodySurface.Skin(body.transform);
            SpeciesBody.Became += BodyBecame;
            return SpeciesTraits.HasLegs(SpeciesBody.Of(body));
        }

        public void TakenOff()
        {
            SpeciesBody.Became -= BodyBecame;
            _skin = null;
        }

        private void BodyBecame(GameObject body)
        {
            if (_skin != null && BodySurface.Skin(body.transform) == _skin)
            {
                _dressAgain();
            }
        }
    }
}
