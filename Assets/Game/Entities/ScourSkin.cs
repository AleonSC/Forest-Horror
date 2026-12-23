using System.Collections.Generic;
using Game.Audio;
using Game.Core;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Game.Entities
{
    /// <summary>
    /// What a scour leaves when it's driven off: only its skin. A copy of its body as it stood empties, hangs flat
    /// for a moment, then drops in a wet heap (<see cref="SkinFold"/> is the shape of it). The heap lies there a
    /// while, then sinks into the ground. If it was you who drove it off, whatever was wearing it walks to you
    /// (<see cref="ScourSteps"/>).
    /// </summary>
    public sealed class ScourSkin : MonoBehaviour
    {
        const int MaxLying = 4;
        const float Empty = 0.45f, Hang = 0.15f, Fall = 0.5f; // (seconds)
        const float SinkTime = 4f, SinkBy = 0.45f;
        const float StepsAfter = 0.7f; // (from its landing)

        static readonly List<ScourSkin> lying = new List<ScourSkin>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => lying.Clear();

        sealed class Piece
        {
            public Mesh Mesh;
            public NativeArray<Vector3> Standing, Now;
        }

        [BurstCompile]
        struct Folding : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Vector3> Standing;
            [WriteOnly] public NativeArray<Vector3> Now;
            public float Slack, Fallen;
            public Vector2 Slope;
            public void Execute(int i) => Now[i] = SkinFold.At(Standing[i], Slack, Fallen, Slope);
        }

        readonly List<Piece> pieces = new List<Piece>();
        readonly Dictionary<Material, Material> insideOut = new Dictionary<Material, Material>();
        Vector2 slope;
        Vector3 rest;
        float age, liesFor;
        bool walks, landed, settled, walked;

        /// <summary>
        /// Drop the skin of this body, as it stands now (hide the body itself after). It lies for this many seconds.
        /// <paramref name="walks"/>: what was in it comes to you.
        /// </summary>
        public static void Leave(ScourLook body, float height, float liesFor, bool walks)
        {
            var shape = body.TakeShape();
            if (shape.Count == 0) return;
            while (lying.Count >= MaxLying) lying[0].Remove();
            var go = new GameObject("Scour skin") { layer = Layers.Entities };
            if (Services.TryGet<GameRoot>(out var root)) go.transform.SetParent(root.transform, true);
            Vector3 at = body.transform.position;
            Vector3 up = Vector3.up;
            if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out var hit, 6f, Layers.Mask(Layers.Ground), QueryTriggerInteraction.Ignore))
            {
                at.y = hit.point.y;
                up = hit.normal;
            }
            go.transform.SetPositionAndRotation(at, body.transform.rotation);
            go.transform.localScale = Vector3.one * (height * body.transform.localScale.y / 2.4f);
            var skin = go.AddComponent<ScourSkin>();
            lying.Add(skin);
            skin.liesFor = liesFor;
            skin.walks = walks;
            skin.rest = at;
            Vector3 n = Quaternion.Inverse(go.transform.rotation) * up;
            skin.slope = n.y > 0.3f ? new Vector2(-n.x / n.y, -n.z / n.y) : Vector2.zero;
            foreach (var part in shape) skin.Add(part);
            skin.Fold(0f, 0f);
        }

        void Add(ScourLook.Shape part)
        {
            var mesh = part.Mesh;
            mesh.MarkDynamic();
            var toFrame = transform.worldToLocalMatrix * part.ToWorld;
            var points = mesh.vertices;
            for (int i = 0; i < points.Length; i++) points[i] = toFrame.MultiplyPoint3x4(points[i]);
            pieces.Add(new Piece
            {
                Mesh = mesh,
                Standing = new NativeArray<Vector3>(points, Allocator.Persistent),
                Now = new NativeArray<Vector3>(points.Length, Allocator.Persistent),
            });
            mesh.bounds = new Bounds(new Vector3(0f, 1.1f, 0f), new Vector3(5f, 5f, 5f)); // (wherever it falls)

            var go = new GameObject("Skin") { layer = Layers.Entities };
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            var materials = part.Materials;
            for (int i = 0; i < materials.Length; i++) materials[i] = BothSides(materials[i]);
            r.sharedMaterials = materials;
        }

        // Folded over, its inside shows.
        Material BothSides(Material m)
        {
            if (m == null) return null;
            if (insideOut.TryGetValue(m, out var made)) return made;
            made = new Material(m) { name = m.name + " (empty)" };
            if (made.HasProperty("_DoubleSidedEnable"))
            {
                made.SetFloat("_DoubleSidedEnable", 1f);
                if (made.HasProperty("_DoubleSidedNormalMode")) made.SetFloat("_DoubleSidedNormalMode", 1f);
                HDMaterial.ValidateMaterial(made);
            }
            return insideOut[m] = made;
        }

        void Update()
        {
            if (!GameFlow.IsPlaying) return;
            age += Time.deltaTime;
            const float falls = Empty + Hang, lands = falls + Fall;
            if (!settled)
            {
                float fall = Mathf.Clamp01((age - falls) / Fall);
                Fold(Mathf.SmoothStep(0f, 1f, age / Empty), fall * fall);
                if (!landed && fall > 0.55f)
                {
                    landed = true;
                    if (Services.TryGet<SoundPlayer>(out var sounds))
                        sounds.Play(Sound.SkinDrop, transform.position + Vector3.up * 0.2f, MixerNames.Entities, 0.9f, Random.Range(0.92f, 1.06f), 30f);
                }
                settled = fall >= 1f;
                if (settled) LetGo();
            }
            if (walks && !walked && age > lands + StepsAfter)
            {
                walked = true;
                ScourSteps.Begin(transform.position);
            }
            float sink = (age - lands - liesFor) / SinkTime;
            if (sink > 0f) transform.position = rest + Vector3.down * (SinkBy * sink);
            if (sink >= 1f) Remove();
        }

        void Fold(float slack, float fallen)
        {
            foreach (var p in pieces)
            {
                new Folding { Standing = p.Standing, Now = p.Now, Slack = slack, Fallen = fallen, Slope = slope }.Schedule(p.Now.Length, 512).Complete();
                p.Mesh.SetVertices(p.Now, 0, p.Now.Length, MeshUpdateFlags.DontRecalculateBounds);
                p.Mesh.RecalculateNormals(MeshUpdateFlags.DontRecalculateBounds);
            }
        }

        // It's down and won't move again.
        void LetGo()
        {
            foreach (var p in pieces)
            {
                if (p.Standing.IsCreated) p.Standing.Dispose();
                if (p.Now.IsCreated) p.Now.Dispose();
            }
        }

        void Remove()
        {
            lying.Remove(this);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            lying.Remove(this);
            LetGo();
            foreach (var p in pieces) if (p.Mesh != null) Destroy(p.Mesh);
            foreach (var m in insideOut.Values) if (m != null) Destroy(m);
        }
    }
}
