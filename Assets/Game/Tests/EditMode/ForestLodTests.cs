using Game.World.Build;
using Game.World.Generation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // A tree far off is the same tree with less in it, not another tree: its outline at every level of detail
    // stays close to the full one's (it used to change, the random draws running differently per level).
    public class ForestLodTests
    {
        static void Close(Bounds full, Bounds far, string what)
        {
            float size = full.size.magnitude;
            Assert.Less((far.center - full.center).magnitude, size * 0.12f, $"{what}: centre moved");
            Assert.Less((far.size - full.size).magnitude, size * 0.2f, $"{what}: size changed");
        }

        [Test]
        public void GnarledTrees_KeepTheirShape_AtEveryLevel()
        {
            for (int seed = 1; seed <= 8; seed++)
                foreach (bool living in new[] { true, false }) // (without a hollow: the far ones leave it out)
                {
                    var (w0, c0, _) = GnarledTree.Build(new System.Random(seed), 13f, living, 0, hollow: false);
                    for (int lod = 1; lod < 3; lod++)
                    {
                        var (w, c, _) = GnarledTree.Build(new System.Random(seed), 13f, living, lod, hollow: false);
                        Close(w0.Bounds, w.Bounds, $"gnarled {seed} wood LOD{lod}");
                        if (living) Close(c0.Bounds, c.Bounds, $"gnarled {seed} cover LOD{lod}");
                    }
                }
        }

        // The plan keeps the giant and the lamps' sky clear by these heights and spreads.
        [Test]
        public void GnarledTrees_AreAsTallAndWideAsThePlanThinks()
        {
            for (int v = 0; v < TreeShapes.PineVariants; v++)
                for (int seed = 1; seed <= 5; seed++)
                {
                    float height = TreeShapes.Height(TreeKind.Pine, v);
                    var (wood, _, boughs) = GnarledTree.Build(new System.Random(seed * 31 + v), height, true);
                    Assert.AreEqual(height, wood.Bounds.max.y, height * 0.12f, $"variant {v}, seed {seed}: height");
                    Assert.Less(wood.Bounds.extents.x, TreeShapes.CrownRadius(TreeKind.Pine) * 1.3f, $"variant {v}, seed {seed}: spread");
                    Assert.Greater(boughs.Length, 10);
                }
        }

        [Test]
        public void DeadTrees_KeepTheirShape_AtEveryLevel()
        {
            for (int seed = 1; seed <= 8; seed++)
            {
                var full = ForestMeshes.DeadTree(new System.Random(seed), 12f, 0).Bounds;
                for (int lod = 1; lod < 3; lod++)
                    Close(full, ForestMeshes.DeadTree(new System.Random(seed), 12f, lod).Bounds, $"dead tree {seed} LOD{lod}");
            }
        }
    }
}
