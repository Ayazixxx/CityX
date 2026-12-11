using System.Collections.Generic;
using System.Linq;
using CityX.Character;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// A hobo's name (owner, 2026-12-01, HoboNames): a first and a last name of his look's list, never the same name twice, the same for one
    /// persona every time; each look named from its list (white, black or Asian); every hobo prefab says it.
    /// </summary>
    public sealed class HoboNamesTests
    {
        [Test]
        public void ANameIsAFirstAndALastOfItsListNeverTheSameTwiceAndKeptForOnePersona([Values(HoboNames.List.Black, HoboNames.List.White, HoboNames.List.Asian)] HoboNames.List list)
        {
            string[] firsts = list == HoboNames.List.Black ? HoboNames.BlackFirst : list == HoboNames.List.Asian ? HoboNames.AsianFirst : HoboNames.WhiteFirst;
            string[] lasts = list == HoboNames.List.Black ? HoboNames.BlackLast : list == HoboNames.List.Asian ? HoboNames.AsianLast : HoboNames.WhiteLast;
            var seen = new HashSet<string>();
            for (int seed = -3000; seed < 3000; seed++)
            {
                string name = HoboNames.Of(seed, list);
                Assert.AreEqual(name, HoboNames.Of(seed, list), "one hobo called two names");
                int space = name.IndexOf(' ');
                string first = name.Substring(0, space), last = name.Substring(space + 1);
                CollectionAssert.Contains(firsts, first, $"{name}: not a first name of the {list} list");
                CollectionAssert.Contains(lasts, last, $"{name}: not a last name of the {list} list");
                Assert.AreNotEqual(first, last, $"{name}: the same name twice");
                seen.Add(name);
            }
            Assert.Greater(seen.Count, 200, "the names hardly vary");
            CollectionAssert.AllItemsAreUnique(firsts, $"a first name is twice on the {list} list: it would come up twice as often");
            CollectionAssert.AllItemsAreUnique(lasts, $"a last name is twice on the {list} list: it would come up twice as often");
            CollectionAssert.Contains(HoboNames.BlackFirst, "Jesse");
            CollectionAssert.Contains(HoboNames.BlackFirst, "Chris");
            CollectionAssert.Contains(HoboNames.BlackFirst, "Martin");
            CollectionAssert.Contains(HoboNames.BlackFirst, "Tyreek");
            foreach (string added in new[] { "Dre", "Dre'Quan", "Demarcus", "Shawn", "Shantrell", "Travis", "Antwaine", "Ben", "Marley", "Olajide", "Denzel", "Amari", "Lamar", "Jordan", "Wade", "Mark", "Leland", "Desmond", "Trayvon", "Ray", "Dayvon", "Anthony", "Zayler", "Maxim", "Taris", "Vex", "Platner", "Brick", "Brock", "Barack", "Usain", "Mike", "Zachariah", "Meyer", "Brent", "Jerome", "Kelz", "Kyshawn", "Patrice", "Dice", "Trent", "Chet", "Crack", "Meth", "Lean", "Izaya", "Bane", "Cal", "Pierce", "Shane", "Darwin", "Ralph", "Ralfy", "Miles", "Lando", "Tariq", "Slade", "Ceej" }) CollectionAssert.Contains(HoboNames.BlackFirst, added);
            CollectionAssert.DoesNotContain(HoboNames.BlackLast, "Steel");
            foreach (string added in new[] { "Kapri", "Chambers", "Anthony", "Maxim", "Platner", "Mills", "Stevens", "Wellens", "Smith", "Coleman", "Cash", "Freeman", "Franklin", "Washington", "Dawson", "Calrissian", "Jones" }) CollectionAssert.Contains(HoboNames.BlackLast, added);
            foreach (string added in new[] { "Sean", "Travis", "Owen", "Bill", "Kyle", "Paul", "Ben", "Richard", "Duncan", "James", "Nathan", "Rick", "Wade", "Ron", "Myles", "Ray", "Shane", "Martin", "Tony", "Toby", "Mark", "Anthony", "Edd", "Tyler", "Zayler", "Maxim", "Taris", "Vex", "Platner", "Brick", "Brock", "Zachariah", "Hunter", "Sawyer", "Sullivan", "Meyer", "Silver", "Brent", "Brandt", "Melvin", "Dice", "Trent", "Chet", "Crack", "Meth", "Baylen", "Bane", "Cal", "Zane", "Nicholas", "Nick", "Darwin", "Ralph", "Ralfy", "Miles", "Logan", "Jake", "Chad", "Brennan", "Slade" }) CollectionAssert.Contains(HoboNames.WhiteFirst, added);
            foreach (string added in new[] { "Owens", "Peters", "Gacy", "Ray", "Anthony", "Maxim", "Platner", "Gray", "Turner", "Allen", "Ryland", "Mercer", "Silver", "Silverman", "Anson", "Mills", "Rissman", "Reznor", "Stevens", "Wellens", "Rogan", "Steckler", "Dawson", "Dickson", "Jones" }) CollectionAssert.Contains(HoboNames.WhiteLast, added);
        }

        /// <summary>A pair of NeverTogether is never one hobo's name, though each of its names still comes up (owner, 2026-12-02).</summary>
        [Test]
        public void NamesKeptApartNeverMeet()
        {
            var firsts = new HashSet<string>();
            var lasts = new HashSet<string>();
            for (int seed = 0; seed < 100000; seed++)
            {
                string name = HoboNames.Of(seed, HoboNames.List.Black);
                int space = name.IndexOf(' ');
                firsts.Add(name.Substring(0, space));
                lasts.Add(name.Substring(space + 1));
                foreach ((string first, string last) in HoboNames.NeverTogether) Assert.AreNotEqual(first + " " + last, name);
            }
            CollectionAssert.Contains(firsts, "Lando");
            CollectionAssert.Contains(lasts, "Calrissian");
        }

        /// <summary>The names the owner added on 2026-12-07 are in their lists (several were first put after a comment, where the game never saw them).</summary>
        [Test]
        public void TheNamesAddedOnTheSeventhOfDecemberAreInTheirLists()
        {
            foreach (string name in new[] { "Kayden", "Todd", "Luke" }) CollectionAssert.Contains(HoboNames.WhiteFirst, name);
            foreach (string name in new[] { "Westfall", "Bergeron", "Way" }) CollectionAssert.Contains(HoboNames.WhiteLast, name);
            foreach (string name in new[] { "Sheck", "Tafari", "Tremani", "Jamari", "DJ", "Tyquan" }) CollectionAssert.Contains(HoboNames.BlackFirst, name);
            foreach (string name in new[] { "Williams", "Lavelle" }) CollectionAssert.Contains(HoboNames.BlackLast, name);
            foreach (string name in new[] { "Le'veon", "Le'vaughn" }) CollectionAssert.Contains(HoboNames.BlackFirst, name);
            CollectionAssert.DoesNotContain(HoboNames.BlackLast, "Deshawn");   // (owner: De’Shawn stays, Deshawn does not)
            foreach (string name in new[] { "Yapoji", "Ichiro" }) CollectionAssert.Contains(HoboNames.AsianFirst, name);
        }

        /// <summary>The Asian names as the owner marked them (2026-12-01): F a first name, L a last, both in either.</summary>
        [Test]
        public void TheAsianNamesAreFirstAndLastAsMarked()
        {
            string[] both = { "Chingus", "Chingy", "Yao", "Fei", "Fujiyoshi", "Ishida", "Lee", "Ichimaru", "Jong", "Ling", "Kaiza", "Kaizen", "Huang", "Cho", "Kazuma", "Kazuto", "Liang" };
            string[] firstOnly = { "Bing", "Shinji", "Issei", "Wan-Li", "Hanate", "Hyundai", "Bang", "Kisuke", "Teruichi", "Ming", "Xing", "Xao", "Lao",
                                   "Lingy", "Han", "Ching", "Ryusuke", "Takeshi", "Sato", "Yoshida", "Kenji", "Seung", "Zhao", "Yong-Li", "Yuuji", "Ken", "Tatsuya", "Wo", "Wei", "Chen", "Zakuto", "Zaku", "Ren", "Zenji", "Kuru", "Zuru", "Zaru", "Izaya", "Toyoda", "Mizuki", "Shao", "Sheng", "Wang", "Kaku", "Wu-Sheng", "Ching-Lao", "Kiro",
                                   "Xi", "Ibiki", "Masashi", "Zhang", "Kazutora", "Donggyu", "Hayato", "Yapoji", "Ichiro" };   // (owner, 2026-12-06 and 12-07, added after the list)
            string[] lastOnly = { "Chung", "Choi", "Chong", "Wong", "Dong", "Nguyen", "Li", "Wu", "Lin", "Lim", "Chang", "Cheng", "Matsuda", "Hoang", "Takemura", "Yang", "Kitazawa", "Jang", "Shing", "Kurosaki", "Hanazaki", "Tanaka", "Lang", "Higa", "Nijiya", "Jiang", "Chow", "Hachimura", "Asano", "Kurokawa", "Shinoda", "Umesada" };
            CollectionAssert.AreEquivalent(both.Concat(firstOnly), HoboNames.AsianFirst);
            CollectionAssert.AreEquivalent(both.Concat(lastOnly), HoboNames.AsianLast);
        }

        /// <summary>The Plastivores' names as the owner marked them (2026-12-08): F a first name, L a last, "Plas" either; never "Plas Plas".</summary>
        [Test]
        public void ThePlastivoresNamesAreFirstAndLastAsMarkedAndNeverTheSameTwice()
        {
            CollectionAssert.AreEquivalent(new[] { "Plasty", "Plas", "Plazzy", "Plastoid", "Plasto", "Plaston" }, HoboNames.PlastivoreFirst);
            CollectionAssert.AreEquivalent(new[] { "Plasterson", "McPlast", "McPlasterson", "Stic", "Plas", "Plastman", "Plasterman" }, HoboNames.PlastivoreLast);
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int seed = 0; seed < 2000; seed++)
            {
                string name = HoboNames.Of(seed, HoboNames.List.Plastivore);
                string[] parts = name.Split(' ');
                CollectionAssert.Contains(HoboNames.PlastivoreFirst, parts[0]);
                CollectionAssert.Contains(HoboNames.PlastivoreLast, parts[1]);
                Assert.AreNotEqual(parts[0], parts[1], name);
                seen.Add(name);
            }
            Assert.AreEqual(6 * 7 - 1, seen.Count, "some first and last names never come up together");
        }

        /// <summary>Owner, 2026-12-01: "it just says hobo above their name until you speak with them then it shows their name".</summary>
        [Test]
        public void OverHisHeadHeIsHoboUntilThisPlayerHasTalkedToHimThenHisName()
        {
            var body = new GameObject("Hobo_2_Pole(Clone)");
            try
            {
                body.AddComponent<NpcPersona>().Settle(4242);
                var talk = body.AddComponent<NpcTalk>();
                talk.Names = HoboNames.List.Black;
                string name = HoboNames.Of(4242, HoboNames.List.Black);
                Assert.AreEqual(name, talk.Name, "the talk does not have his name");
                Assert.AreEqual("Hobo", BodyNames.Of(talk), "his name is over his head before he was talked to");
                talk.Introduced = true;   // as NpcTalker.Talk does
                Assert.AreEqual(name, BodyNames.Of(talk), "talked to, his name is not over his head");
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

#if UNITY_EDITOR
        [Test]
        public void EachLookIsNamedFromItsList()
        {
            HoboNames.List[] expected = { HoboNames.List.White, HoboNames.List.Black, HoboNames.List.Black, HoboNames.List.Black, HoboNames.List.Black, HoboNames.List.White,
                HoboNames.List.Asian, HoboNames.List.Asian, HoboNames.List.Asian, HoboNames.List.White, HoboNames.List.White };
            for (int look = 0; look < HoboKinds.Looks.Length; look++)
            {
                for (int weapon = 0; weapon < HoboKinds.Weapons.Length; weapon++)
                {
                    string name = HoboKinds.PrefabNameOf(look, weapon);
                    foreach (string path in new[] { $"Assets/CityX/Character/Hobos/{name}.prefab", $"Assets/CityX/Character/Hobos/Networked{name}.prefab" })
                    {
                        var talk = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<NpcTalk>();
                        Assert.AreEqual(expected[look], talk.Names, path + " is named from the wrong list -- rebuild the massing scene");
                    }
                }
            }
        }
#endif
    }
}
