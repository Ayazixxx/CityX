using CityX.Character;
using CityX.View;
using CityX.World;
using CityX.World.Plan;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// WHAT STANDS OUT OF DOORS IS THE PLAYER'S SIZE (owner, 2026-12-10: "make all the furniture, chairs, tables, tents, etc. make it all
    /// proportionately sized compaired to our playermodel's size. right now a lot of these objects im encountering feel a bit small"):
    /// drawn at life size and grown about its foot (OpenPropSizes), a seat is at this body's knee, a table over its hip, an umbrella
    /// and a pergola over its head, a tent long enough to lie in; and the room a thing is given on the ground grows with it.
    /// </summary>
    public sealed class OpenPropSizesTests
    {
        /// <summary>A thing as the city draws it, grown as the city grows it: its lowest and highest points, and how far it reaches from its foot along the ground.</summary>
        private static (float Top, float Reach) Drawn(OpenProp kind, System.Action<MeshBuffer> draw)
        {
            var buffer = new MeshBuffer();
            draw(buffer);
            CityProps.Grow(buffer, 0, Vector3.zero, (float)OpenPropSizes.Of(kind));
            float top = 0.0f, reach = 0.0f;
            foreach (Vector3 v in buffer.Vertices)
            {
                top = Mathf.Max(top, v.y);
                reach = Mathf.Max(reach, new Vector2(v.x, v.z).magnitude);
            }
            return (top, reach);
        }

        [Test]
        public void SeatsTablesShelterAndWhatIsStackedAreThePlayersSize()
        {
            float head = BodyRig.StandingHeight, hip = BodyRig.HipY;
            Assert.AreEqual(2.6f, head, 0.05f);

            // A cafe's chair: its back's top is the highest of it; its seat (0.48 at life size) comes to this body's knee.
            (float chairTop, _) = Drawn(OpenProp.Chair, b => CityProps.AddChair(b, 0, 0, 0, 1, 0, 3, false));
            Assert.Greater(chairTop, 1.2f, "a cafe chair's back does not reach this body's back");
            Assert.AreEqual(0.64f, 0.46f * (float)OpenPropSizes.Of(OpenProp.Chair), 0.06f, "a cafe chair's seat is not at this body's knee (the indoor chair's is 0.64)");

            // The umbrella over its table: over the head, rim and all (the rim is 0.45 under the top at life size).
            (float umbrella, _) = Drawn(OpenProp.UmbrellaTable, b => CityProps.AddUmbrellaTable(b, 0, 0, 0, 1, 0, 3, false));
            Assert.Greater(umbrella - 0.45f * (float)OpenPropSizes.Of(OpenProp.UmbrellaTable), head, "the umbrella's rim hangs under the player's head");
            Assert.Greater(0.78f * (float)OpenPropSizes.Of(OpenProp.UmbrellaTable), hip, "a cafe table's top is under this body's hip");

            (float picnic, _) = Drawn(OpenProp.PicnicTable, b => CityProps.AddPicnicTable(b, 0, 0, 0, 1, 0));
            Assert.Greater(picnic, hip, "a picnic table's top is under this body's hip");
            Assert.Less(picnic, hip + 0.3f);

            // A tent: longer than the body lying, and high enough to sit up in.
            (float ridge, float tentReach) = Drawn(OpenProp.Tent, b => CityProps.AddTent(b, 0, 0, 0, 1, 0, 3));
            Assert.Greater(1.3f * 2.0f * (float)OpenPropSizes.Of(OpenProp.Tent), head + 0.6f, "a tent is no longer than the body lying in it");
            Assert.Greater(ridge, 1.8f, "the body cannot sit up in a tent");
            Assert.Greater(tentReach, 1.8f);

            (float pergola, _) = Drawn(OpenProp.Pergola, b => CityProps.AddPergola(b, 0, 0, 0, 1, 0));
            Assert.Greater(pergola - 0.2f, head + 0.6f, "a pergola's slats are hardly over the player's head");

            (float dumpster, _) = Drawn(OpenProp.Dumpster, b => CityProps.AddDumpster(b, 0, 0, 0, 1, 0, 2));
            Assert.Greater(dumpster, 1.6f, "a dumpster is hip high");
            (float barrel, _) = Drawn(OpenProp.Barrel, b => CityProps.AddBarrel(b, 0, 0, 0, 2));
            Assert.AreEqual(1.2f, barrel, 0.08f, "an oil drum out of doors is not the size of one indoors (1.2 m)");

            // What was made to the player's size already, or is drawn to the room it is given, is left alone.
            foreach (OpenProp asItIs in new[] { OpenProp.Bench, OpenProp.Bin, OpenProp.Kiosk, OpenProp.Planter, OpenProp.Fountain, OpenProp.Hoarding, OpenProp.Tower, OpenProp.Rubble })
            {
                Assert.AreEqual(1.0, OpenPropSizes.Of(asItIs), $"{asItIs} is grown");
            }
        }

        [Test]
        public void TheRoomAThingIsGivenOnTheGroundGrowsWithIt()
        {
            var tent = new OpenPiece(OpenProp.Tent, new Vec2(0, 0), new Vec2(1, 0), 1.3, 1.0, 1);
            Assert.AreEqual(1.3 * OpenPropSizes.Shelter, tent.HalfX, 1e-9);
            Assert.AreEqual(1.0 * OpenPropSizes.Shelter, tent.HalfZ, 1e-9);
            var bench = new OpenPiece(OpenProp.Bench, new Vec2(0, 0), new Vec2(1, 0), 1.1, 0.3, 1);
            Assert.AreEqual(1.1, bench.HalfX, 1e-9, "a park bench's room changed: it is not grown");

            // And it covers the thing as drawn: nothing of a grown tent or cafe set stands outside its capsule by more than a hand.
            foreach ((OpenProp kind, double halfX, double halfZ, System.Action<MeshBuffer> draw) in new (OpenProp, double, double, System.Action<MeshBuffer>)[]
            {
                (OpenProp.Tent, 1.3, 1.0, b => CityProps.AddTent(b, 0, 0, 0, 1, 0, 3)),
                (OpenProp.UmbrellaTable, 1.1, 1.1, b => CityProps.AddUmbrellaTable(b, 0, 0, 0, 1, 0, 3, false)),
                (OpenProp.Dumpster, 1.0, 0.6, b => CityProps.AddDumpster(b, 0, 0, 0, 1, 0, 2)),
            })
            {
                var piece = new OpenPiece(kind, new Vec2(0, 0), new Vec2(1, 0), halfX, halfZ, 1);
                var buffer = new MeshBuffer();
                draw(buffer);
                CityProps.Grow(buffer, 0, Vector3.zero, (float)OpenPropSizes.Of(kind));
                foreach (Vector3 v in buffer.Vertices)
                {
                    if (v.y > 1.9f) continue;   // (an umbrella's canopy is over heads: nobody walks into it)
                    Assert.Less(piece.Distance(new Vec2(v.x, v.z)), 0.35, $"{kind}: part of it stands outside the room it is given");
                }
            }
        }
    }
}
