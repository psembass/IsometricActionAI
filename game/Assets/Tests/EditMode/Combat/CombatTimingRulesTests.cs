using System.Collections.Generic;
using Game.Combat;
using Game.Combat.Moves;
using Game.Enemies;
using Game.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>
    /// The combat-timing-rules spec, checked against the real assets. Exact move values are not asserted,
    /// so a retune only fails when it breaks a rule.
    /// </summary>
    public sealed class CombatTimingRulesTests
    {
        private const string RulesPath = "Assets/Data/Combat/CombatTimingRules.asset";
        private const string MobilityPath = "Assets/Data/Movement/PlayerMobilityConfig.asset";

        // Only the dash times are read here; the jump's launch speed does not matter.
        private const float AnyGravity = -9.81f;

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"{path} must load");
            return asset;
        }

        private static List<T> LoadAll<T>() where T : Object
        {
            var assets = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                assets.Add(AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            Assert.IsNotEmpty(assets, $"no {typeof(T).Name} assets found");
            return assets;
        }

        [Test]
        public void RuleValuesAreNotNegative()
        {
            Assert.IsNull(Load<CombatTimingRules>(RulesPath).Validate(), RulesPath);
        }

        [TestCase("reactionFrames")]
        [TestCase("marginFrames")]
        public void ANegativeRuleValueIsNamed(string field)
        {
            var rules = ScriptableObject.CreateInstance<CombatTimingRules>();
            try
            {
                var serialized = new SerializedObject(rules);
                serialized.FindProperty(field).intValue = -1;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                StringAssert.Contains(field, rules.Validate());
            }
            finally
            {
                Object.DestroyImmediate(rules);
            }
        }

        [TestCase(0f, 22)]
        [TestCase(0.1f, 28)]
        [TestCase(0.101f, 29)]
        public void ASlowerDodgeRaisesTheRequiredStartup(float dodgeStartupSeconds, int required)
        {
            var rules = ScriptableObject.CreateInstance<CombatTimingRules>();
            try
            {
                Assert.AreEqual(required, rules.RequiredEnemyStartupFrames(dodgeStartupSeconds));
            }
            finally
            {
                Object.DestroyImmediate(rules);
            }
        }

        [Test]
        public void EveryEnemyAttackCanBeDodgedOnReaction()
        {
            var rules = Load<CombatTimingRules>(RulesPath);
            float dodgeStartup = Load<MobilityConfig>(MobilityPath).ToTimings(AnyGravity).InvulnerabilityStart;
            int required = rules.RequiredEnemyStartupFrames(dodgeStartup);

            foreach (EnemyAttackConfig config in LoadAll<EnemyAttackConfig>())
            {
                int startup = config.ToSettings().Swing.startupFrames;
                Assert.GreaterOrEqual(startup, required,
                    $"{config.name} {EnemyAttackSettings.SwingName}: startup is {startup} frames but requires {required} " +
                    $"(reaction {rules.ReactionFrames} + dodge startup {dodgeStartup} s + margin {rules.MarginFrames}).");
            }
        }

        [Test]
        public void EveryEnemyAttackMeetsTheMinimumTelegraph()
        {
            foreach (EnemyAttackConfig config in LoadAll<EnemyAttackConfig>())
            {
                int startup = config.ToSettings().Swing.startupFrames;
                Assert.GreaterOrEqual(startup, EnemyAttackSettings.MinStartupFrames,
                    $"{config.name} {EnemyAttackSettings.SwingName}: startup is {startup} frames but the minimum telegraph is {EnemyAttackSettings.MinStartupFrames}.");
            }
        }

        [Test]
        public void EveryEnemyMovePassesValidation()
        {
            foreach (EnemyAttackConfig config in LoadAll<EnemyAttackConfig>())
            {
                Assert.IsNull(MoveValidator.Validate(EnemyAttackSettings.SwingName, config.ToSettings().Swing), config.name);
            }
        }

        [Test]
        public void EveryPlayerMovePassesValidation()
        {
            foreach (ComboConfigBase config in LoadAll<ComboConfigBase>())
            {
                ComboTimings timings = config.ToTimings();
                for (int step = 1; step <= ComboTimings.LastStep; step++)
                {
                    if (!timings.HasStep(step))
                    {
                        continue;
                    }

                    string name = timings.MoveName(step);
                    Assert.IsNull(MoveValidator.Validate(name, timings.GetStep(step).move), config.name);
                }
            }
        }
    }
}
