using System.Collections.Generic;
using UnityEngine;

namespace Game.World.Build
{
    /// <summary>
    /// The forest's trees, living and dead: gnarled. A stout trunk twisted like rope, its ridges of wood winding up it
    /// and swelling into the ground; a corkscrew lean; crooked limbs that fork and fork again into bare fingers;
    /// beards of pale lichen hanging off them; often a dark hollow about head height. The living ones carry sparse
    /// sprays of small curled leaves at the tips. Wood and cover (lichen, leaves, the hollow's dark) apart: two
    /// materials. (No engine calls, only sums, so the shapes can be looked at outside the editor.)
    /// </summary>
    public static class GnarledTree
    {
        /// <summary>How the bark material tiles on it: twice round the trunk (once round a limb), every 2.4 m along.</summary>
        public static readonly Vector2 BarkTiling = new Vector2(2f, 1f / 2.4f);

        /// <summary>About how thick the trunk is (radius, metres) at the height of your chest, for a tree this tall.</summary>
        public static float TrunkRadius(float height) => Mathf.Min(height * 0.034f, 0.48f);

        /// <summary>The furthest its twigs reach from the trunk, for a tree this tall.</summary>
        public static float Spread(float height) => Mathf.Min(height * 0.5f, 7f);

        const float Tau = Mathf.PI * 2f;

        // The trunk. (Everything that shapes the tree is worked out the same way at every level of detail, so the far
        // version is the same tree with less of it drawn, not another tree.)
        sealed class Trunk
        {
            public float Fork, Radius, Scale;             // how high it forks, how thick, how big the tree is
            public float Phase, Twist, Corkscrew, Flare;
            public int Ropes;
            public Vector3 Lean;
            public float[] Roots;                         // which ways they run

            /// <summary>The middle of the trunk at this height.</summary>
            public Vector3 Centre(float y)
            {
                float t = Mathf.Clamp01(y / Fork);
                return new Vector3((Mathf.Sin(t * 4.4f + Phase) - 0.4f * Mathf.Sin(Phase)) * Corkscrew * t + Lean.x * t * t, y,
                                   Mathf.Cos(t * 3.7f + Phase) * Corkscrew * t + Lean.z * t * t);
            }

