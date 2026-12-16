using CityX.Character;
using UnityEngine;

namespace CityX.Weapons
{
    /// <summary>
    /// A DRINK POURED INTO THE MOUTH (docs/PHIZZ_CAN.md; owner, 2026-12-16: "he puts the drink up to wherever the mouth is on the face", "make the mouth
    /// open up and have the liquid pour into it"): what <see cref="Drinker"/> has the face and the arm do beside its clip. The drink's lip goes over this
    /// face's own mouth (PlayerLocomotion.BringToMouth), the mouth opens for it if it is not open already, and what is in the drink falls in, in its own
    /// colour. The same on another player's copy, which knows its face and its drink.
    /// </summary>
    public sealed class DrinkPour
    {
        /// <summary>The arm goes to this face's mouth as the clip raises the drink, and back to the clip as it is lowered, seconds into the drink.</summary>
        private const float ReachFrom = 0.95f, ReachDone = 2.83f;

        private const float MouthOpensAt = 1.05f;

        /// <summary>From the lip of the drink to the inside of the mouth, seconds: a little less than it would take let fall, so it leaves the lip already falling.</summary>
        public const float FallSeconds = 0.15f;

        /// <summary>Where it falls out of sight: behind the lips, this share of the way out from the middle of the head.</summary>
        private const float BehindTheLips = 0.85f;

        private HeldDrink _drink;
        private PlayerLocomotion _body;
        private FaceMouth _face;
        private Transform _head;
        private Vector3 _mouth;

        public void Begin(GameObject body, PlayerLocomotion locomotion, HeldDrink drink)
        {
            End();
            MeshRenderer head = BodySurface.Head(body.transform);
            if (head == null)
            {
                return;
            }
            (_drink, _body, _face, _head, _mouth) = (drink, locomotion, FaceMouth.On(body), head.transform, FaceMouth.OpeningOn(body));
        }

        /// <summary>What it asks of the body this frame, <paramref name="seconds"/> into the drink.</summary>
        public void Step(float seconds)
        {
            if (_drink == null)
            {
                return;
            }
            float reach = Mathf.Min(Mathf.InverseLerp(ReachFrom, Drinker.HealFromSeconds, seconds), 1.0f - Mathf.InverseLerp(Drinker.DrunkBySeconds, ReachDone, seconds));
            if (reach > 0.0f && _body != null)
            {
                _body.BringToMouth(_drink.transform, _drink.Lip, _drink.ClipLip, _head, _mouth, Mathf.SmoothStep(0.0f, 1.0f, reach));
            }
            if (_face != null)
            {
                _face.Drinks = seconds >= MouthOpensAt && seconds < Drinker.DrunkBySeconds + FallSeconds;
            }
        }

        /// <summary>The liquid as it falls this moment, once the body is posed.</summary>
        public void Draw(float seconds)
        {
            if (_drink == null)
            {
                return;
            }
            float first = Mathf.Max(0.0f, seconds - Drinker.DrunkBySeconds) / FallSeconds, last = Mathf.Min(1.0f, (seconds - Drinker.HealFromSeconds) / FallSeconds);
            if (last > first)
            {
                _drink.Stream.Show(_drink.transform.TransformPoint(_drink.PoursFrom), _head.TransformPoint(_mouth * BehindTheLips), FallSeconds, first, last);
            }
            else
            {
                _drink.Stream.Hide();
            }
        }

        /// <summary>The drink is done, or taken away in the middle of it.</summary>
        public void End()
        {
            if (_drink != null)
            {
                _drink.Stream.Hide();
            }
            if (_face != null)
            {
                _face.Drinks = false;
            }
            (_drink, _face) = (null, null);
        }
    }
}
