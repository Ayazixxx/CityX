using System.Globalization;
using System.Text;

namespace CityX.Items
{
    /// <summary>
    /// ONE THING SOMEBODY CARRIES, AS TEXT (docs/HOBO_TALK.md): its id and, only where it has one, its state after it ("glass_bottle~d1",
    /// "ak47~a12,60", "t_shirt~p0f3c..."). Traded or taken off a body it is handed over as it was: a broken bottle stays broken, a gun keeps its rounds
    /// and a printed shirt its print. A thing with no state is its id alone.
    /// </summary>
    public static class ItemToken
    {
        private const char Mark = '~';

        public static string Write(string itemId, ItemInstanceData data = default)
        {
            var token = new StringBuilder(itemId);
            if (data.HasDurability && data.Durability != 0)   // (0 is as it comes: a whole bottle)
            {
                token.Append(Mark).Append('d').Append(data.Durability.ToString(CultureInfo.InvariantCulture));
            }
            if (data.HasAmmo)
            {
                token.Append(Mark).Append('a').Append(data.Magazine.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(data.Reserve.ToString(CultureInfo.InvariantCulture));
            }
            if (data.HasContents)
            {
                token.Append(Mark).Append('c').Append(data.Contents.ToString("R", CultureInfo.InvariantCulture));
            }
            if (data.HasDesign)
            {
                token.Append(Mark).Append('p').Append(data.DesignId);
            }
            return token.ToString();
        }

        public static string IdOf(string token)
        {
            int mark = token != null ? token.IndexOf(Mark) : -1;
            return mark < 0 ? token : token.Substring(0, mark);
        }

        /// <summary>Its state; none for a plain id, and for anything that does not read.</summary>
        public static ItemInstanceData DataOf(string token) => TryRead(token, out _, out ItemInstanceData data) ? data : ItemInstanceData.None;

        /// <summary>False for text nothing here wrote (a server is sent these by its players).</summary>
        public static bool TryRead(string token, out string itemId, out ItemInstanceData data)
        {
            data = ItemInstanceData.None;
            itemId = null;
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }
            string[] parts = token.Split(Mark);
            itemId = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                if (parts[i].Length < 2 || !ReadPart(parts[i][0], parts[i].Substring(1), ref data))
                {
                    data = ItemInstanceData.None;
                    return false;
                }
            }
            return true;
        }

        private static bool ReadPart(char kind, string value, ref ItemInstanceData data)
        {
            switch (kind)
            {
                case 'd':
                    data.HasDurability = true;
                    return Whole(value, out data.Durability);
                case 'a':
                    data.HasAmmo = true;
                    int comma = value.IndexOf(',');
                    return comma > 0 && Whole(value.Substring(0, comma), out data.Magazine) && Whole(value.Substring(comma + 1), out data.Reserve);
                case 'c':
                    data.HasContents = true;
                    return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out data.Contents);
                case 'p':
                    data.DesignId = value;
                    return true;
                default:
                    return false;
            }
        }

        private static bool Whole(string value, out int number) => int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);

        /// <summary>What a window calls it: its name, and what there is to say of its state.</summary>
        public static string NameOf(string token)
        {
            TryRead(token, out string itemId, out ItemInstanceData data);
            string name = itemId != null && ItemRegistry.TryGet(itemId, out ItemDefinition definition) ? definition.DisplayName : itemId ?? string.Empty;
            if (data.HasDurability && data.Durability > 0 && GlassBottleKinds.IsBottle(itemId))
            {
                name += data.Durability == 1 ? " (broken)" : " (neck)";
            }
            return data.HasDesign ? name + " (printed)" : name;
        }
    }
}
