using System.Collections.Generic;
using CityX.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityX.Character
{
    /// <summary>
    /// An enemy's level of detail (NpcDetailRules; docs/CROWD_TEST.md), on the enemies this machine runs and its copies of those others run. Far off:
    /// his feet and fingers as the clip has them, his coat not kept off his legs, then his small pieces' shadows gone, then all of it. Off the
    /// screen and calm: nothing of him posed or bent, his bones still, and his mind and step taken in one frame of three
    /// (<see cref="ThinksEvery"/>, asked by the brain). One who fights a player, or has one within reach, is never touched, and one who fights
    /// anybody keeps the pose his blows come from. With no game camera, or nothing drawn at all (a server, a run with no graphics), he is in full.
    /// </summary>
    public sealed class NpcDetail : MonoBehaviour
    {
        /// <summary>Off: every enemy in full, as if there were none of this (the fight benchmark's -bench-npcdetail 0).</summary>
        public static bool On = true;

        /// <summary>For a test, which may have nothing drawn: asked whether he is on the screen instead of his skin's renderer.</summary>
        public static System.Func<NpcDetail, bool> SeenInTest;

        private static readonly List<NpcDetail> Everyone = new List<NpcDetail>();

        public CrowdTier Tier { get; private set; } = CrowdTier.Full;

        public ShadowShare Shadow { get; private set; } = ShadowShare.Whole;

        /// <summary>His brain thinks and steps in one frame of this many.</summary>
        public int ThinksEvery => NpcDetailRules.ThinksEvery(Tier, _othersNear);

        private IDetailedMind _mind;
        private Renderer _skin;
        private Animator _animator;
        private AnimatorCullingMode _cullingWas;
        private ThinnedBody _body;
        private float _unseenFor;
        private bool _othersNear;
        private IOpponent _fought;
        private bool _fightsAPlayer;

        /// <summary>The camera everyone is judged from, found once a frame.</summary>
        private static int _eyeFrame = -1;
        private static bool _eyeHere;
        private static Vector3 _eye;
        private static float _fieldOfView;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StartAfresh()
        {
            On = true;
            SeenInTest = null;
            Everyone.Clear();
            _eyeFrame = -1;
        }

        /// <summary>How many enemies are at <paramref name="tier"/> just now (the fight benchmark's report).</summary>
        public static int CountAt(CrowdTier tier)
        {
            int count = 0;
            foreach (NpcDetail one in Everyone)
            {
                if (one.Tier == tier) count++;
            }
            return count;
        }

        private void OnEnable()
        {
            Everyone.Add(this);
            _mind = GetComponent<IDetailedMind>();
            Transform skin = TransformSearch.FindDeep(transform, BodySurface.SkinName);
            _skin = skin != null ? skin.GetComponent<Renderer>() : null;
            _animator = GetComponentInChildren<Animator>();
            _body ??= new ThinnedBody(gameObject);
            if (_animator != null)
            {
                _cullingWas = _animator.cullingMode;
            }
        }

        private void OnDisable()
        {
            Everyone.Remove(this);
            Show(CrowdTier.Full, ShadowShare.Whole);
        }

        private void Update()
        {
            CrowdTier tier = CrowdTier.Full;
            ShadowShare shadow = ShadowShare.Whole;
            if (On && SomebodyLooks())
            {
                _unseenFor = Seen ? 0.0f : _unseenFor + Time.deltaTime;
                Vector3 at = transform.position;
                var look = new NpcDetailRules.Look
                {
                    Metres = NpcDetailRules.Apparent(Vector3.Distance(_eye, at), _fieldOfView),
                    UnseenFor = _unseenFor,
                    FightsAPlayer = FightsAPlayer(),
                    Busy = _mind != null && _mind.Busy,
                };
                look.PlayerWithinReach = look.FightsAPlayer ||
                                         PlayerBodies.AnyWithin(at, NpcDetailRules.ReachOfAPlayer + (Tier == CrowdTier.Full ? NpcDetailRules.Slack : 0.0f));
                tier = NpcDetailRules.Tier(Tier, look);
                shadow = NpcDetailRules.Shadow(Shadow, tier, look.Metres);
                _othersNear = tier == CrowdTier.Unseen && PlayerBodies.AnyWithin(at, NpcDetailRules.OthersSeeWithin, copiesOnly: true);
            }
            if (tier != Tier || shadow != Shadow || _body.IsDue)
            {
                Show(tier, shadow);
            }
        }

        private bool Seen => SeenInTest != null ? SeenInTest(this) : _skin == null || _skin.isVisible;

        private static bool SomebodyLooks()
        {
            if (_eyeFrame != Time.frameCount)
            {
                _eyeFrame = Time.frameCount;
                Camera camera = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null && SeenInTest == null ? null : Camera.main;
                _eyeHere = camera != null;
                if (_eyeHere)
                {
                    _eye = camera.transform.position;
                    _fieldOfView = camera.fieldOfView;
                }
            }
            return _eyeHere;
        }

        private bool FightsAPlayer()
        {
            IOpponent fought = _mind?.Fighting;
            if (!ReferenceEquals(fought, _fought))
            {
                _fought = fought;
                _fightsAPlayer = fought != null && PlayerBodies.IsPlayer(fought.gameObject);
            }
            return _fightsAPlayer;
        }

        private void Show(CrowdTier tier, ShadowShare shadow)
        {
            Tier = tier;
            Shadow = shadow;
            if (_animator != null)
            {
                _animator.cullingMode = tier == CrowdTier.Unseen ? AnimatorCullingMode.CullUpdateTransforms : _cullingWas;
            }
            _body.Show(tier, shadow, bentUnseen: false, motionVectors: !On);
        }
    }
}
