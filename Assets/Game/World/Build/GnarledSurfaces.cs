using System.Threading.Tasks;
using UnityEngine;

namespace Game.World.Build
{
    /// <summary>
    /// What the gnarled trees (<see cref="GnarledTree"/>) are covered in, made in code: bare grey wood in ropes of
    /// grain, split between them, stained and spotted with lichen; and the picture their cards are cut from, with the
    /// beards of lichen, the leafy twigs and the black of the hollows in it.
    /// </summary>
    public static class GnarledSurfaces
    {
        /// <summary>The wood, with its grain running up it (the trees' own twist turns it). Tiles both ways.</summary>
        public static SurfacePixels Bark(int seed, int width = 512)
        {
            int height = width * 2;
            var cv = new SurfaceCanvas(width, height);
            // (The noise, stretched to use the whole of 0-1.)
            float N(float u, float v, int pu, int pv, int octaves, int s) => Mathf.Clamp01((Noise.Tiling(u, v, pu, pv, octaves, seed + s) - 0.5f) * 1.9f + 0.5f);
            Parallel.For(0, height, y =>
            {
                for (int x = 0; x < width; x++)
                {
                    int k = y * width + x;
                    float v = y / (float)height, u = x / (float)width + (N(x / (float)width, v, 4, 3, 3, 1) - 0.5f) * 0.14f; // (the grain wanders)
                    float ropes = N(u, v, 11, 2, 2, 2), fibre = N(u, v, 70, 5, 3, 3);
                    float split = Mathf.Pow(1f - Mathf.Min(1f, Mathf.Abs(Noise.Tiling(u, v, 14, 3, 2, seed + 4) - 0.5f) * 5f), 5f);
                    float pit = Noise.Step(0.72f, 0.82f, N(u, v, 30, 22, 1, 5));
                    float h = ropes * 0.8f + fibre * 0.3f - split * 0.55f - pit * 0.1f;
                    Color c = Color.Lerp(new Color(0.06f, 0.053f, 0.048f), new Color(0.33f, 0.3f, 0.27f), h * 1.05f);
                    c = Color.Lerp(c, new Color(0.17f, 0.13f, 0.1f), Noise.Step(0.5f, 0.8f, N(u, v, 5, 6, 3, 6)) * 0.5f);   // (stained)
                    float lichen = Noise.Step(0.62f, 0.74f, N(u, v, 10, 16, 4, 7)) * Mathf.Clamp01(h * 1.4f);
                    c = Color.Lerp(c, new Color(0.34f, 0.38f, 0.29f), lichen * 0.45f) * (0.75f + 0.45f * fibre);
                    cv.Height[k] = h;
                    cv.Colour[k] = c;
                    cv.Shine[k] = 0.12f + 0.08f * ropes;
                }
            });
            return cv.Finish(4.5f, 0.6f, 7);
        }

        /// <summary>The picture for the trees' cards, twice as wide as it's tall (alpha: cut out): see <see cref="GnarledTree.CoverTexture"/>.</summary>
        public static SurfacePixels Cover(int seed, int height = 512)
        {
            int width = height * 2;
            var px = new SurfacePixels { Width = width, Height = height, Albedo = new Color[width * height] };
            float s = height / 512f;
            // (Clear, but coloured like what's drawn there, so the cut edges don't go dark or pale.)
            Rect leaves = Pixels(GnarledTree.CoverTexture.Leaves, width, height), black = Pixels(GnarledTree.CoverTexture.BlackPatch, width, height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    bool hollow = black.Contains(new Vector2(x, y));
                    px.Albedo[y * width + x] = hollow ? new Color(0.008f, 0.007f, 0.006f, 1f) : x >= leaves.xMin ? new Color(0.13f, 0.12f, 0.06f, 0f) : new Color(0.24f, 0.26f, 0.2f, 0f);
                }
            var rng = new System.Random(seed);
            foreach (var part in new[] { GnarledTree.CoverTexture.LichenA, GnarledTree.CoverTexture.LichenB })
            {
                Rect r = Pixels(part, width, height);
                for (int i = 0; i < 20; i++)
                {
                    float k = (float)(rng.NextDouble() + rng.NextDouble()) - 1f; // (thickest in the middle, and longest)
                    float length = height * Mathf.Pow((float)rng.NextDouble(), 0.8f) * (0.95f - Mathf.Abs(k) * 0.7f) + 30f * s;
                    Thread(px, rng, r, new Vector2(r.center.x + k * r.width * 0.32f, r.yMax - 1f), length, Range(rng, 2.2f, 3.6f) * s, 2, s);
                }
            }
            Twig(px, rng, leaves, new Vector2(leaves.center.x, 2f), Mathf.PI * 0.5f, height * 0.84f, 7f * s, 2, s);
            return px;
        }

        static Rect Pixels(Rect part, int width, int height) => new Rect(part.x * width, part.y * height, part.width * width, part.height * height);

