using System.Collections.Generic;

namespace Game.Combat
{
    /// <summary>One thing found in a hitbox: the health of its hurtbox and that hurtbox's team.</summary>
    public readonly struct HitCandidate
    {
        public readonly Health Health;
        public readonly Team Team;

        public HitCandidate(Health health, Team team)
        {
            Health = health;
            Team = team;
        }
    }

    /// <summary>
    /// The attacking side of a hit: its team, its own health (excluded from its hits, may be null) and,
    /// optionally, the only team it may damage. With <see cref="OnlyTarget"/> null the plain
    /// <see cref="TeamRules"/> apply.
    /// </summary>
    public readonly struct AttackerInfo
    {
        public readonly Team Team;
        public readonly Health Self;
        public readonly Team? OnlyTarget;

        public AttackerInfo(Team team, Health self, Team? onlyTarget = null)
        {
            Team = team;
            Self = self;
            OnlyTarget = onlyTarget;
        }
    }

    /// <summary>Decides which candidates in a hitbox are actually hit. Plain C#, no physics.</summary>
    public static class HitResolver
    {
        /// <summary>
        /// Appends to <paramref name="results"/>, in candidate order, every target that has health, is
        /// not the attacker, may be hit by the attacker's team, is on <see cref="AttackerInfo.OnlyTarget"/>
        /// when that is set, and was not yet hit this swing. Dead
        /// targets are returned too: <see cref="Health.TakeDamage"/> already ignores them.
        /// </summary>
        public static void Resolve(
            IReadOnlyList<HitCandidate> candidates,
            int count,
            in AttackerInfo attacker,
            SwingHitTracker tracker,
            List<Health> results)
        {
            for (int i = 0; i < count; i++)
            {
                HitCandidate candidate = candidates[i];
                if (candidate.Health == null
                    || candidate.Health == attacker.Self
                    || !TeamRules.CanHit(attacker.Team, candidate.Team)
                    || (attacker.OnlyTarget.HasValue && candidate.Team != attacker.OnlyTarget.Value)
                    || !tracker.TryMark(candidate.Health))
                {
                    continue;
                }

                results.Add(candidate.Health);
            }
        }
    }
}
