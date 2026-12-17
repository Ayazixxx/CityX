using CityX.Character;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>What is typed, as it is sent and shown (docs/CHAT.md).</summary>
    public sealed class ChatTests
    {
        [Test]
        public void WordsAreSentAsTypedOnOneLineAndNotEndless()
        {
            Assert.AreEqual("hey <b>you</b> fool", NetworkedChat.Plain("  hey <b>you</b> fool "));
            Assert.AreEqual("a b c", NetworkedChat.Plain("a\nb\tc"));
            Assert.AreEqual(string.Empty, NetworkedChat.Plain(null));
            Assert.AreEqual(string.Empty, NetworkedChat.Plain("\n \t"));
            Assert.AreEqual(NetworkedChat.MostLetters, NetworkedChat.Plain(new string('a', 5000)).Length);
        }

        [Test]
        public void ALongMessageStandsInLines()
        {
            Assert.AreEqual("hello", SpeechBubble.InLines("hello", 10));
            Assert.AreEqual("meet me at\nthe station", SpeechBubble.InLines("meet me at the station", 11));
            foreach (string line in SpeechBubble.InLines("so " + new string('o', 75) + " long", 32).Split('\n'))
            {
                Assert.LessOrEqual(line.Length, 32, line);
            }
        }
    }
}
