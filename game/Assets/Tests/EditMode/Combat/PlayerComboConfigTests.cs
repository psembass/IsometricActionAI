using Game.Combat;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// Pins the player's hit windows to the sword animation (spec hit-detection, "An attack's hit window
    /// matches the blade's visible contact"). The crossing times are the moment the sword tip first passes
    /// 1.0 m in front of the player, measured on the clips Sword_Regular_A, _B and _C at 60 Hz (see
    /// openspec/changes/attack-hit-timing/design.md). If an animation or the sword changes, remeasure and
    /// update the constants here together with the config.
    /// </summary>
    public sealed class PlayerComboConfigTests
    {
        private const string AssetPath = "Assets/Data/Combat/PlayerComboConfig.asset";

        /// <summary>How long before the blade's crossing the window may open: about one animation frame.</summary>
        private const float EarlyTolerance = 0.03f;

        private static readonly float[] BladeCrossingSeconds = { 0.228f, 0.238f, 0.652f };

        private static ComboTimings LoadTimings()
        {
            var config = AssetDatabase.LoadAssetAtPath<ComboConfig>(AssetPath);
            Assert.IsNotNull(config, $"{AssetPath} is missing.");
            ComboTimings timings = config.ToTimings();
            Assert.IsNull(timings.Validate(), "PlayerComboConfig is invalid.");
            return timings;
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void HitWindowOpensWhenTheBladeArrives(int attack)
        {
            AttackStepConfig step = LoadTimings().GetStep(attack);
            float crossing = BladeCrossingSeconds[attack - 1];

            Assert.GreaterOrEqual(step.HitStartSeconds, crossing - EarlyTolerance,
                $"Attack{attack}'s hit window opens at {step.HitStartSeconds} s, before the blade reaches the target (about {crossing} s).");
            Assert.LessOrEqual(step.HitStartSeconds, crossing + EarlyTolerance,
                $"Attack{attack}'s hit window opens at {step.HitStartSeconds} s, well after the blade reaches the target (about {crossing} s).");
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void HitWindowIsOpenAndEndsInsideTheAttack(int attack)
        {
            AttackStepConfig step = LoadTimings().GetStep(attack);

            Assert.IsTrue(step.HasHitWindow, $"Attack{attack} has an empty hit window.");
            Assert.LessOrEqual(step.HitEndSeconds, step.AttackSeconds, $"Attack{attack}'s hit window ends after the attack.");
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void HitboxReachesTheStrikeHeightBelowThePlayerOrigin(int attack)
        {
            // The origin is the middle of the body capsule, so the blade's low strike (about 1 m below it) needs a box reaching below it.
            AttackStepConfig step = LoadTimings().GetStep(attack);
            float bottom = step.hit.hitboxCenter.y - step.hit.hitboxSize.y * 0.5f;

            Assert.LessOrEqual(bottom, -0.9f, $"Attack{attack}'s hitbox bottom is at {bottom} m and misses the blade's low strike.");
        }
    }
}
