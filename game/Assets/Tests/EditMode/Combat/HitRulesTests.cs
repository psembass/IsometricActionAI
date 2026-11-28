using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>EditMode coverage for TeamRules, SwingHitTracker and HitResolver (hit-detection spec).</summary>
    public sealed class HitRulesTests
    {
        [TestCase(Team.Player, Team.Enemy, true)]
        [TestCase(Team.Player, Team.Neutral, true)]
        [TestCase(Team.Player, Team.Player, false)]
        [TestCase(Team.Enemy, Team.Enemy, false)]
        [TestCase(Team.Enemy, Team.Player, true)]
        [TestCase(Team.Enemy, Team.Neutral, true)]
        [TestCase(Team.Neutral, Team.Player, true)]
        [TestCase(Team.Neutral, Team.Enemy, true)]
        [TestCase(Team.Neutral, Team.Neutral, true)]
        public void CanHitFollowsTeams(Team attacker, Team target, bool expected)
        {
            Assert.AreEqual(expected, TeamRules.CanHit(attacker, target));
        }

        [Test]
        public void SameTargetTwiceInOneSwingMarksOnce()
        {
            var tracker = new SwingHitTracker();
            var target = new Health(100);
            tracker.Begin(1);

            Assert.IsTrue(tracker.TryMark(target));
            Assert.IsFalse(tracker.TryMark(target));
        }

        [Test]
        public void NewSwingIdMarksAgain()
        {
            var tracker = new SwingHitTracker();
            var target = new Health(100);
            tracker.Begin(1);
            tracker.TryMark(target);

            tracker.Begin(2);

            Assert.IsTrue(tracker.TryMark(target));
        }

        [Test]
        public void SameSwingIdPassedAgainDoesNotClear()
        {
            var tracker = new SwingHitTracker();
            var target = new Health(100);
            tracker.Begin(1);
            tracker.TryMark(target);

            tracker.Begin(1);

            Assert.IsFalse(tracker.TryMark(target));
        }

        [Test]
        public void NullTargetIsNeverMarked()
        {
            Assert.IsFalse(new SwingHitTracker().TryMark(null));
        }

        private static List<Health> Resolve(List<HitCandidate> candidates, AttackerInfo attacker, SwingHitTracker tracker = null)
        {
            tracker = tracker ?? new SwingHitTracker();
            tracker.Begin(1);
            var results = new List<Health>();
            HitResolver.Resolve(candidates, candidates.Count, attacker, tracker, results);
            return results;
        }

        [Test]
        public void SelfIsExcluded()
        {
            var self = new Health(100);
            var enemy = new Health(100);
            var candidates = new List<HitCandidate>
            {
                new HitCandidate(self, Team.Enemy), // even on a hittable team, it is the attacker itself
                new HitCandidate(enemy, Team.Enemy),
            };

            var results = Resolve(candidates, new AttackerInfo(Team.Player, self));

            CollectionAssert.AreEqual(new[] { enemy }, results);
        }

        [Test]
        public void AllyIsExcluded()
        {
            var ally = new Health(100);
            var candidates = new List<HitCandidate> { new HitCandidate(ally, Team.Player) };

            CollectionAssert.IsEmpty(Resolve(candidates, new AttackerInfo(Team.Player, null)));
        }

        [Test]
        public void TwoCollidersOfOneHealthGiveOneResult()
        {
            var dummy = new Health(500);
            var candidates = new List<HitCandidate>
            {
                new HitCandidate(dummy, Team.Enemy),
                new HitCandidate(dummy, Team.Enemy),
            };

            var results = Resolve(candidates, new AttackerInfo(Team.Player, null));

            CollectionAssert.AreEqual(new[] { dummy }, results);
        }

        [Test]
        public void TwoTargetsGiveTwoResultsInOrder()
        {
            var a = new Health(500);
            var b = new Health(500);
            var candidates = new List<HitCandidate>
            {
                new HitCandidate(a, Team.Enemy),
                new HitCandidate(b, Team.Neutral),
            };

            var results = Resolve(candidates, new AttackerInfo(Team.Player, null));

            CollectionAssert.AreEqual(new[] { a, b }, results);
        }

        [Test]
        public void NullHealthIsSkipped()
        {
            var dummy = new Health(500);
            var candidates = new List<HitCandidate>
            {
                new HitCandidate(null, Team.Enemy),
                new HitCandidate(dummy, Team.Enemy),
            };

            var results = Resolve(candidates, new AttackerInfo(Team.Player, null));

            CollectionAssert.AreEqual(new[] { dummy }, results);
        }

        [Test]
        public void SecondResolveInSameSwingReturnsNothing()
        {
            var dummy = new Health(500);
            var candidates = new List<HitCandidate> { new HitCandidate(dummy, Team.Enemy) };
            var tracker = new SwingHitTracker();
            var attacker = new AttackerInfo(Team.Player, null);

            Assert.AreEqual(1, Resolve(candidates, attacker, tracker).Count);
            Assert.AreEqual(0, Resolve(candidates, attacker, tracker).Count);
        }

        [Test]
        public void DeadTargetIsReturnedAndTakeDamageChangesNothing()
        {
            var dummy = new Health(10);
            dummy.TakeDamage(new DamageInfo(10));
            Assert.IsTrue(dummy.IsDead);
            int damagedEvents = 0;
            dummy.Damaged += _ => damagedEvents++;
            var candidates = new List<HitCandidate> { new HitCandidate(dummy, Team.Enemy) };

            var results = Resolve(candidates, new AttackerInfo(Team.Player, null));
            foreach (Health target in results)
            {
                target.TakeDamage(new DamageInfo(10, null, Team.Player));
            }

            CollectionAssert.AreEqual(new[] { dummy }, results);
            Assert.AreEqual(0, dummy.CurrentHp);
            Assert.AreEqual(0, damagedEvents);
        }

        // --- enemy-attack: OnlyTarget filter ---

        private static AttackerInfo EnemySwing(Health self) => new AttackerInfo(Team.Enemy, self, Team.Player);

        [Test]
        public void EnemySwingSkipsEnemyTargetAndItself()
        {
            var self = new Health(100);
            var otherOrc = new Health(100);
            var candidates = new List<HitCandidate>
            {
                new HitCandidate(self, Team.Enemy),
                new HitCandidate(otherOrc, Team.Enemy),
            };

            CollectionAssert.IsEmpty(Resolve(candidates, EnemySwing(self)));
        }

        [Test]
        public void EnemySwingHitsPlayerOncePerSwing()
        {
            var player = new Health(100);
            var candidates = new List<HitCandidate>
            {
                new HitCandidate(player, Team.Player),
                new HitCandidate(player, Team.Player),
            };
            var tracker = new SwingHitTracker();
            var attacker = EnemySwing(new Health(100));

            CollectionAssert.AreEqual(new[] { player }, Resolve(candidates, attacker, tracker));
            CollectionAssert.IsEmpty(Resolve(candidates, attacker, tracker));
        }

        [Test]
        public void EnemySwingHitsPlayerAgainInNextSwing()
        {
            var player = new Health(100);
            var candidates = new List<HitCandidate> { new HitCandidate(player, Team.Player) };
            var tracker = new SwingHitTracker();
            var attacker = EnemySwing(null);
            var results = new List<Health>();

            tracker.Begin(1);
            HitResolver.Resolve(candidates, candidates.Count, attacker, tracker, results);
            tracker.Begin(2);
            HitResolver.Resolve(candidates, candidates.Count, attacker, tracker, results);

            CollectionAssert.AreEqual(new[] { player, player }, results);
        }

        [Test]
        public void OnlyTargetPlayerSkipsNeutral()
        {
            var neutral = new Health(100);
            var player = new Health(100);
            var candidates = new List<HitCandidate>
            {
                new HitCandidate(neutral, Team.Neutral),
                new HitCandidate(player, Team.Player),
            };

            CollectionAssert.AreEqual(new[] { player }, Resolve(candidates, EnemySwing(null)));
        }

        [Test]
        public void OnlyTargetNeverOverridesOwnTeamRule()
        {
            var ally = new Health(100);
            var candidates = new List<HitCandidate> { new HitCandidate(ally, Team.Enemy) };

            CollectionAssert.IsEmpty(Resolve(candidates, new AttackerInfo(Team.Enemy, null, Team.Enemy)));
        }

        [Test]
        public void DefaultAttackerInfoHasNoOnlyTarget()
        {
            Assert.IsFalse(new AttackerInfo(Team.Player, null).OnlyTarget.HasValue);
        }

        [TestCase(Team.Player, Team.Enemy)]
        [TestCase(Team.Player, Team.Neutral)]
        [TestCase(Team.Player, Team.Player)]
        [TestCase(Team.Enemy, Team.Enemy)]
        [TestCase(Team.Enemy, Team.Player)]
        [TestCase(Team.Enemy, Team.Neutral)]
        [TestCase(Team.Neutral, Team.Player)]
        [TestCase(Team.Neutral, Team.Enemy)]
        [TestCase(Team.Neutral, Team.Neutral)]
        public void NullOnlyTargetMatchesTeamRules(Team attacker, Team target)
        {
            var health = new Health(100);
            var candidates = new List<HitCandidate> { new HitCandidate(health, target) };

            int hits = Resolve(candidates, new AttackerInfo(attacker, null, null)).Count;

            Assert.AreEqual(TeamRules.CanHit(attacker, target) ? 1 : 0, hits);
        }
    }
}
