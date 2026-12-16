using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A full-body clip of something done where one stands (a drink, a bite to eat) played on a body that may be walking: standing, the clip is the whole
    /// body's; moving, the legs walk on. It eases in over what the body was doing, and out again when it is no longer played.
    /// </summary>
    public sealed class StandingClip
    {
        public const float EaseInSeconds = 0.1f;
        public const float EaseOutSeconds = 0.2f;

        /// <summary>A body going faster than this, m/s, is moving: the clip is from the waist up and it walks on.</summary>
        public const float StandingSpeed = 0.6f;
        public const float LegsSeconds = 0.2f;

        private readonly string _path;
        private readonly PlayerLocomotion _body;
        private BakedMotion _motion;
        private BakedPose _pose;
        private bool _looked;
        private float _weight, _legs;
        private bool _holds;

        /// <param name="body">Whose body it is played on; null on one that has none to pose (a bare test body), which plays nothing.</param>
        /// <param name="path">The baked motion its clips are in (Resources).</param>
        public StandingClip(PlayerLocomotion body, string path)
        {
            (_body, _path) = (body, path);
        }

        private bool Standing => _body == null || _body.CurrentSpeed < StandingSpeed;

        private bool Has(string clip)
        {
            if (!_looked)
            {
                _looked = true;
                _motion = BakedMotion.Load(_path);
                _pose = _motion?.NewPose();
            }
            return _motion != null && _motion.HasSegment(clip);
        }

        /// <summary>A clip is about to be played: from nothing, the legs begin as the body is, standing or walking.</summary>
        public void Begin()
        {
            if (_weight <= 0.0f)
            {
                _legs = Standing ? 1.0f : 0.0f;
            }
        }

        /// <summary><paramref name="clip"/> as it is at <paramref name="seconds"/>, a frame of <paramref name="deltaTime"/> on from the last.</summary>
        public void Play(string clip, float seconds, float deltaTime)
        {
            if (!Has(clip))
            {
                return;
            }
            _motion.Sample(clip, seconds, false, _pose);
            _legs = Mathf.MoveTowards(_legs, Standing ? 1.0f : 0.0f, deltaTime / LegsSeconds);
            _pose.LegsWeight = Mathf.SmoothStep(0.0f, 1.0f, _legs);
            _weight = Mathf.MoveTowards(_weight, 1.0f, deltaTime / EaseInSeconds);
            Pose();
            _holds = _body != null;
        }

        /// <summary>No clip is played: its hold on the body eases off. False once it holds nothing any more.</summary>
        public bool EaseOff(float deltaTime)
        {
            _weight = Mathf.MoveTowards(_weight, 0.0f, deltaTime / EaseOutSeconds);
            if (_weight <= 0.0f || _pose == null)
            {
                LetGo();
                return false;
            }
            Pose();
            return true;
        }

        /// <summary>Lets go of the body at once.</summary>
        public void LetGo()
        {
            if (_holds && _body != null && _body.HoldsBakedPose(_pose))
            {
                _body.SetBakedPose(null, 0.0f);
            }
            _holds = false;
        }

        private void Pose()
        {
            if (_body != null)
            {
                _body.SetBakedPose(_pose, Mathf.SmoothStep(0.0f, 1.0f, _weight));
            }
        }
    }
}
