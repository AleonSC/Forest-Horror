using UnityEngine;

namespace Game.Entities
{
    /// <summary>The shapes a scour holds. Each creep shows it in a new one, so looking back is never the same.</summary>
    public enum ScourPose { Neutral, HeadTilt, Reach, Crouch, TurnedAway, ArmsUp, HangingHead, Peek, Lunge, PeekHidden }

    /// <summary>A pose: rotations (degrees) for the main bones, a drop of the whole body, and how curled the fingers are.</summary>
    public struct PoseShape
    {
        public Vector3 Hips, Spine, Chest, Neck, Head;
        public Vector3 ShoulderL, ShoulderR, ElbowL, ElbowR, WristL, WristR;
        public float Drop;      // metres the body sinks (crouching)
        public float Curl;      // 0 open, 1 clenched
        public Vector3 Extra;   // the extra arms
        public float Tuck;      // 0 they splay out from its sides, 1 held in

        /// <summary>The pose's shape. <paramref name="side"/> (-1 or 1) mirrors the one-sided poses.</summary>
        public static PoseShape For(ScourPose pose, int side)
        {
            float s = side < 0 ? -1f : 1f;
            // Left/right shoulder: positive Z swings an arm toward +x, so "out" is -Z for the left, +Z for the right.
            var p = new PoseShape { Spine = new Vector3(5f, 0f, 0f), ShoulderL = new Vector3(0f, 0f, -4f), ShoulderR = new Vector3(0f, 0f, 4f), Curl = 0.35f, Extra = new Vector3(-20f, 0f, 0f) };
            switch (pose)
            {
                case ScourPose.HeadTilt:
                    p.Head = new Vector3(5f, 0f, 38f * s);
                    p.Neck = new Vector3(10f, 0f, 8f * s);
                    break;
                case ScourPose.Reach: // one arm raised toward you, fingers spread
                    if (s > 0) { p.ShoulderR = new Vector3(-64f, -8f, 11f); p.ElbowR = new Vector3(-45f, -15f, -9f); p.WristR = new Vector3(1f, 1f, 13f); }
                    else { p.ShoulderL = new Vector3(-61f, 11f, -8f); p.ElbowL = new Vector3(-23f, 17f, -4f); p.WristL = new Vector3(-21f, -1f, -8f); }
                    p.Head = new Vector3(-8f, 0f, 0f);
                    p.Curl = 0.1f;
                    break;
                case ScourPose.Crouch: // sunk low, hunched over, looking up at you
                    p.Drop = 0.35f;
                    p.Spine = new Vector3(28f, 0f, 0f);
                    p.Chest = new Vector3(12f, 0f, 0f);
                    p.Neck = new Vector3(-25f, 0f, 0f);
                    p.Head = new Vector3(-20f, 0f, 0f);
                    p.ShoulderL = new Vector3(-25f, 0f, -6f);
                    p.ShoulderR = new Vector3(-25f, 0f, 6f);
                    break;
                case ScourPose.TurnedAway: // its back to you, head turned right round over its shoulder
                    p.Hips = new Vector3(0f, 165f * s, 0f);
                    p.Neck = new Vector3(0f, -110f * s, 0f);
                    p.Head = new Vector3(0f, -55f * s, 12f * s);
                    break;
                case ScourPose.ArmsUp:
                    p.ShoulderL = new Vector3(-165f, 0f, 10f);
                    p.ShoulderR = new Vector3(-165f, 0f, -10f);
                    p.ElbowL = p.ElbowR = new Vector3(25f, 0f, 0f);
                    p.Curl = 0.75f;
                    p.Head = new Vector3(-10f, 0f, 0f);
                    break;
                case ScourPose.HangingHead: // head lolled down on its neck, limp
                    p.Neck = new Vector3(55f, 0f, 0f);
                    p.Head = new Vector3(40f, 0f, 10f * s);
                    p.Curl = 0.6f;
                    break;
                case ScourPose.Peek: // craning round a trunk: only the tilted head out past it, and one hand curled round its edge
                    return side < 0 ? PeekRight() : PeekLeft();
                case ScourPose.PeekHidden: // tucked in behind a trunk, narrow, that hand ready, so nothing shows past its edges
                    return side < 0 ? HiddenRight() : HiddenLeft();
                case ScourPose.Lunge: // thrown forward at you, arms out, fingers spread like claws
                    p.Spine = new Vector3(32f, 0f, 0f);
                    p.Neck = new Vector3(-15f, 0f, 0f);
                    p.Head = new Vector3(-22f, 0f, 0f);
                    p.ShoulderL = new Vector3(-82f, -6f, -14f);
                    p.ElbowL = new Vector3(-37f, 13f, 12f);
                    p.WristL = new Vector3(-23f, -6f, -1f);
                    p.ShoulderR = new Vector3(-85f, 8f, 13f);
                    p.ElbowR = new Vector3(-58f, -9f, -18f);
                    p.WristR = new Vector3(-2f, 8f, 5f);
                    p.Curl = 0f;
                    p.Extra = new Vector3(-80f, 0f, 0f);
                    break;
            }
            return p;
        }

        /// <summary>Nobody in it: sagging at the waist, head lolled over, arms hanging. (Not a pose it holds: it goes slack into it.)</summary>
        public static PoseShape Limp => new PoseShape
        {
            Spine = new Vector3(16f, 0f, 3f),
            Chest = new Vector3(14f, 0f, 4f),
            Neck = new Vector3(34f, 0f, 8f),
            Head = new Vector3(22f, 0f, 22f),
            ShoulderL = new Vector3(-14f, 0f, 2f),
            ShoulderR = new Vector3(-16f, 0f, -2f),
            Curl = 0.5f,
            Extra = new Vector3(-8f, 0f, 0f),
            Tuck = 0.7f,
        };

