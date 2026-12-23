using Game.Entities;
using NUnit.Framework;

namespace Game.Tests
{
    public class ScourPoseTests
    {
        [Test]
        public void CreepPoses_NeverPeekOrLunge()
        {
            for (int i = 0; i < 100; i++)
            {
                float r = i / 100f;
                var pose = PoseShape.RandomCreepPose(() => r);
                Assert.AreNotEqual(ScourPose.Peek, pose);
                Assert.AreNotEqual(ScourPose.Lunge, pose);
                Assert.AreNotEqual(ScourPose.PeekHidden, pose);
            }
            Assert.AreEqual(ScourPose.HangingHead, PoseShape.RandomCreepPose(() => 0.99999f));
        }

        [Test]
        public void OneSidedPoses_Mirror()
        {
            var left = PoseShape.For(ScourPose.HeadTilt, -1);
            var right = PoseShape.For(ScourPose.HeadTilt, 1);
            Assert.AreEqual(-left.Head.z, right.Head.z, 1e-4f);
        }

        [Test]
        public void Peek_LeansToItsSide_AndGripsWithThatHand()
        {
            var left = PoseShape.For(ScourPose.Peek, 1);
            var right = PoseShape.For(ScourPose.Peek, -1);
            Assert.Greater(left.Spine.z, 0f);
            Assert.Less(right.Spine.z, 0f);
            // The arm that grips the trunk is bent right up at the elbow; the other hangs.
            Assert.Less(left.ElbowL.x, -60f);
            Assert.Greater(left.ElbowR.x, -20f);
            Assert.Less(right.ElbowR.x, -60f);
            Assert.Greater(right.ElbowL.x, -20f);
        }
    }
}
