using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for "Hits that arrive after the lethal hit change nothing", against <see cref="Health"/>.</summary>
    public sealed class PlayerDeathHitRulesTests
    {
        [Test]
        public void SecondHitInTheSameFrameAfterTheLethalHitChangesNothing()
        {
            var health = new Health(100);
            health.TakeDamage(new DamageInfo(80));
            int damaged = 0, died = 0;
            health.Damaged += _ => damaged++;
            health.Died += () => died++;

            health.TakeDamage(new DamageInfo(20)); // Orc Destroyer: lethal
            health.TakeDamage(new DamageInfo(8));  // Orc Assassin, same frame

            Assert.AreEqual(1, damaged);
            Assert.AreEqual(1, died);
            Assert.AreEqual(0, health.CurrentHp);
        }

        [Test]
        public void HitOnTheBodyRaisesNothing()
        {
            var health = new Health(10);
            health.TakeDamage(new DamageInfo(10));
            int damaged = 0;
            health.Damaged += _ => damaged++;

            health.TakeDamage(new DamageInfo(8));

            Assert.AreEqual(0, damaged);
            Assert.AreEqual(0, health.CurrentHp);
        }

        [Test]
        public void ListenerThatDealsExtraDamageDuringDamagedStillGivesOneDied()
        {
            var health = new Health(10);
            int died = 0;
            health.Died += () => died++;
            health.Damaged += _ => health.TakeDamage(new DamageInfo(5));

            health.TakeDamage(new DamageInfo(10));

            Assert.AreEqual(1, died);
            Assert.AreEqual(0, health.CurrentHp);
        }
    }
}
