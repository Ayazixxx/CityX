using System.Collections.Generic;
using CityX.UI;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The item icons' pose and framing (docs/ITEM_ICONS.md): a long thing lies along the diagonal, its broad side to the camera and unmirrored;
    /// the camera stands where every point is inside the picture with room round it; the item is cut out of a black and a white backdrop.
    /// </summary>
    public class ItemIconFramingTests
    {
        private const float FieldOfView = 20.0f;

        [Test]
        public void ALongThingLiesUpAndRightAlongTheDiagonalItsBroadSideToTheCamera()
        {
            // A sword: long along its own y, broad along x, thin along z.
            Quaternion turn = ItemIconFraming.AlongTheDiagonal(new Vector3(0.1f, 1.2f, 0.02f));
            Vector3 blade = turn * Vector3.up;
            Assert.Greater(blade.x, 0.7f, "the long axis does not run to the right");
            Assert.Greater(blade.y, 0.7f, "the long axis does not run up");
            Assert.AreEqual(1.0f, Mathf.Abs((turn * Vector3.forward).z), 1e-4f, "the thin side, not the broad one, faces the camera");
            // A pistol: long along z (the barrel), its height along y: the grip side stays up-left of the barrel, so it is not upside down.
            Quaternion gun = ItemIconFraming.AlongTheDiagonal(new Vector3(0.04f, 0.15f, 0.25f));
            Vector3 top = gun * Vector3.up;
            Assert.Greater(top.y, 0.5f, "the gun's top does not point up");
            Assert.Less(top.x, -0.5f, "the gun's top does not lean left, across the barrel");
        }

        [Test]
        public void WhicheverWayAThingIsBuiltItsLongAndBroadSidesGoWhereTheyShould()
        {
            Vector3 diagonal = new Vector3(1.0f, 1.0f, 0.0f).normalized, across = new Vector3(-1.0f, 1.0f, 0.0f).normalized;
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            foreach (Vector3 size in new[] { new Vector3(1, 2, 3), new Vector3(3, 2, 1), new Vector3(2, 3, 1), new Vector3(1, 3, 2), new Vector3(2, 1, 3), new Vector3(3, 1, 2) })
            {
                Quaternion turn = ItemIconFraming.AlongTheDiagonal(size);
                int longest = size.x == 3 ? 0 : size.y == 3 ? 1 : 2, middle = size.x == 2 ? 0 : size.y == 2 ? 1 : 2;
                // A turn that had to mirror the thing to fit would send one of these the wrong way.
                Assert.AreEqual(1.0f, Vector3.Dot(turn * axes[longest], diagonal), 1e-4f, $"{size}: the long side is not along the diagonal");
                Assert.AreEqual(1.0f, Vector3.Dot(turn * axes[middle], across), 1e-4f, $"{size}: the broad side is not across it");
            }
        }

        [Test]
        public void EveryPointIsInThePictureWithRoomRoundIt()
        {
            var points = new List<Vector3>();
            for (int i = 0; i < 8; i++)
            {
                points.Add(new Vector3((i & 1) == 0 ? -0.4f : 0.6f, (i & 2) == 0 ? 0.1f : 1.9f, (i & 4) == 0 ? -0.2f : 0.3f));
            }
            Quaternion view = Quaternion.Euler(10.0f, 180.0f, 0.0f);
            Vector3 stand = ItemIconFraming.Stand(points, view, FieldOfView);
            float tan = Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            float widest = 0.0f;
            foreach (Vector3 point in points)
            {
                Vector3 local = Quaternion.Inverse(view) * (point - stand);
                Assert.Greater(local.z, 0.0f, "a point is behind the camera");
                float across = Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.y)) / (local.z * tan);
                Assert.LessOrEqual(across, 1.0f - ItemIconFraming.Margin + 1e-3f, "a point is outside the picture or in its margin");
                widest = Mathf.Max(widest, across);
            }
            Assert.Greater(widest, 0.85f, "the camera stands further off than it needs to: the item is small in the picture");
        }

        [Test]
        public void APairIsSeenByItsRightOneACapeFromBehindTheRestFromTheFront()
        {
            var shoes = new List<Vector3> { new Vector3(-0.15f, 0.05f, 0.1f), new Vector3(-0.1f, 0.1f, -0.05f), new Vector3(0.1f, 0.05f, 0.1f), new Vector3(0.15f, 0.1f, -0.05f) };
            Assert.AreEqual(ItemIconFraming.Side.Right, ItemIconFraming.WornFrom(shoes), "a pair of shoes is not seen by one of them");
            var cape = new List<Vector3> { new Vector3(-0.3f, 2.0f, -0.15f), new Vector3(0.3f, 2.0f, -0.15f), new Vector3(0.0f, 1.0f, -0.25f) };
            Assert.AreEqual(ItemIconFraming.Side.Back, ItemIconFraming.WornFrom(cape), "a cape is not seen from behind");
            var shirt = new List<Vector3> { new Vector3(-0.3f, 1.8f, 0.1f), new Vector3(0.3f, 1.8f, 0.1f), new Vector3(0.0f, 1.3f, -0.1f), new Vector3(0.0f, 1.3f, 0.12f) };
            Assert.AreEqual(ItemIconFraming.Side.Front, ItemIconFraming.WornFrom(shirt), "a shirt is not seen from the front");
            Vector3 frontView = ItemIconFraming.WornView(ItemIconFraming.Side.Front) * Vector3.forward;
            Vector3 rightView = ItemIconFraming.WornView(ItemIconFraming.Side.Right) * Vector3.forward;
            Assert.Less(frontView.z, -0.9f, "the front view does not look at the body's front (it faces +z)");
            Assert.Less(rightView.x, -0.9f, "the right view does not look at the body's right side from it");
        }

        [Test]
        public void TheItemIsCutOutOfItsBackdrop()
        {
            Color red = new Color(0.8f, 0.1f, 0.1f, 1.0f);
            Assert.AreEqual(red, ItemIconFraming.CutOut(red, red), "a pixel the item covers is not its own colour");
            Assert.AreEqual(Color.clear, ItemIconFraming.CutOut(Color.black, Color.white), "the bare backdrop is not see-through");
            Color half = ItemIconFraming.CutOut(red * 0.75f, red * 0.75f + new Color(0.25f, 0.25f, 0.25f));
            Assert.AreEqual(1.0f, half.a, "a pixel three quarters covered is not solid");
            Assert.AreEqual(red.r, half.r, 1e-3f, "a pixel three quarters covered is not the item's colour");
        }
    }
}
