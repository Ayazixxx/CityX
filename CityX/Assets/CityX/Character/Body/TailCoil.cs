using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// The way a lizard's tail lies when it is held before a crouched body as a shield (TailShield): from the hips round its left side, clear of the arm and the
    /// knees, then across the front and rising, under a gun held in both hands. In the body's frame about the ground below its hips: x right, y up, z ahead,
    /// metres on the body at its built height. Pure; TailSway lays the bones along it.
    /// </summary>
    public static class TailCoil
    {
        /// <summary>How far from the hips it passes behind, at the side and ahead.</summary>
        private const float Behind = 0.30f, Beside = 0.54f, Ahead = 0.70f;

        /// <summary>How high it is at the side, straight ahead, and at the end of its way; a spent tail sags by as much of it as <see cref="Sag"/>.</summary>
        private const float HeightBeside = 0.62f, HeightAhead = 0.82f, HeightAtEnd = 0.88f, Sag = 0.35f;

        /// <summary>How far round its end can be, degrees from straight behind: past straight ahead (180), over to the right.</summary>
        public const float MostRound = 250.0f;

        /// <summary>How far a blow knocks it in toward the body, at its front.</summary>
        private const float KnockedIn = 0.12f;

        /// <summary>The place <paramref name="round"/> degrees round from straight behind, for a root <paramref name="rootHeight"/> up, with <paramref name="left"/> of it left and knocked in by so much (both 0 to 1).</summary>
        public static Vector3 At(float round, float rootHeight, float left, float knocked)
        {
            float a = round * Mathf.Deg2Rad;
            float front = Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(90.0f, 180.0f, round));
            float deep = Mathf.Lerp(Behind, Ahead - KnockedIn * knocked, Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(20.0f, 130.0f, round)));
            float height = round < 90.0f ? Mathf.SmoothStep(rootHeight, HeightBeside, round / 90.0f)
                : round < 180.0f ? Mathf.Lerp(HeightBeside, HeightAhead, front)
                : Mathf.Lerp(HeightAhead, HeightAtEnd, Mathf.InverseLerp(180.0f, MostRound, round));
            height *= 1.0f - Sag * (1.0f - left) * Mathf.InverseLerp(45.0f, 180.0f, round);
            return new Vector3(-Mathf.Sin(a) * Beside, height, -Mathf.Cos(a) * deep);
        }

        /// <summary>How far round the end of a bone <paramref name="length"/> long is that begins at <paramref name="from"/>, <paramref name="round"/> degrees round.</summary>
        public static float Next(Vector3 from, float round, float length, float rootHeight, float left, float knocked)
        {
            float near = round, far = MostRound;
            for (int i = 0; i < 12; i++)
            {
                float middle = 0.5f * (near + far);
                if ((At(middle, rootHeight, left, knocked) - from).sqrMagnitude < length * length) near = middle;
                else far = middle;
            }
            return far;
        }
    }
}
