using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CityX.Character;
using CityX.Net;
using CityX.World;
using FishNet.Broadcast;
using FishNet.Object;
using FishNet.Object.Synchronizing.Internal;
using NUnit.Framework;

namespace CityX.Tests
{
    /// <summary>
    /// Two copies of the game that send different things must not play together, and the version number is what keeps them apart: so whatever is
    /// sent, and the city both build for themselves, is fingerprinted here, and changes only together with the number.
    /// </summary>
    public sealed class GameVersionTests
    {
        private const int NumberWhenWritten = 2;
        private const string SentWhenWritten = "3d46896cfc41bc3b";

        [Test]
        public void WhatIsSentChangesOnlyWithTheVersionNumber()
        {
            List<string> sent = Sent();
            Assert.Greater(sent.Count, 100, "setup: the messages were not found");
            string now = Fingerprint(sent);
            Assert.IsTrue(now == SentWhenWritten && GameVersion.Number == NumberWhenWritten,
                $"What the game sends, or its city, has changed. If a build with the old number has been given to anybody, raise GameVersion.Number; " +
                $"then write here: NumberWhenWritten = {GameVersion.Number}, SentWhenWritten = \"{now}\".");
        }

        [Test]
        public void AJoinerIsToldWhoseCopyIsTheOlder()
        {
            Assert.AreEqual(VersionCheck.Verdict.Same, VersionCheck.Of(GameVersion.Number));
            Assert.AreEqual(VersionCheck.Verdict.HostIsOlder, VersionCheck.Of(GameVersion.Number - 1));
            Assert.AreEqual(VersionCheck.Verdict.HostIsNewer, VersionCheck.Of(GameVersion.Number + 1));
            Assert.IsNull(VersionCheck.Words(VersionCheck.Verdict.Same));
            StringAssert.Contains("older", VersionCheck.Words(VersionCheck.Verdict.HostIsOlder));
            StringAssert.Contains("newer", VersionCheck.Words(VersionCheck.Verdict.HostIsNewer));
        }

        private static List<string> Sent()
        {
            const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var sent = new List<string> { $"city {CitySeed.Default} {CitySeed.PlanRevision}", Shape(typeof(BodyWord)) };
            IEnumerable<Type> types = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("CityX.") && !a.GetName().Name.Contains("Tests") && !a.GetName().Name.Contains("Spike")
                    && !a.GetName().Name.EndsWith("Editor"))
                .SelectMany(a => a.GetTypes());
            foreach (Type type in types)
            {
                if (typeof(IBroadcast).IsAssignableFrom(type) && type.IsValueType)
                {
                    sent.Add(Shape(type));
                }
                if (!typeof(NetworkBehaviour).IsAssignableFrom(type))
                {
                    continue;
                }
                sent.AddRange(type.GetMethods(All)
                    .Where(m => !m.Name.Contains("___") && (m.IsDefined(typeof(ServerRpcAttribute)) || m.IsDefined(typeof(ObserversRpcAttribute))
                        || m.IsDefined(typeof(TargetRpcAttribute))))
                    .Select(m => $"{type.Name}.{m.Name}({string.Join(",", m.GetParameters().Select(p => p.ParameterType.Name))})"));
                sent.AddRange(type.GetFields(All).Where(f => typeof(SyncBase).IsAssignableFrom(f.FieldType)).Select(f => $"{type.Name}.{f.Name}:{f.FieldType}"));
            }
            sent.Sort(StringComparer.Ordinal);
            return sent;
        }

        private static string Shape(Type type) => type.Name + "{" + string.Join(",", type.GetFields(BindingFlags.Instance | BindingFlags.Public)
            .Select(f => f.FieldType.Name + " " + f.Name)) + "}";

        private static string Fingerprint(List<string> lines)
        {
            ulong hash = 14695981039346656037UL;
            foreach (char letter in string.Join("\n", lines))
            {
                hash = unchecked((hash ^ letter) * 1099511628211UL);
            }
            return hash.ToString("x16");
        }
    }
}
