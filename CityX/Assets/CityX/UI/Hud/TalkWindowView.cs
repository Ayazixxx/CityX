using CityX.Character;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// TALKING TO AN NPC (docs/HOBO_TALK.md): the talk this machine's player has with one (<see cref="NpcTalker"/>) in the look every
    /// conversation shares (<see cref="DialogueFrame"/>): him at the left, what he said, and the player's answers at the right, the orange one
    /// moved with the arrows and taken with Enter.
    /// </summary>
    public sealed class TalkWindowView : MonoBehaviour
    {
        private DialogueFrame _frame;
        private NpcTalker _talker;
        private float _nextLook;

        public bool Showing => _frame != null && _frame.Showing;

        /// <summary>The frame it draws in: for tests.</summary>
        public DialogueFrame Frame => _frame;

        private void Awake()
        {
            var frame = new GameObject("TalkFrame");
            frame.transform.SetParent(transform, false);
            _frame = frame.AddComponent<DialogueFrame>();
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextLook && (_talker == null || _talker.Showing == NpcTalker.Page.Closed))
            {
                _nextLook = Time.unscaledTime + 0.5f;
                _talker = LocalPlayerBody.Find<NpcTalker>();
            }
            bool show = _talker != null && _talker.Showing == NpcTalker.Page.Talking && _talker.Current != null;
            if (!show)
            {
                if (_frame.Showing) _frame.Hide();
                return;
            }
            if (!_frame.Showing)
            {
                _frame.Show(_talker.Current.transform, _talker.Current.Name);
            }
            bool threat = _talker.Threatening;   // no answers to his threat: only going on (the triangle)
            _frame.Say(_talker.Said, threat);
            string[] answers = _talker.AnswersNow;   // (yes or no, to a question he asked)
            _frame.Offer(threat ? System.Array.Empty<string>() : answers);
            for (int i = 0; i < answers.Length; i++)
            {
                _frame.Spend(i, _talker.Spent(i));
            }
            _frame.Choose(_talker.Chosen);
        }
    }
}
