using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Entities
{
    /// <summary>
    /// The built-in scour's skeleton, wearing the sculpted body (<see cref="ScourBody"/>): a 2.4 m, starved figure,
    /// one shoulder hitched up, its long neck jutting forward, its head stitched shut from crown to chin in two
    /// halves; arms hanging past the knees with long clawed fingers; loose legs whose shins thin to nothing above
    /// the ground; sometimes extra, smaller arms out of the ribs. At rest only the fingers' bones are turned, so a
    /// pose is just each bone's rotation. Close up it wears the detailed mesh, further off the light one.
    /// </summary>
    public sealed class ScourRig
    {
        /// <summary>An arm's bones. Extra ones also have how far they splay out from its side.</summary>
        public sealed class Arm
        {
            public Transform Shoulder, Elbow, Wrist, Drips;
            public readonly Transform[,] Finger = new Transform[ScourBody.Fingers, ScourBody.FingerJoints];
            public Quaternion FingerTurn;
            public Vector3 Splay;
        }

        readonly List<(SkinnedMeshRenderer renderer, ScourBody.Figure figure)> skins = new List<(SkinnedMeshRenderer, ScourBody.Figure)>();

        public Transform Root { get; private set; }
        public Transform Hips, SpineLow, SpineMid, Chest, Neck1, Neck2, Head, Tongue, Threads;
        /// <summary>The two sides (0 its left, 1 its right) of its head, the teeth down their edges, its legs.</summary>
        public readonly Transform[] HeadHalf = new Transform[2], Teeth = new Transform[2], Thigh = new Transform[2], Knee = new Transform[2];
        public readonly Arm[] Arms = new Arm[2];
        public readonly List<Arm> ExtraArms = new List<Arm>();

        /// <summary>Build it under <paramref name="parent"/>, <paramref name="height"/> metres tall.</summary>
        public void Build(Transform parent, float height, int extraArmPairs, System.Random rng)
        {
            Root = new GameObject("Rig").transform;
            Root.gameObject.layer = Layers.Entities;
            Root.SetParent(parent, false);
            Root.localScale = Vector3.one * (height / 2.4f);

            var bones = Wear(ScourBody.Body, Root);
            Hips = bones["Hips"];
            SpineLow = bones["SpineLow"];
            SpineMid = bones["SpineMid"];
            Chest = bones["Chest"];
            Neck1 = bones["Neck1"];
            Neck2 = bones["Neck2"];
            Head = bones["Head"];
            Tongue = bones["Tongue"];
            Threads = bones["Threads"];
            for (int side = 0; side < 2; side++)
            {
                string s = side == 0 ? "L" : "R";
                HeadHalf[side] = bones["Head" + s];
                Teeth[side] = bones["Teeth" + s];
                Thigh[side] = bones["Thigh" + s];
                Knee[side] = bones["Knee" + s];
                Arms[side] = ArmOf(bones, s);
            }

            for (int pair = 0; pair < extraArmPairs; pair++)
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                var holder = new GameObject("Extra Arm").transform;
                holder.gameObject.layer = Layers.Entities;
                holder.SetParent(SpineMid, false);
                holder.position = Root.TransformPoint(new Vector3(0.13f * s, 1.68f - pair * 0.2f, -0.02f));
                holder.localScale = Vector3.one * Range(rng, 0.75f, 0.9f);
                var arm = ArmOf(Wear(ScourBody.Arm(side), holder), side == 0 ? "L" : "R");
                arm.Splay = new Vector3(Range(rng, -10f, 25f), 0f, s * Range(rng, 14f, 36f));
                ExtraArms.Add(arm);
            }
            SetDetail(false);
        }

        /// <summary>The detailed meshes, or the light ones for further off.</summary>
        public void SetDetail(bool near)
        {
            foreach (var (renderer, figure) in skins)
            {
                renderer.sharedMesh = near ? figure.NearMesh : figure.FarMesh;
                renderer.localBounds = new Bounds(new Vector3(0f, 1.2f, 0.1f), new Vector3(3.4f, 4f, 3.4f)); // (wherever its arms go)
            }
        }

        /// <summary>What its body is made of, and its shins.</summary>
        public void SetMaterials(Material body, Material shins)
        {
            foreach (var (renderer, figure) in skins)
                renderer.sharedMaterials = figure.Far.Shade.Count > 0 ? new[] { body, shins } : new[] { body };
        }

        // A figure's bones under a parent, and its skin on them.
        Dictionary<string, Transform> Wear(ScourBody.Figure figure, Transform parent)
        {
            var bones = new Transform[figure.Bones.Count];
            var named = new Dictionary<string, Transform>();
            for (int i = 0; i < bones.Length; i++)
            {
                var b = figure.Bones[i];
                var t = bones[i] = named[b.Name] = new GameObject(b.Name).transform;
                t.gameObject.layer = Layers.Entities;
                bool top = b.Parent < 0;
                Quaternion back = top ? Quaternion.identity : Quaternion.Inverse(figure.Bones[b.Parent].Turn);
                t.SetParent(top ? parent : bones[b.Parent], false);
                t.localPosition = back * (b.At - (top ? Vector3.zero : figure.Bones[b.Parent].At));
                t.localRotation = back * b.Turn;
            }
            var renderer = parent.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = figure.FarMesh;
            renderer.bones = bones;
            renderer.rootBone = parent;
            renderer.updateWhenOffscreen = false;
            skins.Add((renderer, figure));
            return named;
        }

        static Arm ArmOf(Dictionary<string, Transform> bones, string side)
        {
            var arm = new Arm { Shoulder = bones["Shoulder" + side], Elbow = bones["Elbow" + side], Wrist = bones["Wrist" + side], Drips = bones["Drips" + side] };
            for (int f = 0; f < ScourBody.Fingers; f++)
            for (int j = 0; j < ScourBody.FingerJoints; j++)
                arm.Finger[f, j] = bones["Finger" + side + f + j];
            arm.FingerTurn = arm.Finger[0, 0].localRotation;
            return arm;
        }

        static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
