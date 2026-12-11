namespace CityX.Character
{
    /// <summary>
    /// WHAT A HOBO IS CALLED (owner, 2026-12-01, with the lists below as written: "make it so the hobos have random names ... the names with F
    /// at the end are first names and the names with L are last names. once with both will be in the raffle for being either but never two of
    /// the same name for first and last name ... make the white names raffled for the white hobos and the black names for the black ones").
    /// A first and a last name of his look's list, picked by his persona (<see cref="NpcPersona"/>), so every machine calls him the same.
    /// </summary>
    public static class HoboNames
    {
        public enum List
        {
            None,
            Black,
            White,
            Asian,
            Plastivore,
        }

        public const int FirstSalt = 0x1f57, LastSalt = 0x1a57;

        public static readonly string[] BlackFirst =
        {
            "Quandale", "Deandre", "Trevon", "Von", "Tyrone", "Daquarious", "Devonte", "Tyrell", "Briggs", "Brian", "Vance", "Darnell", "Darius",
            "Darryl", "Marcus", "Jalen", "Jaden", "Chris", "Christopher", "Antwon", "Andre", "Anthony", "Keith", "Zander", "Kayden", "Daquan",
            "Tyrese", "De’Shawn", "Jermaine", "Latrell", "Raheem", "Jamal", "Xavier", "Tyreseon", "Devinar", "Malika", "Tay", "Zaylen", "Zay",
            "Jesse", "Martin", "Tyreek", "Dre", "Dre'Quan", "Demarcus", "Shawn",
            "Shantrell", "Travis", "Antwaine", "Ben", "Marley", "Olajide", "Denzel", "Amari", "Lamar", "Jordan",
            "Wade", "Mark", "Leland", "Desmond", "Trayvon", "Ray", "Dayvon", "Zayler", "Maxim", "Taris", "Vex", "Platner", "Brick", "Brock", "Barack", "Usain", "Mike", "Zachariah", "Meyer", "Brent", "Jerome", "Kelz", "Kyshawn", "Patrice", "Dice", "Trent", "Chet", "Crack", "Meth", "Lean", "Izaya", "Bane", "Cal", "Pierce", "Shane", "Darwin", "Ralph", "Ralfy", "Miles", "Lando", "Tariq", "Slade", "Ceej", "Sheck", "Tafari", "Tremani", "Jamari", "DJ", "Tyquan", "Le'veon", "Le'vaughn",   // (owner, 2026-12-01, added after the list; Chris already was on it)
        };

        public static readonly string[] BlackLast =
        {
            "Von", "Briggs", "Black", "Vance", "Marcus", "Johnson", "Brown", "Carter", "Evans", "Bryant", "Jackson", "Zander", "Voss", "De’Shawn",
            "Harper", "Kane", "Kapri", "Chambers", "Anthony", "Maxim", "Platner", "Mills", "Stevens", "Wellens", "Smith", "Coleman", "Cash", "Freeman", "Franklin", "Washington", "Dawson", "Calrissian", "Jones", "Williams", "Lavelle",   // (no "Steel": owner, 2026-12-01, "get rid of steel thats a bad last name")
        };

        public static readonly string[] WhiteFirst =
        {
            "Zach", "Zachary", "Zander", "Russel", "Roy", "Bob", "Evan", "Calvin", "Brett", "Phillup", "Phill", "Dan", "Ian", "Ryan", "Vance",
            "Lance", "Landon", "Brandon", "Stan", "Will", "Brian", "Arnold", "Matt", "Matthew", "John", "Andy", "Andrew", "Drew", "Ethan", "Jesse",
            "Mike", "Michael", "Jay", "Jason", "Pete", "Alex", "Max", "Jeff", "Ned", "Larry", "Bryce", "Mitchell", "Scott", "Cole", "Dreyer",
            "Coker", "Alan", "Chris", "Christopher", "Anthony",
            "Sean", "Travis", "Owen", "Bill", "Kyle", "Paul", "Ben", "Richard", "Duncan", "James", "Nathan", "Rick",
            "Wade", "Ron", "Myles", "Ray", "Shane", "Martin", "Tony", "Toby", "Mark", "Edd", "Tyler", "Zayler", "Maxim", "Taris", "Vex", "Platner", "Brick", "Brock", "Zachariah", "Hunter", "Sawyer", "Sullivan", "Meyer", "Silver", "Brent", "Brandt", "Melvin", "Dice", "Trent", "Chet", "Crack", "Meth", "Baylen", "Bane", "Cal", "Zane", "Nicholas", "Nick", "Darwin", "Ralph", "Ralfy", "Miles", "Logan", "Jake", "Chad", "Brennan", "Slade", "Kayden", "Todd", "Luke",   // (owner, 2026-12-01, added after the list)
        };

        public static readonly string[] WhiteLast =
        {
            "Zander", "Harper", "Evans", "Bobson", "White", "Mayhew", "Cress", "Vance", "Lance", "Manson", "Hyde", "Smith", "Johnson", "Anderson",
            "Cash", "Payne", "Jay", "Hall", "Mitchell", "Scott", "Coleman", "Grey", "Dreyer", "Coker", "Murphy", "Henderson",
            "Owens", "Peters", "Gacy", "Ray", "Anthony", "Maxim", "Platner", "Gray", "Turner", "Allen", "Ryland", "Mercer", "Silver", "Silverman", "Anson", "Mills", "Rissman", "Reznor", "Stevens", "Wellens", "Rogan", "Steckler", "Dawson", "Dickson", "Jones", "Westfall", "Bergeron", "Way",   // (owner, 2026-12-01, added after the list)
        };

        /// <summary>The Asian hobos' (owner, 2026-12-01: "make their names randomized from this list. same F L code").</summary>
        public static readonly string[] AsianFirst =
        {
            "Chingus", "Chingy", "Yao", "Fei", "Bing", "Fujiyoshi", "Shinji", "Ishida", "Issei", "Wan-Li", "Lee", "Hanate", "Hyundai", "Bang",
            "Kisuke", "Ichimaru", "Teruichi", "Jong", "Ming", "Xing", "Xao", "Lao", "Ling", "Lingy", "Han", "Ching", "Kaiza", "Kaizen", "Ryusuke",
            "Takeshi", "Sato", "Yoshida", "Kenji", "Huang", "Cho", "Seung", "Zhao", "Kazuma", "Yong-Li", "Yuuji", "Ken", "Tatsuya", "Wo", "Wei", "Liang", "Chen", "Kazuto", "Zakuto", "Zaku", "Ren", "Zenji", "Kuru", "Zuru", "Zaru", "Izaya", "Toyoda", "Mizuki", "Shao", "Sheng", "Wang", "Kaku", "Wu-Sheng", "Ching-Lao", "Kiro", "Xi", "Ibiki", "Masashi", "Zhang", "Kazutora", "Donggyu", "Hayato", "Yapoji", "Ichiro",
        };

        public static readonly string[] AsianLast =
        {
            "Chingus", "Chingy", "Chung", "Choi", "Yao", "Fei", "Fujiyoshi", "Ishida", "Lee", "Chong", "Wong", "Dong", "Ichimaru", "Jong", "Ling",
            "Nguyen", "Kaiza", "Kaizen", "Li", "Huang", "Wu", "Lin", "Cho", "Lim", "Chang", "Cheng", "Matsuda", "Hoang", "Kazuma", "Takemura", "Yang", "Kitazawa", "Jang", "Shing", "Kazuto", "Kurosaki", "Hanazaki", "Tanaka", "Lang", "Higa", "Nijiya", "Jiang", "Liang", "Chow", "Hachimura", "Asano", "Kurokawa", "Shinoda", "Umesada",
        };

        /// <summary>
        /// The Plastivores' (docs/GAME_DESIGN.md "Plastivores"; owner, 2026-12-08: "here are the plastic names list", the same F and L code;
        /// "Plas" is marked both, and "Plazzy" came with its F on the line after it).
        /// </summary>
        public static readonly string[] PlastivoreFirst = { "Plasty", "Plas", "Plazzy", "Plastoid", "Plasto", "Plaston" };

        public static readonly string[] PlastivoreLast = { "Plasterson", "McPlast", "McPlasterson", "Stic", "Plas", "Plastman", "Plasterman" };

        /// <summary>First and last names never given together: someone else's character (owner, 2026-12-02: "Block the pair").</summary>
        public static readonly (string First, string Last)[] NeverTogether = { ("Lando", "Calrissian") };

        private static bool MayGoTogether(string first, string last) => first != last && System.Array.IndexOf(NeverTogether, (first, last)) < 0;

        /// <summary>"First Last" for the hobo whose persona is <paramref name="seed"/>, from <paramref name="list"/>; never the same name twice.</summary>
        public static string Of(int seed, List list)
        {
            if (list == List.None)
            {
                return string.Empty;
            }
            string[] firsts = list == List.Black ? BlackFirst : list == List.Asian ? AsianFirst : list == List.Plastivore ? PlastivoreFirst : WhiteFirst;
            string[] lasts = list == List.Black ? BlackLast : list == List.Asian ? AsianLast : list == List.Plastivore ? PlastivoreLast : WhiteLast;
            string first = firsts[NpcPersona.Pick(seed, FirstSalt, firsts.Length)];
            int last = NpcPersona.Pick(seed, LastSalt, lasts.Length);
            while (!MayGoTogether(first, lasts[last]))
            {
                last = (last + 1) % lasts.Length;
            }
            return first + " " + lasts[last];
        }
    }
}
