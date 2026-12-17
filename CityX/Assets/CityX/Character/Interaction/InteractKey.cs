using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// E as Skyrim reads it (owner, 2026-10-21: "make it so holding E on objects carrys them while tapping E key equips it"): a TAP (let go
    /// within <see cref="HoldSeconds"/>) takes the item, a HOLD lifts it (GrabCarry). An item's pickup therefore waits for the key to come back
    /// up, where it used to act on the press, which would have taken every item the player meant to lift.
    ///
    /// The press is timed once per frame for everything that asks (every pickup and GrabCarry), off the keyboard.
    ///
    /// NOT WHILE TYPING (bug hunt, 2026-11-06): an E typed into the chat or the console picked up whatever lay near. While a text box has
    /// the keyboard (<see cref="IsTyping"/>, told by the UI, which knows its text boxes) E is no press at all. Not "while the body's input is
    /// held": the inspect card holds it and takes the item with its own E.
    /// </summary>
    public static class InteractKey
    {
        /// <summary>How long E must be held before it is a hold, not a tap.</summary>
        public const float HoldSeconds = 0.3f;

        private static readonly InteractPress Press = new InteractPress();
        private static int _readFrame = -1;

        /// <summary>Whether a text box has the keyboard now (set by the UI: TypingFocus). Null: never.</summary>
        public static System.Func<bool> IsTyping;

        /// <summary>A text box has the keyboard: E types a letter.</summary>
        public static bool Typing => IsTyping != null && IsTyping();

        /// <summary>E was let go this frame after a press shorter than <see cref="HoldSeconds"/>.</summary>
        public static bool Tapped
        {
            get
            {
                Read();
                return Press.Tapped;
            }
        }

        /// <summary>E has just been held for <see cref="HoldSeconds"/> (true on that one frame).</summary>
        public static bool HoldBegan
        {
            get
            {
                Read();
                return Press.HoldBegan;
            }
        }

        /// <summary>
        /// E went down this frame and it is the world's: for what acts on the press itself (a car, a radio, a book). Not while typing, under a
        /// menu or on the press that closed one, nor in a conversation, whose E ends it.
        /// </summary>
        public static bool Pressed => GameControls.Now.Interact.Pressed && !Typing && !IsTaken && PlayerInputReader.NoMenuReadsThisPress
            && !Conversation.HasTheKeys;

        /// <summary>E is down.</summary>
        public static bool IsDown
        {
            get
            {
                Read();
                return Press.IsDown;
            }
        }

        private static Object _takenBy;
        private static int _givenBackOnFrame = -1;
        private static bool _stillDown;

        /// <summary>Something that shows on screen uses E itself just now (furniture being put down): nothing in the world answers it.</summary>
        public static bool IsTaken => _takenBy != null || _givenBackOnFrame == Time.frameCount;

        public static void TakeFor(Object who)
        {
            _takenBy = who;
        }

        public static void GiveBack(Object who)
        {
            if (_takenBy == who && who != null)
            {
                _takenBy = null;
                _givenBackOnFrame = Time.frameCount;
                _stillDown = true;
            }
        }

        private static void Read()
        {
            if (_readFrame == Time.frameCount)
            {
                return;
            }
            if (_readFrame != Time.frameCount - 1)
            {
                Press.Reset();   // unread for a while (nothing near to use E on): a press then is a new one
            }
            _readFrame = Time.frameCount;
            if (Typing || IsTaken)
            {
                Press.Reset();   // not a let-go either: an E held into the chat must not tap on the way
                return;
            }
            ControlState key = GameControls.Now.Interact;
            _stillDown &= key.Held && !key.Pressed;   // (a press of now: it has come up since, when nothing may have been reading it)
            if (_stillDown)
            {
                Press.Reset();   // the press that put the furniture down: held on, it would take it up again
                return;
            }
            Press.Step(key.Held, Time.deltaTime);   // E, or a controller's X
        }
    }

    /// <summary>The tap/hold split of one key, stepped with whether it is down and the time since the last step. Plain, so a test can drive it.</summary>
    public sealed class InteractPress
    {
        private float _heldFor;

        public bool IsDown { get; private set; }

        /// <summary>The key came up this step, held for less than <see cref="InteractKey.HoldSeconds"/>.</summary>
        public bool Tapped { get; private set; }

        /// <summary>The key reached <see cref="InteractKey.HoldSeconds"/> held this step.</summary>
        public bool HoldBegan { get; private set; }

        /// <summary>Forgets the press under way: the key counts as up.</summary>
        public void Reset()
        {
            IsDown = false;
            Tapped = false;
            HoldBegan = false;
            _heldFor = 0.0f;
        }

        public void Step(bool down, float deltaTime)
        {
            Tapped = false;
            HoldBegan = false;
            if (down)
            {
                float before = IsDown ? _heldFor : 0.0f;
                _heldFor = IsDown ? _heldFor + deltaTime : 0.0f;
                HoldBegan = IsDown && before < InteractKey.HoldSeconds && _heldFor >= InteractKey.HoldSeconds;
            }
            else if (IsDown)
            {
                Tapped = _heldFor < InteractKey.HoldSeconds;
                _heldFor = 0.0f;
            }
            IsDown = down;
        }
    }
}
