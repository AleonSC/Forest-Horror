using System.Collections.Generic;
using Game.Audio;
using Game.Core;
using Game.Player;
using Game.Rendering;
using UnityEngine;

namespace Game.Entities
{
    /// <summary>
    /// Something you can't see, walking from a scour's empty skin to you: long wet footprints, one after another,
    /// with too many toes. They stop at your feet, and something breathes behind you. It can't hurt you, and it
    /// won't step into a safe light. The prints dry up after a while.
    /// </summary>
    public sealed class ScourSteps : MonoBehaviour
    {
        const float Stride = 0.72f, Pace = 0.24f; // (metres, seconds)
        const float StopAt = 0.85f;               // from you
        const float Width = 0.24f, Length = 0.46f, Apart = 0.13f;
        const float LiftOff = 0.02f;
        const int Most = 26;
        const float Stay = 12f, Dry = 4f;
        static readonly Color Wet = new Color(0.012f, 0.005f, 0.005f, 1f);

        static Mesh sole;
        static Texture2D shape;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            sole = null;
            shape = null;
        }

        readonly List<GameObject> prints = new List<GameObject>();
        Material wet;
        Vector3 at;
        float next, stoppedAt = -1f, age;

        /// <summary>Set off from here, to wherever you are.</summary>
        public static void Begin(Vector3 from)
        {
            var go = new GameObject("Scour steps") { layer = Layers.Effects };
            if (Services.TryGet<GameRoot>(out var root)) go.transform.SetParent(root.transform, true);
            go.AddComponent<ScourSteps>().at = from;
        }

        void Awake()
        {
            if (sole == null) sole = Sole();
            if (shape == null) shape = Print();
            wet = RuntimeMaterials.LitBlended("Scour print", Wet, 0.85f, shape, 30);
            RuntimeMaterials.SetFadingEdges(wet);
        }

        void OnDestroy()
        {
            if (wet != null) Destroy(wet);
        }

        void Update()
        {
            if (!GameFlow.IsPlaying) return;
            age += Time.deltaTime;
            if (stoppedAt < 0f)
            {
                if (age >= next) Walk();
                return;
            }
            float dry = (age - stoppedAt - Stay) / Dry;
            if (dry <= 0f) return;
            Color c = Wet;
            c.a = 1f - Mathf.Clamp01(dry);
            wet.SetColor("_BaseColor", c);
            if (dry >= 1f) Destroy(gameObject);
        }

        void Walk()
        {
            next = age + Pace;
            if (!Services.TryGet<PlayerController>(out var player) || PlayerPlace.InDarkRoom || PlayerSense.OutOfReach(player) || prints.Count >= Most)
            {
                stoppedAt = age;
                return;
            }
            Vector3 to = player.transform.position - at;
            to.y = 0f;
            float left = to.magnitude - StopAt;
            if (left <= 0.05f)
            {
                Arrive(player);
                return;
            }
            Vector3 along = to.normalized;
            at += along * Mathf.Min(Stride, left);
            if (Services.TryGet<SafeZones>(out var lights) && lights.Contains(at))
            {
                stoppedAt = age;
                return;
            }
            Vector3 foot = at + Vector3.Cross(Vector3.up, along) * (prints.Count % 2 == 0 ? Apart : -Apart);
            if (!Physics.Raycast(foot + Vector3.up * 2f, Vector3.down, out var hit, 6f, Layers.Mask(Layers.Ground), QueryTriggerInteraction.Ignore)) return;
            at.y = hit.point.y;
            Vector3 toes = Vector3.ProjectOnPlane(Quaternion.Euler(0f, prints.Count % 2 == 0 ? 7f : -7f, 0f) * along, hit.normal);
            var go = new GameObject("Print") { layer = Layers.Effects };
            go.transform.SetParent(transform, true);
            go.transform.SetPositionAndRotation(hit.point + hit.normal * LiftOff, Quaternion.LookRotation(toes, hit.normal));
            go.AddComponent<MeshFilter>().sharedMesh = sole;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = wet;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            prints.Add(go);
            Play(Sound.SkinStep, hit.point, 0.55f, Random.Range(0.85f, 1.1f), 16f);
        }

        // At your feet... and then it's breathing, just behind your head.
        void Arrive(PlayerController player)
        {
            stoppedAt = age;
            if (prints.Count == 0) return; // (you were standing on it)
            Vector3 behind = player.Head.position - player.Head.forward * 0.5f;
            Play(Sound.Breath, behind, 0.9f, 0.75f, 8f);
            player.AddShake(0.35f);
        }

        static void Play(Sound sound, Vector3 where, float volume, float pitch, float range)
        {
            if (Services.TryGet<SoundPlayer>(out var sounds)) sounds.Play(sound, where, MixerNames.Entities, volume, pitch, range);
        }

        // Lying flat, toes along +Z.
        static Mesh Sole()
        {
            const float w = Width * 0.5f, l = Length * 0.5f;
            var m = new Mesh { name = "Scour print" };
            m.vertices = new[] { new Vector3(-w, 0f, -l), new Vector3(w, 0f, -l), new Vector3(-w, 0f, l), new Vector3(w, 0f, l) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.tangents = new[] { new Vector4(1f, 0f, 0f, 1f), new Vector4(1f, 0f, 0f, 1f), new Vector4(1f, 0f, 0f, 1f), new Vector4(1f, 0f, 0f, 1f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        // A narrow heel and sole, a ball, and six long toes splayed off it.
        static Texture2D Print()
        {
            const int w = 96, h = 192;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Scour print", wrapMode = TextureWrapMode.Clamp };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2((x + 0.5f) / w * 128f, (y + 0.5f) / h * 256f);
                float a = Mathf.Max(Blot(p, new Vector2(64f, 72f), new Vector2(21f, 60f), 0f), Blot(p, new Vector2(64f, 122f), new Vector2(31f, 30f), 0f));
                for (int i = 0; i < 6; i++)
                {
                    float lean = (i - 2.5f) * 0.17f;
                    Vector2 root = new Vector2(64f + (i - 2.5f) * 11f, 140f + 9f * Mathf.Sin((i + 0.5f) / 6f * Mathf.PI));
                    a = Mathf.Max(a, Blot(p, root + new Vector2(Mathf.Sin(lean), Mathf.Cos(lean)) * 32f, new Vector2(5.5f, 38f), lean));
                }
                px[y * w + x] = new Color(1f, 1f, 1f, a * Mathf.Lerp(0.75f, 1f, Mathf.PerlinNoise(x * 0.12f, y * 0.12f)));
            }
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }

        // A soft-edged ellipse, leaning this far (radians) off the upright.
        static float Blot(Vector2 p, Vector2 centre, Vector2 radii, float lean)
        {
            Vector2 d = p - centre;
            float c = Mathf.Cos(lean), s = Mathf.Sin(lean);
            var q = new Vector2((d.x * c - d.y * s) / radii.x, (d.x * s + d.y * c) / radii.y);
            return Mathf.Clamp01((1f - q.magnitude) * 5f);
        }
    }
}
