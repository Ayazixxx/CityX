using System.Collections.Generic;
using UnityEngine;

namespace CityX.UI
{
    /// <summary>
    /// How an item's icon is posed and framed (docs/ITEM_ICONS.md), pure so it is tested without a scene: a held thing lies along the picture's
    /// diagonal, its broad side to the camera; the camera stands just far enough off that every point of it is in the square; the item is cut
    /// out of its backdrop by photographing it on black and on white.
    /// </summary>
    public static class ItemIconFraming
    {
        /// <summary>Room left round the item, as a share of the picture's half-width.</summary>
        public const float Margin = 0.08f;

        /// <summary>A pixel is the item's where it covers at least this much of it (pixel art: no half-seen pixels).</summary>
        public const float SolidFrom = 0.5f;

        /// <summary>
        /// The item's turn in the camera's own axes (x right, y up, z away from the camera) for a thing <paramref name="size"/> big along its own
        /// axes: its longest axis up and to the right along the diagonal, its next longest up and to the left, its thinnest toward or away from
        /// the camera. A sword shows the flat of its blade point up-right, a pistol its side with the grip down.
        /// </summary>
        public static Quaternion AlongTheDiagonal(Vector3 size)
        {
            int longest = 0, thinnest = 0;
            for (int axis = 1; axis < 3; axis++)
            {
                if (size[axis] > size[longest]) longest = axis;
                if (size[axis] <= size[thinnest]) thinnest = axis;
            }
            int middle = 3 - longest - thinnest;

            Vector3 diagonal = new Vector3(1.0f, 1.0f, 0.0f).normalized;
            Vector3 across = new Vector3(-1.0f, 1.0f, 0.0f).normalized;
            // Right-handed: the thinnest axis goes where the longest crossed with the middle one goes, so nothing is mirrored.
            Vector3 longestAxis = Vector3.zero, middleAxis = Vector3.zero;
            longestAxis[longest] = 1.0f;
            middleAxis[middle] = 1.0f;
            float handed = Vector3.Dot(Vector3.Cross(longestAxis, middleAxis), Axis(thinnest));
            Vector3 depth = Vector3.Cross(diagonal, across) * handed;

            var images = new Vector3[3];
            images[longest] = diagonal;
            images[middle] = across;
            images[thinnest] = depth;
            return Quaternion.LookRotation(images[2], images[1]);
        }

        private static Vector3 Axis(int axis)
        {
            Vector3 unit = Vector3.zero;
            unit[axis] = 1.0f;
            return unit;
        }

        /// <summary>The side a worn thing is photographed from.</summary>
        public enum Side
        {
            Front,
            Back,
            Right,
        }

        /// <summary>A pair (shoes, gloves) leaves at least this much of the body's middle bare, in metres either side of it.</summary>
        public const float PairGap = 0.06f;

        /// <summary>A thing worn this far behind the body's middle on average (a cape) is photographed from behind.</summary>
        public const float BehindDepth = 0.05f;

        /// <summary>A garment is seen from a little above level (as the hair icons).</summary>
        public const float WornElevationDegrees = 10.0f;

        /// <summary>
        /// Where a worn thing is seen from, from its <paramref name="points"/> on a body standing at the origin facing +z: a pair, nothing of it on
        /// the body's middle, by its right one from that side (both, far apart, were specks); a thing hanging behind (a cape) from behind; the rest
        /// from the front.
        /// </summary>
        public static Side WornFrom(IReadOnlyList<Vector3> points)
        {
            bool left = false, right = false, middle = false;
            float depth = 0.0f;
            foreach (Vector3 point in points)
            {
                middle |= Mathf.Abs(point.x) < PairGap;
                left |= point.x < 0.0f;
                right |= point.x > 0.0f;
                depth += point.z;
            }
            if (left && right && !middle)
            {
                return Side.Right;
            }
            return points.Count > 0 && depth / points.Count < -BehindDepth ? Side.Back : Side.Front;
        }

        /// <summary>The camera's turn to see a body facing +z from <paramref name="side"/>.</summary>
        public static Quaternion WornView(Side side) =>
            Quaternion.Euler(WornElevationDegrees, side == Side.Front ? 180.0f : side == Side.Back ? 0.0f : -90.0f, 0.0f);

        /// <summary>
        /// Where a camera turned <paramref name="view"/> stands to see every one of <paramref name="points"/> inside a square picture
        /// <paramref name="fieldOfView"/> degrees across, centred on them, with <see cref="Margin"/> round them.
        /// </summary>
        public static Vector3 Stand(IReadOnlyList<Vector3> points, Quaternion view, float fieldOfView)
        {
            Vector3 right = view * Vector3.right, up = view * Vector3.up, forward = view * Vector3.forward;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (Vector3 point in points)
            {
                float x = Vector3.Dot(point, right), y = Vector3.Dot(point, up), z = Vector3.Dot(point, forward);
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                minZ = Mathf.Min(minZ, z); maxZ = Mathf.Max(maxZ, z);
            }
            Vector3 centre = right * ((minX + maxX) * 0.5f) + up * ((minY + maxY) * 0.5f) + forward * ((minZ + maxZ) * 0.5f);
            float reach = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) * (1.0f - Margin);
            float distance = 0.0f;
            foreach (Vector3 point in points)
            {
                Vector3 offset = point - centre;
                float across = Mathf.Max(Mathf.Abs(Vector3.Dot(offset, right)), Mathf.Abs(Vector3.Dot(offset, up)));
                distance = Mathf.Max(distance, across / reach - Vector3.Dot(offset, forward));
            }
            return centre - forward * distance;
        }

        /// <summary>
        /// The item's own pixel, from the same picture taken on a black and on a white backdrop: how much of the pixel it covers is how little the
        /// backdrop shows through, and its colour is what is left of the black picture once that is taken out. Solid or see-through, nothing between.
        /// </summary>
        public static Color CutOut(Color onBlack, Color onWhite)
        {
            float backdrop = ((onWhite.r - onBlack.r) + (onWhite.g - onBlack.g) + (onWhite.b - onBlack.b)) / 3.0f;
            float cover = Mathf.Clamp01(1.0f - backdrop);
            if (cover < SolidFrom)
            {
                return Color.clear;
            }
            return new Color(Mathf.Clamp01(onBlack.r / cover), Mathf.Clamp01(onBlack.g / cover), Mathf.Clamp01(onBlack.b / cover), 1.0f);
        }
    }
}
