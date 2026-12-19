using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    public sealed class CharacterTintRimTests
    {
        [Test]
        public void RimAndHitFlashAreIndependent()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var tint = cube.AddComponent<CharacterTint>();
                var renderer = cube.GetComponent<Renderer>();
                var block = new MaterialPropertyBlock();

                tint.SetRim(Color.red, 0.1f);
                tint.SetEmission(Color.white);
                renderer.GetPropertyBlock(block);
                Assert.IsTrue(block.HasColor("_RimColor"));
                Assert.AreEqual(0.1f, block.GetFloat("_RimThreshold"), 1e-5f);
                Assert.IsTrue(block.HasColor("_EmissionColor"));

                tint.SetEmission(null);
                renderer.GetPropertyBlock(block);
                Assert.IsTrue(block.HasColor("_RimColor"), "clearing the flash keeps the rim");

                tint.SetRim(null, 0.3f);
                Assert.IsFalse(renderer.HasPropertyBlock());
            }
            finally
            {
                Object.DestroyImmediate(cube);
            }
        }

        [Test]
        public void ChangingOnlyTheThresholdUpdatesTheBlock()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var tint = cube.AddComponent<CharacterTint>();
                var renderer = cube.GetComponent<Renderer>();
                var block = new MaterialPropertyBlock();

                tint.SetRim(Color.red, 0.3f);
                tint.SetRim(Color.red, 0.05f);
                renderer.GetPropertyBlock(block);
                Assert.AreEqual(0.05f, block.GetFloat("_RimThreshold"), 1e-5f);
            }
            finally
            {
                Object.DestroyImmediate(cube);
            }
        }
    }
}