            /// <summary>How far the wood stands out from there, that way round (<paramref name="rope"/> 0: no ridges).</summary>
            public float Out(float y, float angle, float rope = 1f)
            {
                float t = Mathf.Clamp01(y / Fork), wound = angle - Twist * y / Scale;
                float ridge = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(Ropes * wound + Phase), 1.6f);
                float root = 0f;
                foreach (float a in Roots) root = Mathf.Max(root, Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle - a)), 5f));
                return Radius * Mathf.Lerp(1f, 0.68f, t) * (0.9f + rope * (0.42f * ridge - 0.16f + 0.05f * Mathf.Sin(9f * wound)))
                       + Radius * Flare * Mathf.Exp(-Mathf.Max(y, 0f) / (0.28f + Radius)) * (0.2f + 0.8f * root);
            }
        }

        // A limb, or a branch, twig... of one.
        sealed class Limb
        {
            public int Level;                             // 0 a limb, 1 a branch, 2 a small one, 3 a twig
            public bool Leader;                           // it carries straight on from its parent's end
            public Vector3[] Points, Directions;
            public float[] Radii;
            public Vector3 Tip;                           // where it, and what carries on from it, ends

            public int Last => Points.Length - 1;
        }

        static readonly int[] PointsAt = { 8, 6, 5, 3 }, Forks = { 4, 4, 3, 0 };
        static readonly float[] Wander = { 0.42f, 0.5f, 0.5f, 0.4f }, Rise = { 0.1f, 0.05f, -0.03f, -0.06f };

        /// <summary>
        /// Build one. <paramref name="lod"/> 0 is the whole of it, 1 and 2 have less and less drawn.
        /// <paramref name="roots"/> draws roots running out over the ground (for flat ground: they dive under at their
        /// ends). <paramref name="trunkRadius"/> and <paramref name="fork"/> (how far up it forks, as a share of the
        /// height) are random if not given. Also gives places along its boughs, for things to hang from.
        /// </summary>
        public static (MeshBuilder wood, MeshBuilder cover, Vector3[] boughs) Build(System.Random rng, float height, bool living, int lod = 0, bool roots = false,
                                                                 float trunkRadius = -1f, float fork = -1f, bool hollow = true)
        {
            var trunk = new Trunk();
            trunk.Scale = height / 8.8f;
            trunk.Fork = height * (fork > 0f ? fork : Range(rng, 0.4f, 0.5f));
            trunk.Radius = trunkRadius > 0f ? trunkRadius : TrunkRadius(height) * Range(rng, 0.9f, 1.15f);
            trunk.Phase = Range(rng, 0f, 9f);
            trunk.Twist = Range(rng, 1.1f, 1.9f) * (rng.NextDouble() < 0.5 ? -1f : 1f);
            trunk.Ropes = rng.Next(3, 5);
            trunk.Corkscrew = Range(rng, 0.12f, 0.3f) * trunk.Scale;
            trunk.Flare = Range(rng, 0.8f, 1.2f);
            float leanWay = Range(rng, 0f, Tau);
            trunk.Lean = new Vector3(Mathf.Cos(leanWay), 0f, Mathf.Sin(leanWay)) * trunk.Fork * 0.14f;
            trunk.Roots = new float[rng.Next(5, 8)];
            float rootTurn = Range(rng, 0f, Tau);
            for (int i = 0; i < trunk.Roots.Length; i++) trunk.Roots[i] = rootTurn + (i + Range(rng, -0.28f, 0.28f)) / trunk.Roots.Length * Tau;

            // The limbs, grown twice from the same numbers: once to see how high they'd reach, then to reach the
            // height asked for. (The hollow, the roots and what hangs on it each have numbers of their own.)
            int limbSeed = rng.Next();
            var hollowRng = new System.Random(rng.Next());
            var rootRng = new System.Random(rng.Next());
            var lichenRng = new System.Random(rng.Next());
            var leafRng = new System.Random(rng.Next());
            var limbs = GrowLimbs(new System.Random(limbSeed), trunk, 1f);
            float top = trunk.Fork;
            foreach (var l in limbs) foreach (var p in l.Points) top = Mathf.Max(top, p.y);
            float from = trunk.Fork * 0.9f;
            limbs = GrowLimbs(new System.Random(limbSeed), trunk, Mathf.Clamp((height - from) / Mathf.Max(0.1f, top - from), 0.5f, 1.8f));
            DrawIn(limbs, trunk.Centre(trunk.Fork), Spread(height));

            var wood = new MeshBuilder();
            var cover = new MeshBuilder();
            DrawTrunk(wood, trunk, lod);
            if (roots) DrawRoots(wood, rootRng, trunk, lod);
            DrawLimbs(wood, limbs, lod);
            if (hollow && hollowRng.NextDouble() < 0.5) DrawHollow(wood, cover, hollowRng, trunk, lod);
            HangLichen(cover, lichenRng, limbs, trunk.Scale, living ? 0.62f : 0.42f, lod);
            if (living) DrawLeaves(cover, leafRng, limbs, trunk.Scale, lod);
            var boughs = new List<Vector3>();
            foreach (var l in limbs)
                if (l.Level < 2)
                    for (int i = 1; i <= l.Last; i++) boughs.Add(l.Points[i]);
            return (wood, cover, boughs.ToArray());
        }

        // ------------------------------------------------------------------ growing

        static List<Limb> GrowLimbs(System.Random rng, Trunk trunk, float stretch)
        {
            var limbs = new List<Limb>();
            int count = rng.Next(3, 6);
            float turn = Range(rng, 0f, Tau);
            for (int i = 0; i < count; i++)
            {
                // The first carries on out of the top of the trunk, the rest leave it lower down.
                float a = turn + i / (float)count * Tau + Range(rng, -0.35f, 0.35f);
                float y = trunk.Fork * (i == 0 ? 0.93f : Range(rng, 0.66f, 0.94f));
                Vector3 outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 dir = outward + Vector3.up * (i == 0 ? Range(rng, 1.6f, 2.6f) : Range(rng, 0.25f, 0.95f));
                Vector3 at = trunk.Centre(y) + outward * (i == 0 ? 0f : trunk.Radius * 0.25f);
                Grow(limbs, rng, at, dir.normalized, Range(rng, 1.9f, 3.1f) * trunk.Scale * stretch, trunk.Radius * (i == 0 ? Range(rng, 0.62f, 0.7f) : Range(rng, 0.36f, 0.52f)), 0, false);
            }
            return limbs;
        }

        // Draw the limbs in towards the trunk, if they reach out further than this.
        static void DrawIn(List<Limb> limbs, Vector3 centre, float most)
        {
            float far = 0f;
            foreach (var l in limbs) foreach (var p in l.Points) far = Mathf.Max(far, new Vector2(p.x - centre.x, p.z - centre.z).magnitude);
            if (far <= most) return;
            float k = most / far;
            Vector3 In(Vector3 p) => new Vector3(centre.x + (p.x - centre.x) * k, p.y, centre.z + (p.z - centre.z) * k);
            foreach (var l in limbs)
            {
                for (int i = 0; i < l.Points.Length; i++)
                {
                    l.Points[i] = In(l.Points[i]);
                    l.Directions[i] = new Vector3(l.Directions[i].x * k, l.Directions[i].y, l.Directions[i].z * k).normalized;
                }
                l.Tip = In(l.Tip);
            }
        }

        // A limb, crooked, and everything that forks off it. The first fork carries on from its end.
        static Limb Grow(List<Limb> limbs, System.Random rng, Vector3 at, Vector3 dir, float length, float radius, int level, bool leader)
        {
            int n = PointsAt[level];
            var l = new Limb { Level = level, Leader = leader, Points = new Vector3[n], Directions = new Vector3[n], Radii = new float[n] };
            float knots = Range(rng, 0f, Tau), end = level == 3 ? 0.15f : level == 0 ? 0.45f : 0.42f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0)
                {
                    dir += Cube(rng) * Wander[level] + Vector3.up * Rise[level];
                    if (level < 2 && dir.y < -0.1f) dir.y = 0.1f; // (the big ones never turn down)
                    dir = dir.normalized;
                    at += dir * (length / (n - 1));
                }
                l.Points[i] = at;
                l.Directions[i] = dir;
                l.Radii[i] = radius * Mathf.Lerp(1f, end, i / (n - 1f)) * (level < 2 ? 1f + 0.13f * Mathf.Sin(i * 2.3f + knots) : 1f);
            }
            l.Tip = at;
            limbs.Add(l);
            int forks = Forks[level];
            for (int k = 0; k < forks; k++)
            {
                int j = k == 0 ? n - 1 : Mathf.Clamp((int)(Mathf.Lerp(0.38f, 0.95f, (k - Range(rng, 0f, 0.5f)) / (forks - 1f)) * (n - 1) + 0.5f), 1, n - 1);
                Vector3 way = l.Directions[j] + Cube(rng) * (k == 0 ? 0.45f : 0.95f);
                if (level == 0) way.y = Mathf.Abs(way.y) * 0.5f + 0.1f;
                var child = Grow(limbs, rng, l.Points[j], way.normalized, length * Range(rng, 0.5f, 0.72f), l.Radii[j] * (k == 0 ? 0.95f : 0.62f), level + 1, k == 0);
                if (k == 0) l.Tip = child.Tip;
            }
            return l;
        }

        // ------------------------------------------------------------------ the wood

        static void DrawTrunk(MeshBuilder b, Trunk trunk, int lod)
        {
            int rings = lod == 0 ? 20 : lod == 1 ? 9 : 5, sides = lod == 0 ? 18 : lod == 1 ? 9 : 6;
            float rope = lod == 0 ? 1f : lod == 1 ? 0.5f : 0f; // (too few sides to follow the ridges: they'd turn to noise)
            const float below = 0.7f;                          // (so its foot stays under on a slope)
            var path = new Vector3[rings + 1];
            var shear = new float[rings + 1];
            float along = 0f;
            for (int j = 0; j < rings; j++)
            {
                path[j] = trunk.Centre(-below + (trunk.Fork + below) * Mathf.Pow(j / (rings - 1f), 1.35f));
                if (j > 0) along += (path[j] - path[j - 1]).magnitude;
                shear[j] = -trunk.Twist / trunk.Scale * along / Tau; // (the bark twists with the wood)
            }
            // Rounded over at the top, where the limbs leave it.
            path[rings] = path[rings - 1] + Vector3.up * trunk.Radius * 0.25f;
            shear[rings] = shear[rings - 1];
            b.AddTube(path, (j, a) => j == rings ? 0.01f : trunk.Out(path[j].y, a, rope), sides, 1f, shear);
        }

        static void DrawLimbs(MeshBuilder b, List<Limb> limbs, int lod)
        {
            var seen = new int[4];
            foreach (var l in limbs)
            {
                int nth = seen[l.Level]++;
                if (lod == 0)
                {
                    int sides = l.Level == 0 ? 7 : l.Level == 1 ? 5 : l.Level == 2 ? 4 : 3;
                    if (l.Level == 3) Stick(b, l, 1f, 3, 0, 2);
                    else if (l.Level == 2) Stick(b, l, 1f, 3, 0, 1, 2, 4);
                    else b.AddTube(l.Points, (j, a) => l.Radii[j] * (l.Level == 0 ? 1f + 0.1f * Mathf.Sin(a * 3f + j) : 1f), sides, 0.5f);
                }
                else if (lod == 1)
                {
                    if (l.Level == 0) Stick(b, l, 1f, 5, 0, 2, 4, 7);
                    else if (l.Level == 1) Stick(b, l, 1f, 4, 0, 3, 5);
                    else if (l.Level == 2) Stick(b, l, 1f, 3, 0, 4);
                    else if (l.Leader || nth % 3 == 0) Stick(b, l, 1.5f, 3, 0, 2);
                }
                else
                {
                    // (The small branches run on to where their last twig ended, so the tree stays the same size.)
                    if (l.Level == 0) Stick(b, l, 1f, 4, 0, 3, 7);
                    else if (l.Level == 1) Stick(b, l, 1.1f, 3, 0, 5);
                    else if (l.Level == 2 && (l.Leader || nth % 2 == 0)) b.AddTube(l.Points[0], l.Tip, l.Radii[0] * 1.4f, l.Radii[l.Last] * 0.6f, 3);
                }
            }
        }

        // A limb drawn through only these of its points.
        static void Stick(MeshBuilder b, Limb l, float thicker, int sides, params int[] at)
        {
            var path = new Vector3[at.Length];
            for (int i = 0; i < at.Length; i++) path[i] = l.Points[at[i]];
            b.AddTube(path, (j, a) => l.Radii[at[j]] * thicker, sides, 0.5f);
        }

        // Roots over the ground: each out of the swell at the trunk's foot, winding away, sinking till it's under.
        static void DrawRoots(MeshBuilder b, System.Random rng, Trunk trunk, int lod)
        {
            int n = lod == 0 ? 9 : lod == 1 ? 5 : 0, sides = lod == 0 ? 6 : 4;
            foreach (float way in trunk.Roots)
            {
                float reach = (trunk.Radius * 2.4f + 0.4f) * Range(rng, 0.65f, 1.25f), thick = trunk.Radius * Range(rng, 0.36f, 0.5f);
                float phase = Range(rng, 0f, 9f), winding = Range(rng, 0.25f, 0.6f);
                if (n == 0) continue;
                var path = new Vector3[n];
                var radii = new float[n];
                Vector3 at = new Vector3(Mathf.Cos(way), 0f, Mathf.Sin(way)) * trunk.Radius * 0.6f;
                float a = way;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f);
                    radii[i] = thick * (1f - 0.78f * Mathf.Pow(t, 0.8f)) + 0.008f;
                    float y = Mathf.Lerp(trunk.Radius * 0.7f + 0.12f, 0f, Noise.Step(0f, 0.45f, t)) - thick * 0.35f - Noise.Step(0.6f, 1f, t) * (thick * 0.6f + 0.25f);
                    path[i] = new Vector3(at.x, y, at.z);
                    a += winding * Mathf.Sin(t * 7f + phase) * 2.8f / (n - 1f);
                    at += new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach / (n - 1f);
                }
                b.AddTube(path, (j, angle) => radii[j] * (1f + 0.16f * Mathf.Sin(angle * 3f + j * 0.9f + phase)), sides, 0.5f);
            }
        }

        // A hollow about head height: a black gap (a patch of the cover's texture is black) in a thick rolled lip.
        static void DrawHollow(MeshBuilder wood, MeshBuilder cover, System.Random rng, Trunk trunk, int lod)
        {
            float way = Range(rng, 0f, Tau), y = Range(rng, 1.2f, 1.9f), size = trunk.Radius * Range(rng, 0.36f, 0.5f);
            if (lod == 2) return;
            Vector3 outward = new Vector3(Mathf.Cos(way), 0f, Mathf.Sin(way)), side = new Vector3(-outward.z, 0f, outward.x);
            // (Standing proud of the thickest wood round it, or a ridge would come through the black.)
            float proud = 0f;
            for (int i = -2; i <= 2; i++)
                for (int k = -2; k <= 2; k++) proud = Mathf.Max(proud, trunk.Out(y + i * 0.5f * size, way + k * 0.22f));
            Vector3 middle = trunk.Centre(y) + outward * proud * 1.08f;
            Vector3 Rim(float a)
            {
                float across = Mathf.Cos(a);
                return middle + side * (across * size * 0.62f) + Vector3.up * (Mathf.Sin(a) * size * 1.35f) - outward * (across * across * size * 0.16f);
            }
            if (lod == 0)
            {
                var lip = new Vector3[15];
                for (int i = 0; i < lip.Length; i++) lip[i] = Rim(i / (lip.Length - 1f) * Tau);
                wood.AddTube(lip, (j, a) => size * (0.38f + 0.08f * Mathf.Sin(j % 14 * 2.1f)), 7, 0.5f);
            }
            int steps = lod == 0 ? 14 : 8;
            int centre = cover.AddVertex(middle + outward * size * 0.02f, CoverTexture.Black, outward), last = 0;
            for (int k = 0; k <= steps; k++)
            {
                int v = cover.AddVertex(Rim(k / (float)steps * Tau) + outward * size * 0.04f, CoverTexture.Black, outward);
                if (k > 0) cover.AddTriangle(centre, v, last);
                last = v;
            }
        }

        // ------------------------------------------------------------------ what's on it

        // Beards of lichen hanging from the undersides of the limbs and branches (not from the twigs).
        static void HangLichen(MeshBuilder b, System.Random rng, List<Limb> limbs, float scale, float share, int lod)
        {
            int nth = 0;
            foreach (var l in limbs)
            {
                if (l.Level > 1) continue;
                for (int i = 1; i <= l.Last; i++)
                {
                    bool here = rng.NextDouble() < share;
                    float length = Range(rng, 0.35f, 1.15f) * scale, a = Range(rng, 0f, Tau);
                    Vector3 drift = Cube(rng) * 0.03f;
                    bool second = rng.NextDouble() < 0.5;
                    if (!here) continue;
                    if (nth++ % (lod == 0 ? 1 : lod == 1 ? 2 : 4) != 0) continue; // (further off, fewer)
                    Vector3 across = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 normal = new Vector3(across.z, 0.35f, -across.x), top = l.Points[i] - Vector3.up * l.Radii[i] * 0.6f;
                    var path = lod == 0 ? new[] { top, top + Vector3.down * length * 0.5f + drift, top + Vector3.down * length } : new[] { top, top + Vector3.down * length };
                    Card(b, path, across, length * 0.45f, 0.35f, normal, second ? CoverTexture.LichenB : CoverTexture.LichenA, true);
                }
            }
        }

        // The leaves: a card of a leafy twig carrying on from the end of each twig, a little limp.
        static void DrawLeaves(MeshBuilder b, System.Random rng, List<Limb> limbs, float scale, int lod)
        {
            int nth = 0, branch = 0;
            foreach (var l in limbs)
            {
                if (l.Level == 2)
                {
                    // (Far off, one big card along most of the small branches, out to its end, for all its twigs' own.)
                    Vector3 along = l.Tip - l.Points[2];
                    if (lod == 2 && (l.Leader || branch++ % 2 == 0)) Leaf(b, l.Points[2], along.normalized, Mathf.Max(1.5f * scale, along.magnitude * 1.35f), 0.3f, true);
                    continue;
                }
                if (l.Level != 3) continue;
                bool here = rng.NextDouble() > 0.12;
                float length = Range(rng, 0.6f, 1f) * scale, roll = Range(rng, -0.8f, 0.8f);
                if (!here || lod == 2) continue;
                if (lod == 1 && nth++ % 2 == 1) continue;
                Leaf(b, l.Tip, l.Directions[l.Last], length * (lod == 0 ? 1f : 1.4f), roll, lod > 0);
            }
        }

        static void Leaf(MeshBuilder b, Vector3 at, Vector3 way, float length, float roll, bool flat)
        {
            Vector3 dir = (way + Vector3.down * 0.12f).normalized, across = Vector3.Cross(dir, Vector3.up);
            across = across.sqrMagnitude < 1e-4f ? Vector3.right : across.normalized;
            across = across * Mathf.Cos(roll) + Vector3.Cross(dir, across) * Mathf.Sin(roll);
            var path = new[] { at - dir * length * 0.25f, at + dir * length * 0.75f + Vector3.down * length * 0.2f };
            Card(b, path, across, length, flat ? 0f : 0.25f, new Vector3(dir.x * 0.4f, 0.8f, dir.z * 0.4f), CoverTexture.Leaves, false);
        }

        // A strip of the cover's texture along a path: this wide, folded down its middle by `fold` (0: flat), all of
        // it lit as if it faced `normal`. The path starts at the bottom of the picture, or (hanging) at the top.
        static void Card(MeshBuilder b, Vector3[] path, Vector3 across, float width, float fold, Vector3 normal, Rect picture, bool hanging)
        {
            int n = path.Length, columns = fold > 0f ? 3 : 2, first = b.VertexCount;
            Vector3 dir = (path[n - 1] - path[0]).normalized;
            across = (across - dir * Vector3.Dot(across, dir)).normalized;
            Vector3 back = Vector3.Cross(dir, across);
            if (Vector3.Dot(back, normal) > 0f) back = -back; // (folded away from the light)
            for (int j = 0; j < n; j++)
            {
                float v = j / (n - 1f);
                if (hanging) v = 1f - v;
                for (int k = 0; k < columns; k++)
                {
                    float u = k / (columns - 1f), x = (u - 0.5f) * width;
                    Vector3 p = path[j] + across * (x * Mathf.Cos(fold)) + back * (Mathf.Abs(x) * Mathf.Sin(fold));
                    b.AddVertex(p, new Vector2(Mathf.Lerp(picture.xMin, picture.xMax, u), Mathf.Lerp(picture.yMin, picture.yMax, v)), normal);
                }
            }
            // (Unity's front face, clockwise, on the side it's lit from.)
            bool flip = Vector3.Dot(Vector3.Cross(dir, across), normal) < 0f;
            for (int j = 0; j < n - 1; j++)
                for (int k = 0; k < columns - 1; k++)
                {
                    int a = first + j * columns + k, c = a + columns;
                    if (flip)
                    {
                        b.AddTriangle(a, a + 1, c);
                        b.AddTriangle(a + 1, c + 1, c);
                    }
                    else
                    {
                        b.AddTriangle(a, c, a + 1);
                        b.AddTriangle(a + 1, c, c + 1);
                    }
                }
        }

        static Vector3 Cube(System.Random rng) => new Vector3(Range(rng, -1f, 1f), Range(rng, -1f, 1f), Range(rng, -1f, 1f));

        static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        /// <summary>Where things are in the cover's texture (<see cref="GnarledSurfaces.Cover"/>), twice as wide as it's tall.</summary>
        public static class CoverTexture
        {
            /// <summary>Two beards of lichen, hanging from the top edge.</summary>
            public static readonly Rect LichenA = new Rect(0f, 0f, 0.1875f, 1f), LichenB = new Rect(0.1875f, 0f, 0.1875f, 1f);
            /// <summary>The black of the hollows, and a point in the middle of it.</summary>
            public static readonly Rect BlackPatch = new Rect(0.385f, 0.3f, 0.07f, 0.4f);
            public static readonly Vector2 Black = new Vector2(0.42f, 0.5f);
            /// <summary>A leafy twig, growing up from the bottom edge.</summary>
            public static readonly Rect Leaves = new Rect(0.5f, 0f, 0.5f, 1f);
        }
    }
}
