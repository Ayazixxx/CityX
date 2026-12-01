namespace CityX.Character
{
    /// <summary>
    /// WHAT A HOBO SAYS (docs/HOBO_TALK.md; the owner's words, 2026-11-27, as written). A tap of E on one: a greeting at random each time.
    /// The player answers "Let's trade" or "Tell me about yourself"; asked about himself, each hobo has one of the stories, picked once for him by
    /// his persona (<see cref="NpcPersona"/>) and kept, the same for every player who asks him.
    /// </summary>
    public static class HoboLines
    {
        public static readonly string[] Greetings =
        {
            "Sup",
            "Yo",
            "What do you want",
            "Sup man",
            "Hey friend",
            "What in God’s name do you want",
            "Im kind of busy right now…",
            "What is it that you want",
            "What’s going on",
            "Greetings",
            "Dude I’m busy right now",
            "Howdy",
            "Wassup",
            "What’s up",
            "Hey friend",
            "Hi friend",
            "Sup dude",
            "What u want",
            "You got any space meth?",
            "Yo you got any space meth?",
            "Ay man you got any space meth?",
            "My dawg I know you got some space meth on you lemme get some.",
        };

        public const string LetsTrade = "Let's trade";
        public const string TellMeAboutYourself = "Tell me about yourself";

        /// <summary>
        /// The story that is a threat: told it, the player can only go on (the triangle), and going on he turns on them (owner, 2026-12-01: "make it so
        /// when a hobo says the line ... he after that when you press next he turns hostile ... and the dialogue window goes away").
        /// </summary>
        public const string Threat = "Why do you even care. you fucking idiot loser. IM GONNA KILL YOU!!!!";

        /// <summary>Whether a line he says ends the talk in a fight.</summary>
        public static bool TurnsHostile(string line) => line == Threat;

        public static readonly string[] Stories =
        {
            "Idk I forgot long ago.",
            "Im like a traveler who fights demons and monsters. Haha no Im just a bum loser. Im gonna kill myself.",
            "I used to be an adventurer like you but then I got aids.",
            "I was an orphan from birth and very bad things happened to me and now I’m here.",
            "I was shot in the face with a machine gun 5 times and didn’t die.",
            "I watched my entire family get murdered right in front of me and I didn’t even cry",
            "I once fought 50 giants and skinned their skin and made a tent that I lived in for years.",
            Threat,
            "Im addicted to space meth.",
            "Im 23 years old and im on drugs and im gay and retarded.",
            "Im like a sketchy guy, you don’t want to mess with me.",
            "Oh I got really into sniffing paint as well as space meth from the people I was hanging around and I just haven’t been able to get back on my feet since, plus its like the end of the world so i’m really not that motivated to get my life together at the moment. I’m just hanging out on the block all day doing space meth all day it’s great.",
            "I was raised in the streets dawg. I’m a real thug street gangster bro you don’t want me mess with me at all one bit.",
            "Don’t worry about it.",
            "That’s none of your business okay. I don’t even know who you are.",
            "I been living here on the streets for over 45 years. I done seen more murders, rapes, killings and dead bodies than you can imagine.",
            "I can’t remember anything since the storm.",
            "I was a sewer dweller for 27 years and I just decided one day do come to the surface and live with these hobos and do space meth.",
            "Don’t even worry about it man.",
            "That is none of your concern.",
        };

        /// <summary>A greeting at random (each tap of E).</summary>
        public static string AnyGreeting(System.Random random) => Greetings[random.Next(Greetings.Length)];

        /// <summary>The story of the hobo whose persona is <paramref name="seed"/>: always the same one for him.</summary>
        public static string StoryOf(int seed) => Stories[NpcPersona.Pick(seed, NpcPersona.StorySalt, Stories.Length)];
    }
}
