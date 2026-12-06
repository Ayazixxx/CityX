using System;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The vault that is the body's own move (<see cref="VaultClip"/>): this carries the body over at a steady pace, plays the clip on it
    /// fitted to the obstacle, holds the planted hand on the real top, and lets the clip's last strides fade into the run once the body has
    /// landed and the run has it again.
    ///
    /// OTHER PLAYERS (<see cref="IReplicatedAbility"/>, "vault"): where the body goes comes with its transform, as ever. The move does not:
    /// the owner says once, as it begins, which hand, where on the top it comes down, and how long the vault takes before and after the top;
    /// the copy plays the same clip from that, its hand on the same spot.
    /// </summary>
    public sealed partial class PlayerVaulting : IReplicatedAbility
    {
        public const string Id = "vault";

        /// <summary>The clip comes in over this long, from whatever stride the run was in.</summary>
        public const float ClipBlendInSeconds = 0.07f;

        /// <summary>The hand comes down on the middle of the top, or this far in from its near edge if the top is thicker, metres.</summary>
        public const float HandInFromTheEdge = 0.18f;

        private const int ClipBegan = 1;

        public string AbilityId => Id;

        public event Action<AbilityEvent> Fired;

        /// <summary>This vault is the clip's (the body's own move), not the path-only one.</summary>
        public bool PlaysTheClip { get; private set; }

        /// <summary>The clip is on the body: through the vault and its last strides after the landing; on a copy, as its owner said.</summary>
        public bool ClipIsOn { get; private set; }

        /// <summary>Where the clip is, seconds into it (meaningless unless <see cref="ClipIsOn"/>).</summary>
        public float ClipSeconds => _timing.ClipSeconds(_clipElapsed);

        /// <summary>Which hand the clip goes over on, and where its wrist is held while it is planted.</summary>
        public bool ClipHandIsLeft { get; private set; }

        public Vector3 ClipWrist => _wrist;

        private BakedPose _pose;
        private VaultClip.Timing _timing;
        private float _clipElapsed;
        private Vector3 _wrist;
        private float _toTheTop;
        private float _pastTheTop;
        private bool _lastHandWasLeft;
        private float _shownWeight;

        /// <summary>Called as a vault begins: makes it the clip's if the clip fits what is being vaulted.</summary>
        private void BeginClip()
        {
            PlaysTheClip = false;
            StopClip();
            Vector3 way = _vault.Land - _start;
            way.y = 0.0f;
            float whole = way.magnitude;
            Vector3 through = _vault.FarEdge - _vault.NearEdge;
            through.y = 0.0f;
            if (_locomotion == null || VaultClip.Motion == null || whole < 0.3f
                || !VaultClip.Fits(_vault.Height - _start.y, through.magnitude, _start.y - _vault.Land.y, Dive))
            {
                return;
            }
            way /= whole;
            float near = Vector3.Dot(_vault.NearEdge - _start, way);
            float far = Vector3.Dot(_vault.FarEdge - _start, way);
            _toTheTop = Mathf.Clamp((near + far) * 0.5f, 0.05f, whole - 0.05f);
            _pastTheTop = whole - _toTheTop;
            _timing = VaultClip.TimingFor(_toTheTop, _pastTheTop, _start.y - _vault.Land.y);
            if (!ChooseHand(way, Mathf.Min((near + far) * 0.5f, near + HandInFromTheEdge)))
            {
                return;
            }
            _seconds = _timing.Seconds;
            PlaysTheClip = true;
            ClipIsOn = true;
            _clipElapsed = 0.0f;
            _shownWeight = 0.0f;
            Fired?.Invoke(new AbilityEvent(ClipBegan, _wrist, way, _timing.BeforeTheTop, _timing.AfterTheTop, ClipHandIsLeft ? 0 : 1));
        }

        /// <summary>
        /// Which hand goes down on the top, and where: an empty hand before one that holds something, and of two alike the one the last
        /// vault did not use. There has to be room to swing the legs over to the other side (false if there is none either way: between
        /// two posts the body goes through straight, on the path), and the top has to be there under the hand (a post or a crate is
        /// narrower than the reach to the side), or the hand comes down in the body's own line.
        /// </summary>
        private bool ChooseHand(Vector3 way, float along)
        {
            bool leftEmpty = _locomotion.HandIsEmpty(true);
            bool rightEmpty = _locomotion.HandIsEmpty(false);
            bool first = leftEmpty != rightEmpty ? leftEmpty : !_lastHandWasLeft;
            Vector3 right = Vector3.Cross(Vector3.up, way);
            Vector3 onTheLine = _start + way * along;
            onTheLine.y = _vault.Height;
            // The first hand with room for the legs and the top under it; failing that, the first with room, down in the body's line.
            bool found = false;
            for (int tried = 0; tried < 2; tried++)
            {
                bool left = tried == 0 ? first : !first;
                if (!VaultProbe.HasRoomToSwingOver(_vault, onTheLine, way, left, transform))
                {
                    continue;   // on the left hand the legs go over to the right
                }
                Vector3 at = onTheLine + right * (left ? -VaultClip.HandAside : VaultClip.HandAside);
                bool topIsThere = VaultProbe.TopIsAt(_vault, at, transform, out float top);
                if (topIsThere || !found)
                {
                    ClipHandIsLeft = left;
                    _wrist = topIsThere ? new Vector3(at.x, top, at.z) : onTheLine;
                    found = true;
                }
                if (topIsThere)
                {
                    break;
                }
            }
            _wrist += Vector3.up * VaultClip.WristOverTop;
            _lastHandWasLeft = found ? ClipHandIsLeft : _lastHandWasLeft;
            return found;
        }

        /// <summary>A frame of the clip's vault: the body carried on along its way and over, the clip on it.</summary>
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
            at.y = _start.y + VaultClip.Height(ClipSeconds, _vault.Height - _start.y, _start.y - _vault.Land.y);
            transform.rotation = _yaw;
            transform.position = at;
            ShowClip();
            if (_elapsed >= _timing.Seconds)
            {
                Complete();
            }
        }

        /// <summary>Puts the clip, where it is now, on the body, and the planted hand on the top.</summary>
        private void ShowClip()
        {
            BakedMotion motion = VaultClip.Motion;
            if (motion == null || _locomotion == null)
            {
                return;
            }
            _pose ??= motion.NewPose();
            float clip = ClipSeconds;
            motion.Sample(ClipHandIsLeft ? VaultClip.LeftHand : VaultClip.RightHand, clip, false, _pose);
            _shownWeight = VaultClip.Weight(_clipElapsed, clip, ClipBlendInSeconds);
            _locomotion.SetBakedPose(_pose, _shownWeight);
            _locomotion.SetVaultHand(VaultClip.HandOnTop(clip), _wrist, ClipHandIsLeft);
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
                _locomotion.SetVaultHand(0.0f, Vector3.zero, true);
                if (_locomotion.HoldsBakedPose(_pose))
                {
                    _locomotion.SetBakedPose(null, 0.0f);
                }
            }
        }

        /// <summary>
        /// Off the vault itself (which the input reader ticks): the clip's last strides after the landing, fading into the run that has the
        /// body again, and on another player's copy the whole of it.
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
            if (taken || ClipSeconds >= VaultClip.Seconds)
            {
                StopClip();
                return;
            }
            ShowClip();
        }

        public void PlayRemote(AbilityEvent evt)
        {
            if (evt.Kind != ClipBegan || IsVaulting || !WireChecks.Finite(evt.Origin) || float.IsNaN(evt.A) || float.IsNaN(evt.B))
            {
                return;
            }
            _timing = new VaultClip.Timing(Mathf.Clamp(evt.A, 0.05f, 2.0f), Mathf.Clamp(evt.B, 0.05f, 3.0f));
            _wrist = evt.Origin;
            ClipHandIsLeft = evt.N == 0;
            _clipElapsed = 0.0f;
            _shownWeight = 0.0f;
            ClipIsOn = true;
            ShowClip();
        }
    }
}