        // One hanging thread of lichen, wandering down, others forking off it.
        static void Thread(SurfacePixels px, System.Random rng, Rect within, Vector2 at, float length, float thick, int forks, float s)
        {
            float step = 8f * s, off = Range(rng, -0.5f, 0.5f);
            Color c = Color.Lerp(new Color(0.15f, 0.17f, 0.125f), new Color(0.36f, 0.39f, 0.31f), (float)rng.NextDouble());
            while (length > 0f)
            {
                off = off * 0.82f + Range(rng, -0.42f, 0.42f);
                Vector2 to = at + new Vector2(Mathf.Sin(off), -Mathf.Cos(off)) * step;
                Stroke(px, within, at, to, thick, thick, c, c);
                at = to;
                length -= step;
                thick = Mathf.Max(1.3f * s, thick * 0.985f);
                if (forks > 0 && rng.NextDouble() < 0.13) Thread(px, rng, within, at, length * Range(rng, 0.3f, 0.7f), thick * 0.8f, forks - 1, s);
            }
        }

        // A twig, wandering, with others off it and small curled leaves along it.
        static void Twig(SurfacePixels px, System.Random rng, Rect within, Vector2 at, float way, float length, float thick, int forks, float s)
        {
            const int steps = 9;
            float straight = way;
            var bark = new Color(0.13f, 0.11f, 0.09f);
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps;
                Vector2 to = at + new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * length / steps;
                Stroke(px, within, at, to, Mathf.Max(1.5f * s, thick * (1f - t * 0.7f)), Mathf.Max(1.5f * s, thick * (1f - t * 0.7f)), bark, bark);
                at = to;
                way += (straight - way) * 0.25f + Range(rng, -0.18f, 0.18f);
                if (forks > 0 && i % 2 == 1)
                    for (int side = -1; side <= 1; side += 2)
                        if (rng.NextDouble() < 0.85) Twig(px, rng, within, at, way + side * Range(rng, 0.5f, 0.95f), length * 0.4f * (1f - t * 0.4f), thick * 0.55f, forks - 1, s);
                // (Not out at the card's corners, or a far crown would show the cards' square outlines.)
                Vector2 off = new Vector2((at.x - within.center.x) / within.width, at.y / within.height - 0.52f);
                if (i > 0 && off.magnitude < 0.38f + 0.06f * Mathf.Sin(Mathf.Atan2(off.y, off.x) * 5f) && rng.NextDouble() < (forks > 0 ? 0.4 : 0.55))
                    Leaf(px, rng, within, at, way + (rng.NextDouble() < 0.5 ? -1f : 1f) * Range(rng, 0.4f, 1.2f), Range(rng, 28f, 46f) * s);
            }
        }

        // A small dry leaf: a pointed oval with a darker rib.
        static void Leaf(SurfacePixels px, System.Random rng, Rect within, Vector2 at, float way, float length)
        {
            Color c = Color.Lerp(new Color(0.075f, 0.082f, 0.038f), new Color(0.24f, 0.2f, 0.09f), Mathf.Pow((float)rng.NextDouble(), 1.5f));
            Vector2 along = new Vector2(Mathf.Cos(way), Mathf.Sin(way)), side = new Vector2(-along.y, along.x);
            int reach = Mathf.CeilToInt(length) + 1;
            for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++)
                {
                    float u = Vector2.Dot(new Vector2(x, y), along) / length, v = Mathf.Abs(Vector2.Dot(new Vector2(x, y), side));
                    if (u < 0f || u > 1f) continue;
                    float half = length * 0.84f * u * (1f - u);
                    Put(px, within, Mathf.RoundToInt(at.x) + x, Mathf.RoundToInt(at.y) + y, c * (v < 1f ? 0.65f : 1.05f - 0.25f * v / Mathf.Max(1f, half)), half - v + 0.5f);
                }
        }

        // A line, with soft edges.
        static void Stroke(SurfacePixels px, Rect within, Vector2 a, Vector2 b, float widthA, float widthB, Color from, Color to)
        {
            Vector2 d = b - a;
            float len2 = Mathf.Max(1e-4f, d.sqrMagnitude), half = Mathf.Max(widthA, widthB) * 0.5f + 1f;
            for (int y = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - half); y <= Mathf.Max(a.y, b.y) + half; y++)
                for (int x = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - half); x <= Mathf.Max(a.x, b.x) + half; x++)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, y) - a, d) / len2), w = Mathf.Lerp(widthA, widthB, t) * 0.5f;
                    float off = (new Vector2(x, y) - (a + d * t)).magnitude;
                    Put(px, within, x, y, Color.Lerp(from, to, t) * (1.1f - 0.4f * off / Mathf.Max(0.5f, w)), w - off + 0.5f);
                }
        }

        // One pixel, covered this much (kept to its own part of the picture).
        static void Put(SurfacePixels px, Rect within, int x, int y, Color c, float cover)
        {
            cover = Mathf.Clamp01(cover);
            if (cover <= 0f || x < within.xMin || x >= within.xMax || y < 0 || y >= px.Height) return;
            int k = y * px.Width + x;
            float alpha = Mathf.Max(px.Albedo[k].a, cover);
            c = Color.Lerp(px.Albedo[k], c, cover);
            c.a = alpha;
            px.Albedo[k] = c;
        }

        static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
