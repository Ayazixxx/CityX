using System.Collections.Generic;

namespace CityX.Character
{
    /// <summary>
    /// SEVERAL THINGS PUT ON AT ONCE (a hobo dressed as he is spawned; docs/PERFORMANCE.md): what is made of all that is worn together (the clothes as one
    /// mesh, the skin without what they hide) is made when the last of them is on, instead of again with each. <see cref="Begin"/>, dress him,
    /// <see cref="End"/>, whatever happens in between.
    /// </summary>
    public static class OutfitChange
    {
        /// <summary>Something made of all that is worn.</summary>
        public interface IMadeOfAllWorn
        {
            void Make();
        }

        private static readonly List<IMadeOfAllWorn> Waiting = new List<IMadeOfAllWorn>();
        private static int _open;

        public static void Begin() => _open++;

        public static void End()
        {
            if (--_open == 0)
            {
                CatchUp();
            }
        }

        /// <summary>In the middle of a change, <paramref name="made"/> waits for its end; else false: make it now.</summary>
        public static bool Waits(IMadeOfAllWorn made)
        {
            if (_open == 0)
            {
                return false;
            }
            if (!Waiting.Contains(made))
            {
                Waiting.Add(made);
            }
            return true;
        }

        /// <summary>Makes what waits now: for a garment that goes by what is drawn as it is put on (HoodedCloak).</summary>
        public static void CatchUp()
        {
            while (Waiting.Count > 0)
            {
                IMadeOfAllWorn made = Waiting[0];
                Waiting.RemoveAt(0);
                if (!(made is UnityEngine.Object wearer) || wearer != null)
                {
                    made.Make();
                }
            }
        }
    }
}
