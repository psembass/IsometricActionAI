using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for the health spec. Every scenario runs against the plain C# model.</summary>
    public sealed class HealthTests
    {
        private static Health Make(int max = 100, int startHp = -1)
        {
            var h = new Health(max);
            if (startHp >= 0 && startHp < max)
            {
                h.TakeDamage(new DamageInfo(max - startHp));
            }
            return h;
        }

        // --- construction (2.1) ---

        [Test]
        public void NewHealthStartsAtMax()
        {
            var h = new Health(100);
            Assert.AreEqual(100, h.CurrentHp);
            Assert.AreEqual(100, h.MaxHp);
            Assert.IsFalse(h.IsDead);
            Assert.IsFalse(h.IsInvulnerable);
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void InvalidMaxHpThrows(int max)
        {
            var ex = Assert.Throws<System.ArgumentOutOfRangeException>(() => new Health(max));
            StringAssert.Contains(max.ToString(), ex.Message);
        }

        [Test]
        public void DefaultDamageInfoIsNeutral()
        {
            Assert.AreEqual(Team.Neutral, default(DamageInfo).SourceTeam);
        }

        // --- damage (2.2) ---

        [Test]
        public void NormalHitReducesHp()
        {
            var h = Make();
            h.TakeDamage(new DamageInfo(30));
            Assert.AreEqual(70, h.CurrentHp);
        }

        [Test]
        public void OverkillClampsAtZero()
        {
            var h = Make(100, 20);
            h.TakeDamage(new DamageInfo(50));
            Assert.AreEqual(0, h.CurrentHp);
        }

        [Test]
        public void TeamDoesNotChangeDamage()
        {
            var h = Make();
            h.TakeDamage(new DamageInfo(10, null, Team.Player));
            Assert.AreEqual(90, h.CurrentHp);
            h.TakeDamage(new DamageInfo(10, null, Team.Enemy));
            Assert.AreEqual(80, h.CurrentHp);
        }

        [TestCase(0f)]
        [TestCase(0.5f)]
        public void StunSecondsDoNotChangeTheDamageAndAreReported(float stun)
        {
            var h = Make();
            DamageResult? got = null;
            h.Damaged += r => got = r;

            h.TakeDamage(new DamageInfo(10, null, Team.Player, stun));

            Assert.AreEqual(90, h.CurrentHp);
            Assert.IsTrue(got.HasValue);
            Assert.AreEqual(10, got.Value.HpRemoved);
            Assert.AreEqual(stun, got.Value.Info.StunSeconds);
        }

        [Test]
        public void DamageInfoWithoutStunDefaultsToZero()
        {
            Assert.AreEqual(0f, new DamageInfo(10).StunSeconds);
            Assert.AreEqual(0f, default(DamageInfo).StunSeconds);
        }

        [Test]
        public void DamageWithoutSourceIsReported()
        {
            var h = Make();
            DamageResult? got = null;
            h.Damaged += r => got = r;
            h.TakeDamage(new DamageInfo(10));
            Assert.AreEqual(90, h.CurrentHp);
            Assert.IsNotNull(got);
            Assert.IsNull(got.Value.Info.Source);
            Assert.AreEqual(Team.Neutral, got.Value.Info.SourceTeam);
        }

        [Test]
        public void DamagedRaisedOnceAfterUpdate()
        {
            var h = Make();
            int calls = 0;
            DamageResult result = default;
            int hpSeenInListener = -1;
            h.Damaged += r =>
            {
                calls++;
                result = r;
                hpSeenInListener = h.CurrentHp;
            };
            h.TakeDamage(new DamageInfo(30, null, Team.Enemy));
            Assert.AreEqual(1, calls);
            Assert.AreEqual(Team.Enemy, result.Info.SourceTeam);
            Assert.AreEqual(30, result.HpRemoved);
            Assert.AreEqual(70, result.CurrentHp);
            Assert.AreEqual(70, hpSeenInListener);
        }

        [Test]
        public void OverkillReportsHpRemoved()
        {
            var h = Make(100, 20);
            DamageResult result = default;
            h.Damaged += r => result = r;
            h.TakeDamage(new DamageInfo(50));
            Assert.AreEqual(50, result.Info.Amount);
            Assert.AreEqual(20, result.HpRemoved);
        }

        // --- heal (2.3) ---

        [Test]
        public void NormalHeal()
        {
            var h = Make(100, 40);
            h.Heal(25);
            Assert.AreEqual(65, h.CurrentHp);
        }

        [Test]
        public void OverhealClampsAtMax()
        {
            var h = Make(100, 90);
            h.Heal(50);
            Assert.AreEqual(100, h.CurrentHp);
        }

        [Test]
        public void HealAtFullHpStaysAtMax()
        {
            var h = Make();
            h.Heal(10);
            Assert.AreEqual(100, h.CurrentHp);
        }

        // --- zero / negative (2.4) ---

        [Test]
        public void ZeroDamageIgnored()
        {
            var h = Make(100, 50);
            int events = 0;
            h.Damaged += _ => events++;
            h.Died += () => events++;
            h.TakeDamage(new DamageInfo(0));
            Assert.AreEqual(50, h.CurrentHp);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void NegativeDamageDoesNotHeal()
        {
            var h = Make(100, 50);
            int events = 0;
            h.Damaged += _ => events++;
            h.Died += () => events++;
            h.TakeDamage(new DamageInfo(-20));
            Assert.AreEqual(50, h.CurrentHp);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void NegativeHealDoesNotDamage()
        {
            var h = Make(100, 50);
            int events = 0;
            h.Damaged += _ => events++;
            h.Died += () => events++;
            h.Heal(-20);
            Assert.AreEqual(50, h.CurrentHp);
            Assert.AreEqual(0, events);
        }

        // --- death (2.5) ---

        [Test]
        public void LethalHitRaisesDamagedThenDied()
        {
            var h = Make(100, 10);
            var order = new List<string>();
            h.Damaged += _ => order.Add("Damaged");
            h.Died += () => order.Add("Died");
            h.TakeDamage(new DamageInfo(10));
            Assert.AreEqual(0, h.CurrentHp);
            Assert.IsTrue(h.IsDead);
            CollectionAssert.AreEqual(new[] { "Damaged", "Died" }, order);
        }

        [Test]
        public void DiedFiresExactlyOnce()
        {
            var h = Make(100, 10);
            int died = 0;
            h.Died += () => died++;
            h.TakeDamage(new DamageInfo(10));
            h.TakeDamage(new DamageInfo(10));
            h.TakeDamage(new DamageInfo(10));
            h.TakeDamage(new DamageInfo(10));
            Assert.AreEqual(1, died);
        }

        [Test]
        public void ReentrantDamageDuringLethalHitDiesOnce()
        {
            var h = Make(100, 10);
            int died = 0;
            int damaged = 0;
            h.Damaged += _ =>
            {
                damaged++;
                h.TakeDamage(new DamageInfo(5));
            };
            h.Died += () => died++;
            h.TakeDamage(new DamageInfo(10));
            Assert.AreEqual(1, died);
            Assert.AreEqual(1, damaged);
            Assert.AreEqual(0, h.CurrentHp);
        }

        [Test]
        public void DamageAfterDeathIgnored()
        {
            var h = Make(100, 10);
            h.TakeDamage(new DamageInfo(10));
            int events = 0;
            h.Damaged += _ => events++;
            h.TakeDamage(new DamageInfo(10));
            Assert.AreEqual(0, h.CurrentHp);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void HealAfterDeathIgnored()
        {
            var h = Make(100, 10);
            h.TakeDamage(new DamageInfo(10));
            h.Heal(50);
            Assert.AreEqual(0, h.CurrentHp);
            Assert.IsTrue(h.IsDead);
        }

        // --- invulnerability (2.6) ---

        [Test]
        public void InvulnerableIgnoresDamage()
        {
            var h = Make(100, 50);
            int events = 0;
            h.Damaged += _ => events++;
            h.IsInvulnerable = true;
            h.TakeDamage(new DamageInfo(30));
            Assert.AreEqual(50, h.CurrentHp);
            Assert.AreEqual(0, events);
        }

        [Test]
        public void InvulnerableSurvivesLethalHit()
        {
            var h = Make(100, 5);
            h.IsInvulnerable = true;
            h.TakeDamage(new DamageInfo(30));
            Assert.AreEqual(5, h.CurrentHp);
            Assert.IsFalse(h.IsDead);
        }

        [Test]
        public void InvulnerableCanBeHealed()
        {
            var h = Make(100, 50);
            h.IsInvulnerable = true;
            h.Heal(20);
            Assert.AreEqual(70, h.CurrentHp);
        }

        [Test]
        public void DamageAppliesAfterInvulnerabilityEnds()
        {
            var h = Make(100, 50);
            int events = 0;
            h.Damaged += _ => events++;
            h.IsInvulnerable = true;
            h.IsInvulnerable = false;
            h.TakeDamage(new DamageInfo(30));
            Assert.AreEqual(20, h.CurrentHp);
            Assert.AreEqual(1, events);
        }

        [Test]
        public void OverlappingSourcesDoNotEndEachOther()
        {
            var h = Make(100, 50);
            var move = new object();
            h.IsInvulnerable = true;
            h.AddInvulnerability(move);
            h.AddInvulnerability(move);

            h.IsInvulnerable = false;
            h.TakeDamage(new DamageInfo(30));
            Assert.AreEqual(50, h.CurrentHp, "the move's source remains");

            h.IsInvulnerable = true;
            h.RemoveInvulnerability(move);
            h.TakeDamage(new DamageInfo(30));
            Assert.AreEqual(50, h.CurrentHp, "the dash's source remains");

            h.IsInvulnerable = false;
            h.TakeDamage(new DamageInfo(30));
            Assert.AreEqual(20, h.CurrentHp);
        }
    }
}
