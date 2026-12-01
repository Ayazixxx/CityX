using System;
using CityX.Character;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// A story NPC's conversation (Old Guy's): one line at a time advanced with Enter, and lines that can carry a set of player replies to pick
    /// between with the arrows and Enter. Ported from ui/dialogue_box.gd; drawn by <see cref="DialogueFrame"/>, the look every conversation
    /// shares.
    ///
    /// OWNS NO CONVERSATION CONTENT. Driven entirely by whichever NPC opens it (see UniqueNpc); branching is not expressed in here at all -- a
    /// node with options ends the sequence and reports which id was picked (OptionChosen), and the owner decides what to open next. Free of
    /// jump targets/indices, which are the usual source of dialogue trees that silently go to the wrong place.
    ///
    /// TAKES NOTHING FROM THE PLAYER (owner, 2026-12-01, <see cref="Conversation"/>): the body moves, dashes and fights while it is open, the
    /// cursor stays the camera's; Escape ends it, and the NPC ends it when the player walks away.
    /// </summary>
    public sealed class DialogueBox : MonoBehaviour, IDialogueBox
    {
        [Header("Wired by DialogueBoxBuilder")]
        public DialogueFrame Frame;

        public event Action Finished;
        public event Action<string> OptionChosen;

        private DialogueNode[] _nodes = Array.Empty<DialogueNode>();
        private int _index;
        private int _selected;
        private bool _isOpen;
        private Transform _speaker;

        /// <summary>The logical state, kept apart from the frame, which a bare component built in a test does not have.</summary>
        public bool IsOpen => _isOpen;

        /// <summary>True while the player is being asked to pick a reply.</summary>
        public bool IsChoosing => IsOpen && _nodes[_index].Options.Length > 0;

        /// <summary>The reply the orange marks.</summary>
        public int Selected => _selected;

        /// <summary>
        /// Starts a conversation. An empty node list closes out immediately (still firing Finished) rather than showing a blank box. The speaker
        /// shown at the left is the NPC this box hangs under.
        /// </summary>
        public void Open(string speaker, DialogueNode[] nodes)
        {
            if (nodes == null || nodes.Length == 0)
            {
                Finished?.Invoke();
                return;
            }
            _nodes = nodes;
            _index = 0;
            _isOpen = true;
            Conversation.Began(this);
            _speaker = transform.parent;
            if (Frame != null)
            {
                Frame.Show(_speaker, speaker);
            }
            ShowCurrentNode();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }
            Shut();
            Finished?.Invoke();
        }

        private void Shut()
        {
            _isOpen = false;
            Conversation.Ended(this);
            if (Frame != null)
            {
                Frame.Hide();
            }
            _nodes = Array.Empty<DialogueNode>();
            _index = 0;
        }

        private void ShowCurrentNode()
        {
            DialogueNode node = _nodes[_index];
            _selected = 0;
            if (Frame == null)
            {
                return;
            }
            Frame.Say(node.Text, node.Options.Length == 0);
            var answers = new string[node.Options.Length];
            for (int i = 0; i < answers.Length; i++)
            {
                answers[i] = node.Options[i].Text;
            }
            Frame.Offer(answers);
            Frame.Choose(_selected);
        }

        /// <summary>Picks a reply by index and confirms it in one call, for a test to drive without a real keyboard.</summary>
        public void Choose(int index)
        {
            _selected = index;
            ConfirmSelection();
        }

        /// <summary>Moves the orange <paramref name="step"/> replies on, rolling round past either end.</summary>
        public void MoveSelection(int step)
        {
            if (!IsChoosing)
            {
                return;
            }
            _selected = Conversation.Step(_selected, step, _nodes[_index].Options.Length);
            if (Frame != null)
            {
                Frame.Choose(_selected);
            }
        }

        /// <summary>Confirms whichever reply is currently selected. Public so a test can drive it directly.</summary>
        public void ConfirmSelection()
        {
            DialogueOption[] options = _nodes[_index].Options;
            if (_selected < 0 || _selected >= options.Length)
            {
                return;
            }
            string id = options[_selected].Id;
            // Torn down BEFORE the event: whoever is listening will almost always open the next stretch of conversation straight away, and that
            // has to land on a clean box (the frame only turns round, it does not slide out and back).
            Shut();
            OptionChosen?.Invoke(id);
        }

        /// <summary>Moves to the next line, or closes if that was the last one. Public for the same reason ConfirmSelection is.</summary>
        public void Advance()
        {
            _index++;
            if (_index >= _nodes.Length)
            {
                Close();
                return;
            }
            ShowCurrentNode();
        }

        /// <summary>Enter advances or confirms, the up and down arrows move the orange while choosing, Escape ends it.</summary>
        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }
            GameControls controls = GameControls.Now;
            if (controls.Pause.Pressed)
            {
                Close();
                return;
            }
            if (controls.Confirm.Pressed)
            {
                if (IsChoosing)
                {
                    ConfirmSelection();
                }
                else
                {
                    Advance();
                }
                return;
            }
            if (controls.ChoiceUp.Pressed)
            {
                MoveSelection(-1);
            }
            else if (controls.ChoiceDown.Pressed)
            {
                MoveSelection(1);
            }
        }

        private void OnDestroy()
        {
            if (_isOpen)
            {
                Conversation.Ended(this);
            }
        }
    }
}
