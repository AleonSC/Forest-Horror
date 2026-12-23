using System;
using System.Collections.Generic;
using Game.Core;
using Game.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.Entities
{
    /// <summary>
    /// The built-in scour's body: a sculpt (Tools/ScourSculpt), baked into Resources/ScourBody.bytes as 27 rigid
    /// parts, each in a detailed and a light mesh. Here they're joined into one skinned mesh of each, on the
    /// bones <see cref="ScourRig"/> poses: the spine, neck, elbows, wrists and fingers bend, and the head is two
    /// halves, stitched together down the front, that split apart. Made once and shared by every scour. All in
    /// the units of a 2.4 m figure.
    /// </summary>
    public static class ScourBody
    {
        /// <summary>Its fingers (the last is the thumb), and the joints of each.</summary>
        public const int Fingers = 6, FingerJoints = 3;

        /// <summary>A bone: where it is and how it's turned at rest, in the figure's space.</summary>
        public struct Bone
        {
            public string Name;
            public int Parent; // (-1: the figure itself)
            public Vector3 At;
            public Quaternion Turn;
        }

        /// <summary>A mesh on the bones. <see cref="Shade"/>: the triangles of the shins, which are only shadow.</summary>
        public sealed class Shape
        {
            public readonly List<Vector3> Vertices = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<BoneWeight> Weights = new List<BoneWeight>();
            public readonly List<int> Skin = new List<int>(), Shade = new List<int>();
        }

        /// <summary>The whole body, or one extra arm: its bones, and its shape close up and far off.</summary>
        public sealed class Figure
        {
            public readonly List<Bone> Bones = new List<Bone>();
            public readonly Shape Near = new Shape(), Far = new Shape();
            public Mesh NearMesh, FarMesh;

            public int Index(string name)
            {
                for (int i = 0; i < Bones.Count; i++) if (Bones[i].Name == name) return i;
                throw new ArgumentException("No bone " + name);
            }
        }

        static Figure body;
        static readonly Figure[] arms = new Figure[2];
        static Material skin, shade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            body = arms[0] = arms[1] = null;
            skin = shade = null;
        }

        /// <summary>The whole body.</summary>
        public static Figure Body => body ?? (body = Meshed(MakeBody(Baked()), "Scour"));

        /// <summary>One arm by itself (side 0 its left, 1 its right), hung from its shoulder: for the extra ones.</summary>
        public static Figure Arm(int side) => arms[side] ?? (arms[side] = Meshed(MakeArm(Baked(), side), "Scour arm"));

        static byte[] Baked()
        {
            var file = Resources.Load<TextAsset>("ScourBody");
            if (file == null) throw new System.IO.FileNotFoundException("Resources/ScourBody.bytes is missing (Tools/ScourSculpt/bake.py makes it).");
            var bytes = file.bytes;
            Resources.UnloadAsset(file);
            return bytes;
        }

        static Figure Meshed(Figure f, string name)
        {
            f.NearMesh = ToMesh(f, f.Near, name);
            f.FarMesh = ToMesh(f, f.Far, name + " (far)");
            return f;
        }

        static Mesh ToMesh(Figure f, Shape shape, string name)
        {
            var binds = new Matrix4x4[f.Bones.Count];
            for (int i = 0; i < binds.Length; i++) binds[i] = Matrix4x4.TRS(f.Bones[i].At, f.Bones[i].Turn, Vector3.one).inverse;
            var mesh = new Mesh { name = name };
            if (shape.Vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(shape.Vertices);
            mesh.SetNormals(shape.Normals);
            mesh.SetUVs(0, shape.Uvs);
            mesh.boneWeights = shape.Weights.ToArray();
            mesh.bindposes = binds;
            mesh.subMeshCount = shape.Shade.Count > 0 ? 2 : 1;
            mesh.SetTriangles(shape.Skin, 0);
            if (shape.Shade.Count > 0) mesh.SetTriangles(shape.Shade, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ the baked file (bake.py says how it's laid out)

        sealed class Part
        {
            public Vector3 Pivot;    // from its parent part's
            public Quaternion Turn;  // (the fingers' frames: -y down the finger, -z the way it curls)
            public Cloud Near, Far;
        }

        sealed class Cloud
        {
            public Vector3[] Vertices, Normals;
            public Vector2[] Uvs;
            public ushort[] Triangles;
        }

        static Dictionary<string, Part> Read(byte[] file)
        {
            var parts = new Dictionary<string, Part>();
            int at = 0;
            int Int() { at += 4; return BitConverter.ToInt32(file, at - 4); }
            Vector3 Vector() { at += 12; return new Vector3(BitConverter.ToSingle(file, at - 12), BitConverter.ToSingle(file, at - 8), BitConverter.ToSingle(file, at - 4)); }
            Cloud ReadCloud()
            {
                int n = Int(), indices = Int();
                Vector3 min = Vector(), size = Vector() / 65535f;
                var c = new Cloud { Vertices = new Vector3[n], Normals = new Vector3[n], Uvs = new Vector2[n], Triangles = new ushort[indices] };
                for (int i = 0; i < n; i++, at += 12)
                {
                    c.Vertices[i] = min + new Vector3(BitConverter.ToUInt16(file, at) * size.x, BitConverter.ToUInt16(file, at + 2) * size.y, BitConverter.ToUInt16(file, at + 4) * size.z);
                    c.Normals[i] = new Vector3((sbyte)file[at + 6], (sbyte)file[at + 7], (sbyte)file[at + 8]).normalized;
                    c.Uvs[i] = new Vector2(file[at + 9] / 255f, file[at + 10] / 255f);
                }
                Buffer.BlockCopy(file, at, c.Triangles, 0, indices * 2);
                at += indices * 2;
                return c;
            }

            int count = Int();
            for (int i = 0; i < count; i++)
            {
                int length = file[at++];
                string name = System.Text.Encoding.ASCII.GetString(file, at, length);
                at += length;
                Vector3 pivot = Vector(), facing = Vector();
                float half = Mathf.Atan2(facing.x, facing.z) * 0.5f; // (they only turn about the upright)
                parts[name] = new Part { Pivot = pivot, Turn = new Quaternion(0f, Mathf.Sin(half), 0f, Mathf.Cos(half)), Near = ReadCloud(), Far = ReadCloud() };
            }
            return parts;
        }

        // ------------------------------------------------------------------ onto the bones

        // The joints of its spine: where the sculpt's backbone runs at these heights.
        static readonly (string name, Vector3 at)[] Spine =
        {
            ("Hips", new Vector3(-0.053f, 1.08f, -0.089f)),
            ("SpineLow", new Vector3(-0.049f, 1.38f, -0.11f)),
            ("SpineMid", new Vector3(-0.029f, 1.62f, -0.106f)),
            ("Chest", new Vector3(-0.001f, 1.86f, 0.005f)),
        };
        static readonly Vector3 NeckBase = new Vector3(0.011f, 1.95f, 0.079f);

        /// <summary>The body on its bones, from the baked file (the pure part: no meshes made).</summary>
        public static Figure MakeBody(byte[] file)
        {
            var parts = Read(file);
            var f = new Figure();
            for (int i = 0; i < Spine.Length; i++) Add(f, Spine[i].name, i - 1, Spine[i].at);
            Vector3 head = parts["HeadL"].Pivot;
            int neck1 = Add(f, "Neck1", f.Index("Chest"), NeckBase);
            int neck2 = Add(f, "Neck2", neck1, (NeckBase + head) * 0.5f);
            int headBone = Add(f, "Head", neck2, head);
            Bend(f, parts["Torso"], Vector3.zero, v => SpineWeight(v, neck1, neck2, headBone, head));

            for (int side = 0; side < 2; side++)
            {
                string s = side == 0 ? "L" : "R";
                int half = Add(f, "Head" + s, headBone, head);
                Rigid(f, parts["Head" + s], head, half);
                Rigid(f, parts["Teeth" + s], head, Add(f, "Teeth" + s, half, head));

                var thigh = parts["Thigh" + s];
                var shin = parts["Shin" + s];
                int thighBone = Add(f, "Thigh" + s, 0, thigh.Pivot);
                Rigid(f, thigh, thigh.Pivot, thighBone);
                Vector3 knee = thigh.Pivot + shin.Pivot;
                Thin(shin.Near);
                Thin(shin.Far);
                Rigid(f, shin, knee, Add(f, "Knee" + s, thighBone, knee), true);
            }
            Rigid(f, parts["Tongue"], head, Add(f, "Tongue", headBone, head));
            Rigid(f, parts["Threads"], head, Add(f, "Threads", headBone, head));
            for (int side = 0; side < 2; side++) AddArm(f, parts, side, f.Index("Chest"), parts["Arm" + (side == 0 ? "L" : "R")].Pivot);
            return f;
        }

        /// <summary>One arm on its bones, its shoulder at the origin.</summary>
        public static Figure MakeArm(byte[] file, int side)
        {
            var f = new Figure();
            AddArm(f, Read(file), side, -1, Vector3.zero);
            return f;
        }

        static void AddArm(Figure f, Dictionary<string, Part> parts, int side, int parent, Vector3 shoulder)
        {
            string s = side == 0 ? "L" : "R";
            var arm = parts["Arm" + s];
            var drips = parts["Drips" + s];
            Vector3 elbow = drips.Pivot;                                                // (they hang from the elbow)
            Vector3 wrist = parts["Finger" + s + "2"].Pivot + new Vector3(0f, 0.138f, 0f); // (straight down the palm from it: the middle finger)
            int shoulderBone = Add(f, "Shoulder" + s, parent, shoulder);
            int elbowBone = Add(f, "Elbow" + s, shoulderBone, shoulder + elbow);
            int wristBone = Add(f, "Wrist" + s, elbowBone, shoulder + wrist);
            Vector3 fore = (wrist - elbow).normalized;
            Vector3 acrossElbow = (elbow.normalized + fore).normalized, acrossWrist = (fore + Vector3.down).normalized;
            Bend(f, arm, shoulder, v =>
            {
                float past = Vector3.Dot(v - wrist, acrossWrist);
                if (past > -0.03f) return Blend(elbowBone, wristBone, MathUtil.SmoothThreshold(-0.03f, 0.03f, past));
                return Blend(shoulderBone, elbowBone, MathUtil.SmoothThreshold(-0.05f, 0.05f, Vector3.Dot(v - elbow, acrossElbow)));
            });
            Rigid(f, drips, shoulder + elbow, Add(f, "Drips" + s, elbowBone, shoulder + elbow));

            for (int i = 0; i < Fingers; i++)
            {
                var finger = parts["Finger" + s + i];
                Vector3 root = shoulder + finger.Pivot;
                Vector3 middle = AlongFinger(finger.Near, 0.36f), last = AlongFinger(finger.Near, 0.66f);
                int first = Add(f, "Finger" + s + i + "0", wristBone, root, finger.Turn);
                int second = Add(f, "Finger" + s + i + "1", first, root + finger.Turn * middle, finger.Turn);
                int third = Add(f, "Finger" + s + i + "2", second, root + finger.Turn * last, finger.Turn);
                Bend(f, finger, root, v => v.y > last.y + 0.012f
                    ? Blend(first, second, MathUtil.SmoothThreshold(-0.012f, 0.012f, middle.y - v.y))
                    : Blend(second, third, MathUtil.SmoothThreshold(-0.012f, 0.012f, last.y - v.y)));
            }
        }

        // The middle of a finger this far down it (in its own frame).
        static Vector3 AlongFinger(Cloud finger, float share)
        {
            float tip = 0f;
            foreach (var v in finger.Vertices) tip = Mathf.Min(tip, v.y);
            Vector3 sum = Vector3.zero;
            float n = 0f;
            foreach (var v in finger.Vertices)
            {
                float w = Mathf.Max(0f, 0.02f - Mathf.Abs(v.y - tip * share));
                sum += v * w;
                n += w;
            }
            return new Vector3(sum.x / n, tip * share, sum.z / n);
        }

        static BoneWeight SpineWeight(Vector3 v, int neck1, int neck2, int head, Vector3 headAt)
        {
            // How far along the neck, for what's near it (not the shoulders, which are as high).
            Vector3 neck = headAt - NeckBase;
            float length = neck.magnitude;
            float along = Vector3.Dot(v - NeckBase, neck / length);
            float near = MathUtil.SmoothThreshold(0.2f, 0.1f, (v - NeckBase - neck * (along / length)).magnitude);
            if (along > 0f && near > 0f)
            {
                if (along < length * 0.3f) return Blend(neck1 - 1, neck1, near * MathUtil.SmoothThreshold(0f, length * 0.3f, along));
                if (along < length * 0.75f) return Blend(neck1, neck2, MathUtil.SmoothThreshold(length * 0.35f, length * 0.65f, along));
                return Blend(neck2, head, MathUtil.SmoothThreshold(length * 0.78f, length * 1.05f, along));
            }
            for (int i = Spine.Length - 1; i > 0; i--)
            {
                float t = MathUtil.SmoothThreshold(-0.1f, 0.1f, v.y - Spine[i].at.y);
                if (t > 0f) return Blend(i - 1, i, t);
            }
            return Blend(0, 0, 0f);
        }

        // Its shins taper away to nothing well above the ground.
        static void Thin(Cloud shin)
        {
            float bottom = 0f;
            foreach (var v in shin.Vertices) bottom = Mathf.Min(bottom, v.y);
            Vector3 ankle = Vector3.zero;
            int n = 0;
            foreach (var v in shin.Vertices)
                if (v.y < bottom * 0.95f) { ankle += v; n++; }
            ankle /= n;
            for (int i = 0; i < shin.Vertices.Length; i++)
            {
                Vector3 v = shin.Vertices[i];
                float t = Vector3.Dot(v, ankle) / ankle.sqrMagnitude;
                Vector3 from = v - ankle * t;
                shin.Vertices[i] = ankle * (t * 0.8f) + from * (1f - MathUtil.SmoothThreshold(0.05f, 1f, t));
            }
        }

        static int Add(Figure f, string name, int parent, Vector3 at) => Add(f, name, parent, at, Quaternion.identity);

        static int Add(Figure f, string name, int parent, Vector3 at, Quaternion turn)
        {
            f.Bones.Add(new Bone { Name = name, Parent = parent, At = at, Turn = turn });
            return f.Bones.Count - 1;
        }

        static BoneWeight Blend(int a, int b, float t) => t <= 0f ? new BoneWeight { boneIndex0 = a, weight0 = 1f }
            : t >= 1f ? new BoneWeight { boneIndex0 = b, weight0 = 1f }
            : t < 0.5f ? new BoneWeight { boneIndex0 = a, weight0 = 1f - t, boneIndex1 = b, weight1 = t }
            : new BoneWeight { boneIndex0 = b, weight0 = t, boneIndex1 = a, weight1 = 1f - t }; // (heaviest first)

        static void Rigid(Figure f, Part part, Vector3 at, int bone, bool shade = false) => Bend(f, part, at, _ => Blend(bone, bone, 0f), shade);

        // Join a part to the figure, each vertex on the bones its place on the part (in its own frame) says.
        static void Bend(Figure f, Part part, Vector3 at, Func<Vector3, BoneWeight> weight, bool shade = false)
        {
            Join(f.Near, part.Near);
            Join(f.Far, part.Far);

            void Join(Shape to, Cloud from)
            {
                int first = to.Vertices.Count;
                for (int i = 0; i < from.Vertices.Length; i++)
                {
                    to.Vertices.Add(at + part.Turn * from.Vertices[i]);
                    to.Normals.Add(part.Turn * from.Normals[i]);
                    to.Uvs.Add(from.Uvs[i]);
                    to.Weights.Add(weight(from.Vertices[i]));
                }
                var triangles = shade ? to.Shade : to.Skin;
                foreach (var t in from.Triangles) triangles.Add(first + t);
            }
        }

        // ------------------------------------------------------------------ what it's made of

        // Its stuffs (linear), at the darkest and palest of their mottling: skin, tar, flesh, bone.
        static readonly Color[] Dark = { new Color(0.012f, 0.011f, 0.014f), new Color(0.012f, 0.011f, 0.013f), new Color(0.035f, 0.006f, 0.008f), new Color(0.13f, 0.09f, 0.06f) };
        static readonly Color[] Pale = { new Color(0.060f, 0.054f, 0.056f), new Color(0.012f, 0.011f, 0.013f), new Color(0.17f, 0.022f, 0.018f), new Color(0.27f, 0.22f, 0.155f) };

        /// <summary>
        /// Wet black skin the flashlight shows. One material for all of it: the meshes' UVs pick the stuff and its
        /// mottling (across) and how deep in a crease it is (up) out of a small texture.
        /// </summary>
        public static Material Skin
        {
            get
            {
                if (skin != null) return skin;
                const int column = 64, height = 64;
                var texture = new Texture2D(column * Dark.Length, height, TextureFormat.RGBA32, false) { name = "Scour skin", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color[texture.width * height];
                for (int y = 0; y < height; y++)
                for (int x = 0; x < texture.width; x++)
                {
                    float mottle = Mathf.InverseLerp(0.06f, 0.94f, (x % column + 0.5f) / column);
                    Color c = Color.Lerp(Dark[x / column], Pale[x / column], mottle) * (y / (height - 1f));
                    c.a = 1f;
                    pixels[y * texture.width + x] = c.gamma;
                }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                skin = RuntimeMaterials.LitTextured("Scour skin", Color.white, 0.58f, texture, Vector2.one);
                return skin;
            }
        }

        /// <summary>Flat black: its shins, and all of it while it forms out of the air (or with ScourConfig's Lit Body off).</summary>
        public static Material Shade => shade != null ? shade : shade = RuntimeMaterials.Unlit("Scour shade", Color.black);
    }
}
