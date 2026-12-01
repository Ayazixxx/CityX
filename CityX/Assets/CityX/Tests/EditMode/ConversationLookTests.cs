using CityX.Character;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// How a conversation comes on screen and who holds Escape and Enter (owner, 2026-12-01): the box and answers slide in from the right and
    /// the speaker rises, eased and settling exactly in place; answers come one after another; one closed and opened in a frame only turns round;
    /// the answers roll round past either end; and the conversation on screen, while it shows and on the frame it ends, has Escape and Enter.
    /// </summary>
    public sealed class ConversationLookTests
    {
        [Test]
        public void APieceEasesFromOffScreenToExactlyInPlaceAndBackWithoutOvershooting()
        {
            Assert.AreEqual(0.0f, DialogueSlide.Eased(0.0f), 1e-6f);
            Assert.AreEqual(1.0f, DialogueSlide.Eased(1.0f), 1e-6f);
            Assert.AreEqual(0.0f, DialogueSlide.Eased(-0.5f), 1e-6f, "an answer waiting its turn is drawn off screen");
            float last = 0.0f;
            for (int i = 1; i <= 20; i++)
            {
                float eased = DialogueSlide.Eased(i / 20.0f);
                Assert.GreaterOrEqual(eased, last, "the slide went backwards");
                Assert.LessOrEqual(eased, 1.0f, "the slide overshot its place");
                last = eased;
            }
            Assert.Greater(DialogueSlide.Eased(0.5f), 0.5f, "not eased out: it should arrive fast and settle");

            float presence = 0.0f;
            int frames = 0;
            for (; presence < 1.0f && frames < 100; frames++) presence = DialogueSlide.Step(presence, true, 1.0f / 60.0f, DialogueSlide.InSeconds);
            Assert.AreEqual(Mathf.CeilToInt(DialogueSlide.InSeconds * 60.0f), frames, 1, "the box did not take InSeconds to come in");
            presence = DialogueSlide.Step(presence, false, 1.0f / 60.0f, DialogueSlide.InSeconds);
            presence = DialogueSlide.Step(presence, true, 1.0f / 60.0f, DialogueSlide.InSeconds);
            Assert.Greater(presence, 0.9f, "closed and opened again it started over instead of turning round");
        }

        [Test]
        public void EachAnswerComesInAMomentAfterTheOneAboveIt()
        {
            Assert.AreEqual(0.0f, DialogueSlide.AnswerStart(0));
            for (int i = 1; i < 4; i++)
            {
                float waits = -DialogueSlide.AnswerStart(i) * DialogueSlide.InSeconds;
                Assert.AreEqual(i * DialogueSlide.AnswerStagger, waits, 1e-5f, $"answer {i} does not wait its turn");
            }
        }

        [Test]
        public void TheChosenAnswerRollsRoundPastEitherEnd()
        {
            Assert.AreEqual(1, Conversation.Step(0, 1, 3));
            Assert.AreEqual(0, Conversation.Step(2, 1, 3));
            Assert.AreEqual(2, Conversation.Step(0, -1, 3));
            Assert.AreEqual(0, Conversation.Step(0, 1, 0), "no answers");
        }

        [Test]
        public void TheConversationOnScreenHasEscapeAndEnterAndOnlyItsOwnEndReleasesThem()
        {
            var one = new GameObject("One");
            var two = new GameObject("Two");
            try
            {
                Conversation.Began(one);
                Assert.IsTrue(Conversation.IsOpen);
                Assert.IsTrue(Conversation.HasTheKeys);
                Conversation.Ended(two);
                Assert.IsTrue(Conversation.IsOpen, "another's ending closed this one");
                Conversation.Ended(one);
                Assert.IsFalse(Conversation.IsOpen);
                Assert.IsTrue(Conversation.HasTheKeys, "the Escape that ended it can still open the pause menu in the same frame");
            }
            finally
            {
                Conversation.Ended(one);
                Object.DestroyImmediate(one);
                Object.DestroyImmediate(two);
            }
        }
    }
}
