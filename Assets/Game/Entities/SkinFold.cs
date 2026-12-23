using UnityEngine;

namespace Game.Entities
{
    /// <summary>
    /// How an empty skin gives way, one point at a time (no state, so it can run on any thread). Points are in the
    /// skin's own frame, in the units of a 2.4 m figure: y up from the ground, z the way it faced.
    /// </summary>
    public static class SkinFold
    {
        /// <summary>Metres it has fallen by when it's all down (more than it's tall: the top lands last).</summary>
        public const float Drop = 2.7f;

        /// <summary>
        /// Where a point of the standing body goes. <paramref name="slack"/>: 0 filled, 1 emptied, hanging flat and
        /// wrinkled. <paramref name="fallen"/>: 0 still hanging, 1 all of it in a heap. <paramref name="slope"/>: how
        /// much the ground rises for each metre along x and z.
        /// </summary>
        public static Vector3 At(Vector3 p, float slack, float fallen, Vector2 slope)
        {
            float wrinkle = Mathf.Sin(p.y * 31f + Ripple(p * 2f) * 2f) * slack;
            Vector3 q = p;
            q.z = Mathf.Lerp(p.z, -0.04f + 0.05f * wrinkle, slack * 0.72f);
            q.x += 0.02f * wrinkle;
            q.y -= slack * 0.2f * p.x * p.x; // (what's out to the sides hangs lower)
            if (fallen <= 0f) return q;

            // It drops as it is; what reaches the heap crumples and spreads out over it.
            float y = q.y - fallen * Drop;
            float heap = 0.035f + 0.05f * (Ripple(q * 3f) + 1f) + 0.045f * Mathf.Max(0f, q.y);
            float down = Smooth((heap - y + 0.02f) / 0.47f) * Mathf.Clamp01(fallen * 6f);
            float turn = q.y * 8f + Ripple(q * 2f) * 2f;
            float spread = down * (0.12f + 0.2f * Mathf.Repeat(q.y * 3.7f, 1f));
            float top = q.y;
            q.x += Mathf.Cos(turn) * spread;
            q.z += Mathf.Sin(turn) * spread;
            q.y = Mathf.Min(top, Mathf.Max(y, Mathf.Lerp(heap + 0.12f, heap, down))) + (q.x * slope.x + q.z * slope.y) * down;
            return q;
        }

        // -1 to 1, smooth.
        static float Ripple(Vector3 p) => Mathf.Sin(p.x * 13f + p.y * 7f) * 0.5f + Mathf.Sin(p.y * 17f + p.z * 11f) * 0.3f + Mathf.Sin(p.z * 23f - p.x * 5f) * 0.2f;

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
