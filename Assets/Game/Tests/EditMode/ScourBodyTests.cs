using System.Collections.Generic;
using System.IO;
using Game.Entities;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class ScourBodyTests
    {
        static ScourBody.Figure body;

        static byte[] BakedFile => File.ReadAllBytes("Assets/Game/Entities/Resources/ScourBody.bytes");
        static ScourBody.Figure Body => body ?? (body = ScourBody.MakeBody(BakedFile));

        [Test]
        public void EveryVertex_IsWhollyOnTheBones()
        {
            foreach (var shape in new[] { Body.Near, Body.Far })
            {
                int n = shape.Vertices.Count;
                Assert.AreEqual(n, shape.Normals.Count);
                Assert.AreEqual(n, shape.Uvs.Count);
                Assert.AreEqual(n, shape.Weights.Count);
                foreach (var w in shape.Weights)
                {
                    Assert.AreEqual(1f, w.weight0 + w.weight1, 1e-4f);
                    Assert.Less(w.boneIndex0, Body.Bones.Count);
                    Assert.Less(w.boneIndex1, Body.Bones.Count);
                }
                foreach (int i in shape.Skin) Assert.Less(i, n);
                foreach (int i in shape.Shade) Assert.Less(i, n);
            }
        }

        [Test]
        public void EveryBone_ComesAfterItsParent_AndMovesSomething()
        {
            var used = new HashSet<int>();
            foreach (var w in Body.Near.Weights) { used.Add(w.boneIndex0); if (w.weight1 > 0f) used.Add(w.boneIndex1); }
            for (int i = 0; i < Body.Bones.Count; i++)
            {
                Assert.Less(Body.Bones[i].Parent, i);
                Assert.IsTrue(used.Contains(i), Body.Bones[i].Name + " moves nothing");
            }
        }

        [Test]
        public void ItsFigure_StandsAsTallAsAScour_AndHangsClearOfTheGround()
        {
            float low = float.MaxValue, high = 0f;
            foreach (var v in Body.Near.Vertices) { low = Mathf.Min(low, v.y); high = Mathf.Max(high, v.y); }
            Assert.AreEqual(2.4f, high, 0.12f);
            Assert.Greater(low, 0.05f);
        }

        [Test]
        public void FarOff_ItsAFractionOfTheTriangles()
        {
            Assert.Less(Body.Far.Skin.Count * 5, Body.Near.Skin.Count);
            Assert.Greater(Body.Far.Shade.Count, 0);
        }

        [Test]
        public void AnExtraArm_HangsFromItsShoulder()
        {
            for (int side = 0; side < 2; side++)
            {
                var arm = ScourBody.MakeArm(BakedFile, side);
                Assert.AreEqual(-1, arm.Bones[0].Parent);
                Assert.AreEqual(Vector3.zero, arm.Bones[0].At);
                Assert.AreEqual(0, arm.Near.Shade.Count);
                foreach (var v in arm.Near.Vertices) Assert.Less(v.y, 0.1f);
            }
        }
    }
}
