using System.Collections.Generic;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A MENU HAS THE KEYS (chat, the inventory, the map, the console, an item's card...): it holds the reader instead of switching it off.
    /// Switched off, the reader stopped ticking the body too (it is the only thing that does), so a menu opened in mid-air hung the body
    /// there until it closed; two menus open at once did not know of each other, and closing one gave the keys back under the other; and
    /// a body whose reader was off counted as nobody's, so enemies stopped coming for a player reading their inventory.
    /// Held, the body goes on falling, landing and getting its breath back with no keys read, and every holder must let go before the
    /// keys are the player's again.
    /// </summary>
    public sealed partial class PlayerInputReader
    {
        private readonly HashSet<Object> _holders = new HashSet<Object>();

        /// <summary>How many bodies some menu holds the keys of.</summary>
        private static int _held;

        /// <summary>A menu has the keys of some body here: an Escape now belongs to it, not to the pause menu.</summary>
        public static bool AnyHeld => _held > 0;

        /// <summary>
        /// The frame the last menu gave some body its keys back. The Escape that closed it is not also a pause: the page and the pause menu
        /// read the same press in the same frame, in either order (PauseMenuView).
        /// </summary>
        public static int KeysGivenBackOnFrame { get; private set; } = -1;

        /// <summary>
        /// No menu has the keys, and none gave them back this frame: a key that opens a screen of its own (the chat's Enter, the map's M, the
        /// pause menu's Escape) is that screen's, and not a press the open page reads or the one that closed it.
        /// </summary>
        public static bool NoMenuReadsThisPress => !AnyHeld && KeysGivenBackOnFrame != Time.frameCount;

        /// <summary>Some menu has the keys of this body (one destroyed while open no longer counts).</summary>
        public bool IsHeld
        {
            get
            {
                if (_holders.Count > 0 && _holders.RemoveWhere(holder => holder == null) > 0 && _holders.Count == 0)
                {
                    _held--;
                    KeysGivenBackOnFrame = Time.frameCount;
                }
                return _holders.Count > 0;
            }
        }

        /// <summary>Frozen solid (Chill, docs/FROST.md), a player can do no more than a frozen enemy, whose mind the freeze stops.</summary>
        private bool IsFrozen => _locomotion != null && _locomotion.FrozenSolid;

        /// <summary>No key reaches the body: a menu has them, or it is frozen.</summary>
        private bool KeysAreTaken => IsHeld || IsFrozen;

        /// <summary>The keys move this body: it is driven from this machine, no menu has them and it is not frozen.</summary>
        public bool TakesKeys => enabled && !KeysAreTaken;

        /// <summary>
        /// The keys are the player's, and no menu gave them back this frame: the press that closed a menu (E on a talk, Escape) does not also
        /// open something in the world.
        /// </summary>
        public bool TakesNewPresses => TakesKeys && KeysGivenBackOnFrame != Time.frameCount;

        /// <summary><paramref name="holder"/> (a menu, opening) has the keys until it lets go; the body goes on with none.</summary>
        public void Hold(Object holder)
        {
            if (holder != null && _holders.Add(holder) && _holders.Count == 1)
            {
                _held++;
            }
        }

        /// <summary><paramref name="holder"/> (closing) gives the keys back; they are the player's once nothing else holds them.</summary>
        public void Release(Object holder)
        {
            if (holder != null && _holders.Remove(holder) && _holders.Count == 0)
            {
                _held--;
                KeysGivenBackOnFrame = Time.frameCount;
                GameControls.AScreenHasClosed();
            }
        }

        /// <summary>A body gone with a menu still holding it holds nothing any more.</summary>
        private void LetGoOfEveryHolder()
        {
            if (_holders.Count > 0)
            {
                _holders.Clear();
                _held--;
            }
        }

        /// <summary>
        /// The frame of a held body: no key is read, what a held click was doing is let go of, and the body goes on with no movement asked
        /// of it: it falls and lands, hovers on its jetpack or wings, glides on under its canopy. On a wall, a ladder or a rope it stays as
        /// it is until the menu closes: ticked with no keys there, it would let go.
        /// </summary>
        private void TickHeld(float deltaTime)
        {
            _audio?.SilenceFootsteps();
            LetGoOfTheTrigger(deltaTime);
            if ((_climbing != null && _climbing.IsClimbing) || (_wallStick != null && _wallStick.IsSticking) || (_ladder != null && _ladder.IsOn)
                || (_grappleSwing != null && _grappleSwing.IsActive))
            {
                return;
            }
            _vitals?.TickStamina(false, deltaTime);
            EquippedFlightGear?.Tick(new FlightInput { Airborne = !_locomotion.IsGrounded }, deltaTime);
            EquippedParachute?.Tick(false, Vector2.zero, deltaTime);
            bool flying = EquippedFlightGear != null && EquippedFlightGear.IsFlying;
            _locomotion.Tick(new LocomotionInput
            {
                YawDegrees = transform.eulerAngles.y,
                JetpackThrusting = flying,
                FlightSpeed = flying ? EquippedFlightGear.HorizontalSpeed : 0.0f,
                FlightAcceleration = flying ? EquippedFlightGear.HorizontalAcceleration : 0.0f,
            }, deltaTime);
            TickTheFall();
        }
    }
}
