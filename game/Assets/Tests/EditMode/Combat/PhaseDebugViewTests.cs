using Game.Combat;
using Game.Combat.Moves;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>Colour choice of the phase debug view, and that its tint never disturbs the hit flash.</summary>
    public sealed class PhaseDebugViewTests
    {
        [Test]
        public void PhasesHaveTheirColoursAndHitstopWins()
        {
            var colors = ScriptableObject.CreateInstance<PhaseDebugColors>();
            try
            {
                Assert.AreEqual(Color.yellow, colors.TintFor(MovePhase.Startup, false));
                Assert.AreEqual(Color.red, colors.TintFor(MovePhase.Active, false));
                Assert.AreEqual(Color.blue, colors.TintFor(MovePhase.Recovery, false));
                Assert.IsNull(colors.TintFor(MovePhase.None, false));
                Assert.AreEqual(Color.white, colors.TintFor(MovePhase.Active, true));
                Assert.AreEqual(Color.white, colors.TintFor(MovePhase.None, true));
            }
            finally
            {
                Object.DestroyImmediate(colors);
            }
        }

        [Test]
        public void ClearingTheDebugTintKeepsTheFlash()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var tint = cube.AddComponent<CharacterTint>();
                var renderer = cube.GetComponent<Renderer>();
                var block = new MaterialPropertyBlock();

                tint.SetEmission(Color.green);
                tint.SetBaseColor(Color.red);
                tint.SetBaseColor(null);

                renderer.GetPropertyBlock(block);
                Assert.IsTrue(block.HasColor("_EmissionColor"));
                Assert.IsFalse(block.HasColor("_BaseColor"));

                tint.SetEmission(null);
                Assert.IsFalse(renderer.HasPropertyBlock());
            }
            finally
            {
                Object.DestroyImmediate(cube);
            }
        }
    }
}