        // Peeking round the left or right side of a trunk just ahead of it, from right behind it (worked out against
        // a trunk 0.32 m in radius: the head ends up about 0.15 m past its edge, tilted, looking round at you, that
        // side's fingers curled round the bark below it, and the other arm, the extra arms and the body all stay
        // inside its outline). Not mirror images: its right arm is longer, and its shoulders aren't level.
        static PoseShape PeekLeft() => new PoseShape
        {
            Hips = new Vector3(0f, 0f, -5f),
            Spine = new Vector3(10f, 0f, 35f),
            Chest = new Vector3(-6f, 0f, 34f),
            Neck = new Vector3(-10f, -5f, -6f),
            Head = new Vector3(9f, 10f, -19f),
            ShoulderL = new Vector3(-9f, -14f, 16f),
            ElbowL = new Vector3(-96f, 10f, 9f),
            WristL = new Vector3(-2f, 0f, -8f),
            ShoulderR = new Vector3(7f, 4f, -42f),
            ElbowR = new Vector3(0f, 0f, -20f),
            WristR = new Vector3(0f, 0f, -2f),
            Curl = 0.6f,
            Extra = new Vector3(-20f, 0f, -30f),
            Tuck = 1f,
        };

        static PoseShape PeekRight() => new PoseShape
        {
            Hips = new Vector3(0f, 0f, -3f),
            Spine = new Vector3(5f, 0f, -16f),
            Chest = new Vector3(-3f, 0f, -39f),
            Neck = new Vector3(-10f, 10f, 2f),
            Head = new Vector3(9f, -10f, 18f),
            ShoulderL = new Vector3(6f, -2f, 34f),
            ElbowL = new Vector3(1f, 0f, 18f),
            WristL = new Vector3(0f, 0f, 2f),
            ShoulderR = new Vector3(-22f, -10f, 11f),
            ElbowR = new Vector3(-113f, -11f, 4f),
            WristR = new Vector3(13f, 19f, 30f),
            Curl = 0.6f,
            Extra = new Vector3(-20f, 0f, 19f),
            Tuck = 1f,
        };

        // Tucked in behind the trunk before it peeks: the near arm folded across it, so on the way out to the peek
        // the hand comes round close behind the trunk, never out past the far side.
        static PoseShape HiddenLeft() => new PoseShape
        {
            Spine = new Vector3(-16f, 0f, 0f),
            Chest = new Vector3(14f, 0f, 0f),
            Head = new Vector3(4f, 0f, 0f),
            ShoulderL = new Vector3(17f, -73f, 29f),
            ElbowL = new Vector3(-2f, -5f, -34f),
            WristL = new Vector3(-2f, 0f, -4f),
            ShoulderR = new Vector3(7f, 6f, -15f),
            ElbowR = new Vector3(0f, 0f, 1f),
            Curl = 1f,
            Extra = new Vector3(-10f, 0f, 0f),
            Tuck = 1f,
        };

        static PoseShape HiddenRight() => new PoseShape
        {
            Spine = new Vector3(-16f, 0f, 0f),
            Chest = new Vector3(14f, 0f, 0f),
            Head = new Vector3(4f, 0f, 0f),
            ShoulderL = new Vector3(10f, -9f, 21f),
            ElbowL = new Vector3(-1f, -2f, -3f),
            ShoulderR = new Vector3(-1f, 0f, -30f),
            ElbowR = new Vector3(-9f, 11f, 21f),
            WristR = new Vector3(-1f, 0f, 2f),
            Curl = 1f,
            Extra = new Vector3(-10f, 0f, 0f),
            Tuck = 1f,
        };

        /// <summary>Between two poses.</summary>
        public static PoseShape Lerp(PoseShape a, PoseShape b, float t)
        {
            return new PoseShape
            {
                Hips = Vector3.Lerp(a.Hips, b.Hips, t), Spine = Vector3.Lerp(a.Spine, b.Spine, t), Chest = Vector3.Lerp(a.Chest, b.Chest, t),
                Neck = Vector3.Lerp(a.Neck, b.Neck, t), Head = Vector3.Lerp(a.Head, b.Head, t),
                ShoulderL = Vector3.Lerp(a.ShoulderL, b.ShoulderL, t), ShoulderR = Vector3.Lerp(a.ShoulderR, b.ShoulderR, t),
                ElbowL = Vector3.Lerp(a.ElbowL, b.ElbowL, t), ElbowR = Vector3.Lerp(a.ElbowR, b.ElbowR, t),
                WristL = Vector3.Lerp(a.WristL, b.WristL, t), WristR = Vector3.Lerp(a.WristR, b.WristR, t),
                Drop = Mathf.Lerp(a.Drop, b.Drop, t), Curl = Mathf.Lerp(a.Curl, b.Curl, t), Extra = Vector3.Lerp(a.Extra, b.Extra, t), Tuck = Mathf.Lerp(a.Tuck, b.Tuck, t),
            };
        }

        /// <summary>A random pose for after a creep (not the special ones: Peek and Lunge).</summary>
        public static ScourPose RandomCreepPose(System.Func<float> random)
        {
            ScourPose[] choices = { ScourPose.Neutral, ScourPose.HeadTilt, ScourPose.Reach, ScourPose.Crouch, ScourPose.TurnedAway, ScourPose.ArmsUp, ScourPose.HangingHead };
            return choices[Mathf.Min(choices.Length - 1, (int)(random() * choices.Length))];
        }
    }
}
