using System;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The vault that is the body's own move (<see cref="VaultClip"/>): this picks the clip for what is being vaulted, carries the body
    /// over at a steady pace, plays the clip on it fitted to the obstacle, holds the hands or the foot the clip puts on the top on the
    /// real one, and lets the clip's last strides fade into the run once the body has landed and the run has it again. Past a long drop
    /// the vault ends in the air beyond the obstacle, and the body falls the rest as it falls from anything.
    ///
    /// OTHER PLAYERS (<see cref="IReplicatedAbility"/>, "vault"): where the body goes comes with its transform, as ever. The move does not:
    /// the owner says once, as it begins, which clip and which side, where on the top its hands or its foot come down, and how long the
    /// vault takes before and after the top; the copy plays the same clip from that, its hands on the same spots.
    /// </summary>
    public sealed partial class PlayerVaulting : IReplicatedAbility
    {
        public const string Id = "vault";

        /// <summary>The clip comes in over this long, from whatever stride the run was in.</summary>
        public const float ClipBlendInSeconds = 0.07f;

        /// <summary>A hand comes down on the middle of the top, or this far in from its near edge if the top is thicker, metres.</summary>
        public const float HandInFromTheEdge = 0.18f;

        /// <summary>A hand with no top under it where the clip would put it (a post, a narrow sill) comes down this far to its side of the body's line instead, metres.</summary>
        public const float HandOnANarrowTop = 0.1f;

        private const int ClipBegan = 1;

        // What other players are told in the event's count: the clip (its place in VaultClip.All), the side, whether it ends in the air.
        private const int ClipBits = 0x7, RightSideBit = 0x8, InTheAirBit = 0x10;

        public string AbilityId => Id;

        public event Action<AbilityEvent> Fired;

        /// <summary>This vault is a clip's (the body's own move), not the path-only one.</summary>
        public bool PlaysTheClip { get; private set; }

        /// <summary>A clip is on the body: through the vault and its last strides after the landing; on a copy, as its owner said.</summary>
        public bool ClipIsOn { get; private set; }

        /// <summary>Which move (meaningless unless <see cref="ClipIsOn"/>).</summary>
        public VaultClip Clip => _timing.Clip;

        /// <summary>Where the clip is, seconds into it (meaningless unless <see cref="ClipIsOn"/>).</summary>
        public float ClipSeconds => _timing.ClipSeconds(_clipElapsed);

        /// <summary>The clip's side: the hand it goes over on (of two, the one that stays), the foot it steps up with, the leg that leads.</summary>
        public bool ClipSideIsLeft { get; private set; }

        /// <summary>Where that hand's wrist, or that foot's ankle, is held while the clip has it on the top; and the second hand's.</summary>
        public Vector3 ClipContact => _contact;

        public Vector3 ClipOtherContact => _otherContact;

        /// <summary>This vault ends in the air past the obstacle (a long drop past it): the body falls the rest.</summary>
        public bool ClipEndsInTheAir => _timing.EndsInTheAir;

        private BakedPose _pose;
        private VaultClip.Timing _timing;
        private float _clipElapsed;
        private Vector3 _contact;
        private Vector3 _otherContact;
        private float _toTheTop;
        private float _pastTheTop;
        private bool _lastSideWasLeft;
        private float _shownWeight;

        /// <summary>Called as a vault begins: makes it a clip's if one fits what is being vaulted.</summary>
        private void BeginClip(bool fromTheGround)
        {
            PlaysTheClip = false;
            StopClip();
            Vector3 way = _vault.Land - _start;
            way.y = 0.0f;
            float whole = way.magnitude;
            // From a climb the body hangs on the wall under the window: no run to carry over it.
            if (!fromTheGround || _locomotion == null || VaultClip.Motion == null || whole < 0.3f)
            {
                return;
            }
            way /= whole;
            float near = Vector3.Dot(_vault.NearEdge - _start, way);
            float far = Vector3.Dot(_vault.FarEdge - _start, way);
            float drop = _start.y - _vault.Land.y;
            VaultClip clip = ChooseClip(way, near, far, drop);
            if (clip == null)
            {
                return;
            }
            // The landing found is the nearest; the clip comes down where its own flight takes it, where the ground goes on that far.
            float further = (near + far) * 0.5f + clip.OwnLanding - whole;
            if (drop <= VaultClip.MostDrop && further > 0.1f)
            {
                float radius = _controller != null ? _controller.radius : 0.3f;
                _vault.Land = VaultProbe.LandFurtherOn(_vault, way, further, StandingHeight, radius, transform);
                whole = Vector3.Dot(_vault.Land - _start, way);
            }
            _toTheTop = Mathf.Clamp((near + far) * 0.5f, 0.05f, whole - 0.05f);
            _pastTheTop = whole - _toTheTop;
            _timing = clip.TimingFor(_toTheTop, _pastTheTop, drop);
            _lastSideWasLeft = ClipSideIsLeft;
            _seconds = _timing.Seconds;
            PlaysTheClip = true;
            ClipIsOn = true;
            _clipElapsed = 0.0f;
            _shownWeight = 0.0f;
            int said = Array.IndexOf(VaultClip.All, clip) | (ClipSideIsLeft ? 0 : RightSideBit) | (_timing.EndsInTheAir ? InTheAirBit : 0);
            Fired?.Invoke(new AbilityEvent(ClipBegan, _contact, _otherContact - _contact, _timing.BeforeTheTop, _timing.AfterTheTop, said));
        }

        /// <summary>
        /// The clip for what is being vaulted (VaultClip.For), its side, and where its hands or its foot come down. A clip that throws
        /// the legs out to the side is only taken with room for them there; without, the body goes straight over on both hands.
        /// </summary>
        private VaultClip ChooseClip(Vector3 way, float near, float far, float drop)
        {
            float rise = _vault.Height - _start.y;
            float thickness = far - near;
            bool underALintel = _vault.Headroom > 0.0f && VaultProbe.IsThroughAnOpening(_vault, StandingHeight);
            float headroom = underALintel ? _vault.Headroom : float.PositiveInfinity;
            float middle = (near + far) * 0.5f;
            Vector3 handsAt = OnTheTop(way, Mathf.Min(middle, near + HandInFromTheEdge));
            VaultClip clip = VaultClip.For(rise, thickness, drop, headroom, roomToSwing: true);
            if (clip != null && (clip == VaultClip.Speed || clip == VaultClip.High) && !ChooseHand(clip, way, handsAt))
            {
                clip = VaultClip.For(rise, thickness, drop, headroom, roomToSwing: false);
            }
            if (clip == null)
            {
                return null;
            }
            if (clip == VaultClip.Kong)
            {
                ClipSideIsLeft = true;
                PutHand(clip, way, handsAt, true, clip.Aside, out _contact);
                PutHand(clip, way, handsAt, false, clip.OtherAside, out _otherContact);
            }
            else if (clip.On == VaultClip.Contact.Foot)
            {
                // The foot the last vault did not use, down on the middle of the top, on its own side of the body's line.
                ClipSideIsLeft = !_lastSideWasLeft;
                Vector3 right = Vector3.Cross(Vector3.up, way);
                _contact = OnTheTop(way, middle) + right * (ClipSideIsLeft ? -clip.Aside : clip.Aside) + Vector3.up * clip.OverTop;
                _otherContact = _contact;
            }
            else if (clip.On == VaultClip.Contact.None)
            {
                ClipSideIsLeft = !_lastSideWasLeft;
                _contact = handsAt;
                _otherContact = _contact;
            }
            return clip;
        }

        private float StandingHeight => _locomotion != null ? _locomotion.StandingHeight : BodyRig.StandingHeight;

        /// <summary>The point on the top, in the body's line, <paramref name="along"/> metres from where the vault starts.</summary>
        private Vector3 OnTheTop(Vector3 way, float along)
        {
            Vector3 at = _start + way * along;
            at.y = _vault.Height;
            return at;
        }

        /// <summary>
        /// Which hand goes down on the top (of two, which stays on it), and where: an empty hand before one that holds something, and of
        /// two alike the one the last vault did not use. There has to be room to swing the legs over to the other side (false if there
        /// is none either way: between two posts the body goes through straight), and the top has to be there under the hand (a post
        /// or a crate is narrower than the reach to the side), or the hand comes down in the body's own line.
        /// </summary>
        private bool ChooseHand(VaultClip clip, Vector3 way, Vector3 onTheLine)
        {
            bool leftEmpty = _locomotion.HandIsEmpty(true);
            bool rightEmpty = _locomotion.HandIsEmpty(false);
            bool first = leftEmpty != rightEmpty ? leftEmpty : !_lastSideWasLeft;
            // The first hand with room for the legs and the top under it; failing that, the first with room, down in the body's line.
            bool found = false;
            for (int tried = 0; tried < 2; tried++)
            {
                bool left = tried == 0 ? first : !first;
                if (!VaultProbe.HasRoomToSwingOver(_vault, onTheLine, way, left, transform))
                {
                    continue;   // on the left hand the legs go over to the right
                }
                bool topIsThere = PutHand(clip, way, onTheLine, left, clip.Aside, out Vector3 wrist);
                if (topIsThere || !found)
                {
                    ClipSideIsLeft = left;
                    _contact = wrist;
                    found = true;
                }
                if (topIsThere)
                {
                    break;
                }
            }
            if (found)
            {
                _otherContact = _contact;
                if (clip.On == VaultClip.Contact.BothHands)
                {
                    PutHand(clip, way, onTheLine, !ClipSideIsLeft, clip.OtherAside, out _otherContact);
                }
            }
            return found;
        }

        /// <summary>
        /// Where a hand's wrist is held: <paramref name="aside"/> to its own side of the body's line if the top is there (true), and
        /// close to the line if it is not.
        /// </summary>
        private bool PutHand(VaultClip clip, Vector3 way, Vector3 onTheLine, bool left, float aside, out Vector3 wrist)
        {
            Vector3 toItsSide = Vector3.Cross(Vector3.up, way) * (left ? -1.0f : 1.0f);
            Vector3 at = onTheLine + toItsSide * aside;
            bool topIsThere = VaultProbe.TopIsAt(_vault, at, transform, out float top);
            wrist = topIsThere ? new Vector3(at.x, top, at.z) : onTheLine + toItsSide * Mathf.Min(aside, HandOnANarrowTop);
            wrist.y += clip.OverTop;
            return topIsThere;
        }

        /// <summary>A frame of a clip's vault: the body carried on along its way and over, the clip on it.</summary>
        private void TickClip(float deltaTime)
        {
            _elapsed += deltaTime;
            _clipElapsed = Mathf.Min(_elapsed, _timing.Seconds);
            Vector3 way = _vault.Land - _start;
            way.y = 0.0f;
            if (way.sqrMagnitude > 0.0001f)
            {
                _yaw = Quaternion.RotateTowards(_yaw, Quaternion.LookRotation(way, Vector3.up), 720.0f * deltaTime);
            }
            Vector3 at = Vector3.Lerp(_start, _vault.Land, _timing.Along(_clipElapsed, _toTheTop, _pastTheTop));
            at.y = _start.y + Clip.Height(ClipSeconds, _vault.Height - _start.y, _start.y - _vault.Land.y, _timing.EndsInTheAir);
            transform.rotation = _yaw;
            transform.position = at;
            ShowClip();
            if (_elapsed < _timing.Seconds)
            {
                return;
            }
            if (_timing.EndsInTheAir)
            {
                LetGoInTheAir();
            }
            else
            {
                Complete();
            }
        }

        /// <summary>The end of a vault with a long drop past it: the body is beyond the obstacle and over the drop, and falls from here.</summary>
        private void LetGoInTheAir()
        {
            IsVaulting = false;
            _cooldown = AgainAfterSeconds;
            transform.rotation = _yaw;
            if (_controller != null)
            {
                _controller.enabled = true;
            }
            Physics.SyncTransforms();
            _locomotion?.SetVerticalVelocity(-VaultClip.AirFallSpeed);
        }

        /// <summary>Puts the clip, where it is now, on the body, and what it has on the top on the real one.</summary>
        private void ShowClip()
        {
            BakedMotion motion = VaultClip.Motion;
            VaultClip clip = Clip;
            if (motion == null || _locomotion == null || clip == null)
            {
                return;
            }
            _pose ??= motion.NewPose();
            float at = ClipSeconds;
            motion.Sample(clip.Segment(ClipSideIsLeft), at, false, _pose);
            _shownWeight = clip.Weight(_clipElapsed, at, ClipBlendInSeconds, _timing.EndsInTheAir);
            _locomotion.SetBakedPose(_pose, _shownWeight);
            switch (clip.On)
            {
                case VaultClip.Contact.OneHand:
                    _locomotion.SetVaultHand(ClipSideIsLeft, clip.OnTop(at), _contact);
                    break;
                case VaultClip.Contact.BothHands:
                    _locomotion.SetVaultHand(ClipSideIsLeft, clip.OnTop(at), _contact);
                    _locomotion.SetVaultHand(!ClipSideIsLeft, clip.OtherOnTop(at), _otherContact);
                    break;
                case VaultClip.Contact.Foot:
                    _locomotion.SetVaultFoot(clip.OnTop(at), _contact, ClipSideIsLeft);
                    break;
            }
        }

        /// <summary>Takes the clip off the body, if it is still the one on it.</summary>
        private void StopClip()
        {
            if (!ClipIsOn)
            {
                return;
            }
            ClipIsOn = false;
            _shownWeight = 0.0f;
            if (_locomotion != null)
            {
                _locomotion.ClearVaultLimbs();
                if (_locomotion.HoldsBakedPose(_pose))
                {
                    _locomotion.SetBakedPose(null, 0.0f);
                }
            }
        }

        /// <summary>
        /// Off the vault itself (which the input reader ticks): the clip's last strides after the landing, fading into the run that has the
        /// body again (or, let go in the air, into the fall), and on another player's copy the whole of it.
        /// </summary>
        private void Update()
        {
            if (!ClipIsOn || IsVaulting)
            {
                return;
            }
            _clipElapsed += Time.deltaTime;
            // Another move has taken the body (a blow's get-up, an attack's clip), or the clip has run out.
            bool taken = _shownWeight > 0.0f && _locomotion != null && !_locomotion.HoldsBakedPose(_pose);
            if (taken || ClipSeconds >= _timing.EndSeconds)
            {
                StopClip();
                return;
            }
            ShowClip();
        }

        public void PlayRemote(AbilityEvent evt)
        {
            int clip = evt.N & ClipBits;
            if (evt.Kind != ClipBegan || IsVaulting || clip >= VaultClip.All.Length || !WireChecks.Finite(evt.Origin) || !WireChecks.Finite(evt.Direction)
                || float.IsNaN(evt.A) || float.IsNaN(evt.B))
            {
                return;
            }
            StopClip();
            _timing = new VaultClip.Timing(VaultClip.All[clip], Mathf.Clamp(evt.A, 0.05f, 2.0f), Mathf.Clamp(evt.B, 0.05f, 3.0f), (evt.N & InTheAirBit) != 0);
            _contact = evt.Origin;
            _otherContact = evt.Origin + Vector3.ClampMagnitude(evt.Direction, 1.5f);
            ClipSideIsLeft = (evt.N & RightSideBit) == 0;
            _clipElapsed = 0.0f;
            _shownWeight = 0.0f;
            ClipIsOn = true;
            ShowClip();
        }
    }
}
