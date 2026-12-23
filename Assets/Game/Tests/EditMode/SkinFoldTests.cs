using System.IO;
using Game.Entities;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class SkinFoldTests
    {
        static ScourBody.Figure body;
        static ScourBody.Figure Body => body ?? (body = ScourBody.MakeBody(File.ReadAllBytes("Assets/Game/Entities/Resources/ScourBody.bytes")));

        [Test]
        public void Filled_ItStandsAsItWas()
        {
            foreach (var v in Body.Far.Vertices) Assert.Less((SkinFold.At(v, 0f, 0f, Vector2.zero) - v).magnitude, 1e-5f);
        }

        [Test]
        public void Emptied_ItHangsThin()
        {
            foreach (var v in Body.Far.Vertices) Assert.Less(Mathf.Abs(SkinFold.At(v, 1f, 0f, Vector2.zero).z), Mathf.Abs(v.z) * 0.3f + 0.08f);
        }

        [Test]
        public void Fallen_ItsALowHeap_OnTheGround()
        {
            foreach (var v in Body.Near.Vertices)
            {
                var p = SkinFold.At(v, 1f, 1f, Vector2.zero);
                Assert.Greater(p.y, 0f);
                Assert.Less(p.y, 0.4f);
                Assert.Less(new Vector2(p.x, p.z).magnitude, 1.3f);
            }
        }

        [Test]
        public void Falling_NothingRises_OrJumps()
        {
            foreach (var v in Body.Far.Vertices)
            {
                var last = SkinFold.At(v, 1f, 0f, Vector2.zero);
                for (int i = 1; i <= 100; i++)
                {
                    var p = SkinFold.At(v, 1f, i / 100f, Vector2.zero);
                    Assert.Less(p.y, last.y + 0.03f);
                    Assert.Less((p - last).magnitude, 0.12f);
                    last = p;
                }
            }
        }
    }
}
