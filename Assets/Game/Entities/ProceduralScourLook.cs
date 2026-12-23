using Game.Core;
using Game.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Game.Entities
{
    /// <summary>
    /// The built-in scour (used when ScourConfig has no custom model): the sculpted figure from
    /// <see cref="ScourRig"/>, posed, its legs trailing, twitching. Its mouth is its whole head: the stitches down
    /// its face tear and the two halves swing apart on the teeth between them, lit from down its throat.
    /// </summary>
    public sealed class ProceduralScourLook : ScourLook
    {
        const float DetailDistance = 8f; // (nearer the camera than this, it's drawn in full detail)

        ScourRig rig;
        Transform throat;
        Light throatLight;
        Material bodyMat, throatMat;
        PoseShape pose, target, shown;
        float poseRate = 4f;
        Vector3 lastPosition;
        Vector3 legSwing;
        float twitchTimer = 2f;
        Vector3 twitchHead, twitchFingers;
        float lean;
        bool near, whole = true;

        public override Vector3 Chest => rig.SpineMid.position;

        protected override void BuildLook(ScourConfig config, System.Random rng)
        {
            bodyMat = s.litBody ? ScourBody.Skin : ScourBody.Shade;
            throatMat = RuntimeMaterials.Glow("Scour throat", GlareColor);
            lean = -3f + (float)rng.NextDouble() * 6f; // each one a little different

            int extraPairs = rng.NextDouble() < s.extraArmsChance ? (rng.NextDouble() < 0.5 ? 1 : 2) : 0;
            rig = new ScourRig();
            rig.Build(visual, s.height, extraPairs, rng);
            rig.SetMaterials(bodyMat, ScourBody.Shade);

            // (Everything on the bones is in the units of a 2.4 m figure: the rig is scaled to its height.)
            AddEyes(rig.HeadHalf, new[] { new Vector3(-0.038f, 0.127f, 0.09f), new Vector3(0.038f, 0.127f, 0.09f) }, 0.034f); // one goes with each half
            AddEyeLight(rig.Head, new Vector3(0f, 0.127f, 0.25f));

            // Down its throat: a glow so bright it glares, lighting the flesh and the teeth round it.
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(ball.GetComponent<Collider>());
            ball.name = "Throat";
            ball.layer = Layers.Entities;
            ball.GetComponent<Renderer>().sharedMaterial = throatMat;
            throat = ball.transform;
            throat.SetParent(rig.Head, false);
            throat.localPosition = new Vector3(0f, 0.035f, 0.03f);
            var glow = new GameObject("Throat Glow");
            glow.transform.SetParent(rig.Head, false);
            glow.transform.localPosition = new Vector3(0f, 0.09f, 0.12f);
            glow.AddHDLight(LightType.Point).affectsVolumetric = false;
            throatLight = glow.GetComponent<Light>();
            throatLight.shadows = LightShadows.None;
            throatLight.color = GlareColor;
            throatLight.range = 1.2f;
            throatLight.enabled = false;
            AddGlare(rig.Head, new Vector3(0f, 0.07f, 0.12f), Quaternion.Euler(28f, 0f, 0f)); // out and down: a red pool on the ground

            pose = target = PoseShape.For(ScourPose.Neutral, 1);
            lastPosition = transform.position;
            ApplyPose();
            PoseHead(0f);
        }

        // Until it's nearly whole it's only a black smear: its wet skin, flattened, would glint like glass.
        protected override void ShowDetails(bool show)
        {
            if (whole == show) return;
            whole = show;
            rig.SetMaterials(show ? bodyMat : ScourBody.Shade, ScourBody.Shade);
        }

        protected override bool IsSkin(Renderer r) => r.sharedMaterial != throatMat;

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (throatMat != null) Destroy(throatMat);
        }

        public override void SetPose(ScourPose next, int side, bool snap, float rate = 4f)
        {
            Pose = next;
            target = PoseShape.For(next, side);
            poseRate = rate;
            if (snap) pose = target;
        }

        public override void SetPeek(float amount, int side, bool snap)
        {
            Pose = ScourPose.Peek;
            target = PoseShape.Lerp(PoseShape.For(ScourPose.PeekHidden, side), PoseShape.For(ScourPose.Peek, side), Mathf.Clamp01(amount));
            poseRate = 8f;
            if (snap) pose = target;
        }

        protected override void OnVisibilityChanged(bool visible)
        {
            if (visible) lastPosition = transform.position;
            throatLight.enabled = visible && mouth > 0.01f;
            ShowDetails(true);
        }

        protected override void Animate(float dt, float open)
        {
            pose = PoseShape.Lerp(pose, target, 1f - Mathf.Exp(-poseRate * dt));
            UpdateTwitch(dt);
            UpdateLegs(dt);
            ApplyPose();
            PoseHead(open);
            UpdateDetail();
        }

        void ApplyPose()
        {
            shown = PoseShape.Lerp(pose, PoseShape.Limp, Slack); // (the life going out of it)
            rig.Root.localPosition = Vector3.down * shown.Drop * s.height / 2.4f;
            rig.Hips.localRotation = Quaternion.Euler(shown.Hips);
            rig.SpineLow.localRotation = Quaternion.Euler(shown.Spine * 0.5f);
            rig.SpineMid.localRotation = Quaternion.Euler(shown.Spine * 0.5f + new Vector3(lean, 0f, 0f));
            rig.Chest.localRotation = Quaternion.Euler(shown.Chest);
            rig.Neck1.localRotation = Quaternion.Euler(shown.Neck * 0.5f);
            rig.Neck2.localRotation = Quaternion.Euler(shown.Neck * 0.5f);
            rig.Head.localRotation = Quaternion.Euler(shown.Head + twitchHead * (1f - Slack));
            PoseArm(rig.Arms[0], shown.ShoulderL, shown.ElbowL, shown.WristL);
            PoseArm(rig.Arms[1], shown.ShoulderR, shown.ElbowR, shown.WristR);
            foreach (var arm in rig.ExtraArms) PoseArm(arm, shown.Extra + arm.Splay * (1f - shown.Tuck), Vector3.zero, Vector3.zero);
            for (int i = 0; i < 2; i++)
            {
                rig.Thigh[i].localRotation = Quaternion.Euler(legSwing.x + (i == 0 ? legSwing.z : -legSwing.z), 0f, 0f);
                rig.Knee[i].localRotation = Quaternion.Euler(legSwing.x * 0.7f + 4f, 0f, 0f);
            }
        }

        void PoseArm(ScourRig.Arm arm, Vector3 shoulder, Vector3 elbow, Vector3 wrist)
        {
            arm.Shoulder.localRotation = Quaternion.Euler(shoulder);
            arm.Elbow.localRotation = Quaternion.Euler(elbow);
            arm.Wrist.localRotation = Quaternion.Euler(wrist);
            arm.Drips.rotation = rig.Root.rotation; // (wet strands: hanging straight down, however it holds its arms)
            float curl = Mathf.Lerp(-10f, 36f, shown.Curl);
            for (int f = 0; f < ScourBody.Fingers; f++)
            {
                var bend = Quaternion.Euler(curl + twitchFingers.x * (f + 1) * 0.2f, 0f, 0f);
                arm.Finger[f, 0].localRotation = arm.FingerTurn * bend;
                for (int j = 1; j < ScourBody.FingerJoints; j++) arm.Finger[f, j].localRotation = bend;
            }
        }

        // How far its head is open: 0 stitched shut, 1 split wide, up to 1.6 gaping. The halves fall away to either
        // side and swing open at the front, the teeth sliding out along their edges, threads stretching between.
        void PoseHead(float open)
        {
            float some = Mathf.Clamp01(open);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                rig.HeadHalf[i].localPosition = new Vector3(side * 0.012f, -0.03f, 0f) * some;
                rig.HeadHalf[i].localRotation = Quaternion.Euler(0f, side * 16f * open, -side * 25f * open);
                rig.Teeth[i].localScale = new Vector3(Mathf.Lerp(0.2f, 1f, open), 1f, 1f);
            }
            rig.Threads.localScale = new Vector3(Mathf.Max(open, 0.001f), 1f, 1f);
            rig.Tongue.localScale = Vector3.one * Mathf.Clamp(open * 3f, 0.001f, 1f); // (drawn back in while it's shut)
            throat.localScale = new Vector3(0.06f, 0.1f, 0.05f) * Mathf.Max(some, 0.001f);
            throatLight.enabled = some > 0.01f;
            throatLight.intensity = s.mouthGlare * 0.1f * open * (1f - Slack);
            RuntimeMaterials.SetGlow(throatMat, GlareColor * s.throatGlow * some * (1f - Slack));
        }

        void UpdateDetail()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float reach = near ? DetailDistance + 1f : DetailDistance; // (not flickering between the two at the edge)
            bool wanted = (cam.transform.position - transform.position).sqrMagnitude < reach * reach;
            if (wanted == near) return;
            near = wanted;
            rig.SetDetail(near);
        }

        // The legs hang loose: they trail behind when it moves and sway a little when it doesn't.
        void UpdateLegs(float dt)
        {
            Vector3 v = dt > 0f ? (transform.position - lastPosition) / dt : Vector3.zero;
            lastPosition = transform.position;
            if (v.sqrMagnitude > 400f) v = Vector3.zero; // (a creep is a jump, not a run)
            float forward = Vector3.Dot(v, transform.forward);
            float t = Time.time;
            Vector3 want = new Vector3(Mathf.Clamp(forward * 22f, -35f, 55f) + Mathf.Sin(t * 1.3f) * 4f, 0f, Mathf.Sin(t * 0.9f) * 5f);
            legSwing = Vector3.Lerp(legSwing, want, 1f - Mathf.Exp(-3f * dt));
        }

        // Every few seconds, a jerk of the head or a spasm of the fingers.
        void UpdateTwitch(float dt)
        {
            twitchTimer -= dt;
            if (twitchTimer <= 0f)
            {
                twitchTimer = Random.Range(1.5f, 5f);
                if (Random.value < 0.6f) twitchHead = new Vector3(Random.Range(-14f, 14f), Random.Range(-18f, 18f), Random.Range(-20f, 20f));
                else twitchFingers = new Vector3(Random.Range(20f, 40f), 0f, 0f);
            }
            twitchHead = Vector3.Lerp(twitchHead, Vector3.zero, 1f - Mathf.Exp(-9f * dt));
            twitchFingers = Vector3.Lerp(twitchFingers, Vector3.zero, 1f - Mathf.Exp(-6f * dt));
        }
    }
}
