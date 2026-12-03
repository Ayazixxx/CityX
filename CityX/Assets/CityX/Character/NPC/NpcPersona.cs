using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// WHO THIS NPC IS, THE SAME ON EVERY SCREEN (docs/HOBO_TALK.md; owner, 2026-11-27: "make sure the hobos give the same dialogue to different
    /// players"): one number, settled once, from which everything rolled about him is picked (his outfit, <see cref="RandomOutfit"/>; his story,
    /// <see cref="HoboLines.StoryOf"/>). Nothing is sent for it: in a session it is made from his network object's id, which every machine is
    /// given with him, so the owner and every copy (late arrivals too) pick the same. Offline, with no session, it is rolled at random.
    /// </summary>
    public sealed class NpcPersona : MonoBehaviour
    {
        /// <summary>What each roll mixes in, so the outfit and the story are not tied to each other.</summary>
        public const int OutfitSalt = 0x0f17, StorySalt = 0x57a1, HoodSalt = 0x4d0d, HairSalt = 0x3a17, HairColourSalt = 0x3c01, NerveSalt = 0x2e5d;

        public int Seed { get; private set; }

        public bool Settled { get; private set; }

        /// <summary>Raised once, when <see cref="Seed"/> is known.</summary>
        public event System.Action<NpcPersona> SettledNow;

        private NetworkedEnemy _shared;

        private void Start()
        {
            _shared = GetComponent<NetworkedEnemy>();
            if (_shared == null)
            {
                Settle(Random.Range(int.MinValue, int.MaxValue));   // offline: his alone
            }
        }

        private void Update()
        {
            if (!Settled)
            {
                SettleIfShared();
            }
        }

        /// <summary>A networked one waits for his place in the session, and takes his number from it.</summary>
        public void SettleIfShared()
        {
            if (_shared == null) _shared = GetComponent<NetworkedEnemy>();
            if (!Settled && _shared != null && _shared.IsSharedHere)
            {
                Settle(Mix(_shared.SharedId, 0x2c1b3c6d));
            }
        }

        /// <summary>Settles the number (a test can give one). Only the first counts.</summary>
        public void Settle(int seed)
        {
            if (Settled)
            {
                return;
            }
            Seed = seed;
            Settled = true;
            SettledNow?.Invoke(this);
        }

        /// <summary>One of <paramref name="count"/> for <paramref name="seed"/>, the roll named by <paramref name="salt"/>: the same on every machine.</summary>
        public static int Pick(int seed, int salt, int count)
        {
            if (count <= 1)
            {
                return 0;
            }
            uint h = (uint)Mix(seed, salt);
            return (int)(h % (uint)count);
        }

        /// <summary>A well-stirred number from two (the same everywhere: plain integer arithmetic).</summary>
        public static int Mix(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return (int)h;
            }
        }
    }
}
