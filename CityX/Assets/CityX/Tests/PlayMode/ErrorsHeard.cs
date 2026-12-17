using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>The errors logged while it listens, each kind once with how often it came, what had just been done and where in the game it came from.</summary>
    public sealed class ErrorsHeard : IDisposable
    {
        private const int FramesOfStack = 5;

        /// <summary>What a run without a graphics card says of every picture it cannot draw.</summary>
        private static readonly string[] NoGraphicsCard = { "RenderTexture", "surface for attachment", "Renderpass", "BlitFinal" };

        private readonly Dictionary<string, int> _times = new Dictionary<string, int>();
        private readonly Dictionary<string, string> _after = new Dictionary<string, string>();

        /// <summary>What was last done to the game: an error is noted with it.</summary>
        public string Doing { get; set; } = string.Empty;

        public int Count => _times.Count;

        public ErrorsHeard()
        {
            Application.logMessageReceived += Hear;
        }

        public void Dispose()
        {
            Application.logMessageReceived -= Hear;
        }

        public IEnumerable<string> Told => _times.Select(pair => $"{pair.Value} times, first after {_after[pair.Key]}: {pair.Key}");

        private void Hear(string text, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning || NoGraphicsCard.Any(text.Contains))
            {
                return;
            }
            IEnumerable<string> where = stack.Split('\n').Where(line => line.Contains("CityX")).Take(FramesOfStack);
            string kind = $"{type}: {text.Split('\n')[0]} | {string.Join(" < ", where)}";
            if (!_times.ContainsKey(kind))
            {
                _after[kind] = Doing;
                _times[kind] = 0;
            }
            _times[kind]++;
        }
    }
}
