using System;
using System.Collections.Generic;

namespace CityX.Character
{
    /// <summary>
    /// What other players' own bodies make of this body's blows (PvP). A blow on another player's copy is only "landed" as far as this machine
    /// can see: their own body decides (a parry, a guard, a roll) and says so a moment later (NetworkedDamage.Verdict), and the attacker is
    /// thrown back then, as they would be offline.
    /// </summary>
    public sealed class RelayVerdicts
    {
        /// <summary>How long a blow waits for its verdict before it is taken as landed for good, seconds.</summary>
        public const float TimeoutSeconds = 2.0f;

        private readonly Action<HitResponse> _answered;
        private readonly List<(NetworkedDamage relay, int hitId, float expires)> _pending = new List<(NetworkedDamage, int, float)>();
        private readonly HashSet<NetworkedDamage> _watched = new HashSet<NetworkedDamage>();
        private float _clock;

        /// <param name="answered">Told each verdict that is not plain "landed".</param>
        public RelayVerdicts(Action<HitResponse> answered)
        {
            _answered = answered;
        }

        /// <summary>A blow of this body's that <paramref name="target"/> answered with <paramref name="response"/>: if that was only a copy's answer, its owner's is waited for.</summary>
        public void Watch(IDamageable target, HitResponse response)
        {
            if (response != HitResponse.Landed || !(target is PlayerVitals victim) || !(victim.Relay is NetworkedDamage relay) || !relay.LastRelayWasSent)
            {
                return;
            }
            if (_watched.Add(relay))
            {
                relay.Verdict += OnVerdict;
            }
            _pending.Add((relay, relay.LastRelayedHitId, _clock + TimeoutSeconds));
        }

        private void OnVerdict(int hitId, HitResponse response)
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].hitId == hitId)
                {
                    _pending.RemoveAt(i);
                    _answered(response);
                    return;
                }
            }
        }

        public void Tick(float deltaTime)
        {
            _clock += deltaTime;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                if (_pending[i].expires <= _clock || _pending[i].relay == null)
                {
                    _pending.RemoveAt(i);
                }
            }
        }

        public void Forget()
        {
            foreach (NetworkedDamage relay in _watched)
            {
                if (relay != null)
                {
                    relay.Verdict -= OnVerdict;
                }
            }
            _watched.Clear();
            _pending.Clear();
        }
    }
}
