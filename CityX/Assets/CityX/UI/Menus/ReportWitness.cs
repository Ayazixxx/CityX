using CityX.Character;
using CityX.Core;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// Keeps <see cref="ThingsMet"/> for a report (docs/REPORTS.md): once a second, in a shared world, the other players within sight
    /// (NetworkedPlayerIdentity.ViewRadius), the printed shirts they wear and the graffiti near by. On the pause menu, which is always there;
    /// nothing is sent.
    /// </summary>
    public sealed class ReportWitness : MonoBehaviour
    {
        public const float LookEverySeconds = 1.0f;
        public const float GraffitiWithinMetres = 40.0f;

        private float _lookIn;

        public ThingsMet Met { get; } = new ThingsMet();

        private void Update()
        {
            _lookIn -= Time.unscaledDeltaTime;
            if (_lookIn > 0.0f || ReportNetwork.Active == null || !ReportNetwork.Active.CanReport)
            {
                return;
            }
            _lookIn = LookEverySeconds;
            LookRound(LocalPlayerBody.Current, Time.unscaledTimeAsDouble);
        }

        public void LookRound(GameObject me, double now)
        {
            if (me == null)
            {
                return;
            }
            Vector3 at = me.transform.position;
            int mine = SessionBodies.IdOf(me);
            Met.BeginLooking();
            foreach (PlayerInputReader reader in PlayerBodies.Everyone())
            {
                if (reader == null || reader.gameObject == me || reader.GetComponent<NetworkedPlayerIdentity>() == null)
                {
                    continue;
                }
                float metres = Vector3.Distance(at, reader.transform.position);
                if (metres > NetworkedPlayerIdentity.ViewRadius)
                {
                    continue;
                }
                int body = SessionBodies.IdOf(reader.gameObject);
                if (body == mine)
                {
                    continue;   // (this machine's own body under another machine's copy: the same player)
                }
                string name = BodyNames.Of(reader);
                Met.See(ReportKind.Cheating, name, body, null, metres, now);
                if (reader.TryGetComponent(out NetworkedEquipmentSync worn))
                {
                    foreach (string shown in worn.ShownItemIds)
                    {
                        Inventory.ShownDesign(shown, out string design);
                        if (design.Length > 0 && !HiddenPictures.Has(HiddenPictures.Shirt(design)))   // (one already reported is not listed again)
                        {
                            Met.See(ReportKind.Shirt, name, body, design, metres, now);
                        }
                    }
                }
            }
            foreach (GraffitiPiece piece in GraffitiWall.All())
            {
                float metres = Vector3.Distance(at, piece.Centre);
                if (metres <= GraffitiWithinMetres && !HiddenPictures.Has(HiddenPictures.Graffiti(piece.Id)))
                {
                    Met.See(ReportKind.Graffiti, string.Empty, -1, piece.Id.ToString(), metres, now);
                }
            }
        }
    }
}
