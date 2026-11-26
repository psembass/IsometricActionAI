namespace Game.Enemies
{
    /// <summary>
    /// Immutable snapshot of the enemy AI tunables, built from <see cref="EnemyAiConfig"/>.
    /// The state machine and the agent parameters only see this type, so EditMode tests construct it without assets.
    /// </summary>
    public sealed class EnemyAiSettings
    {
        public EnemyAiSettings(
            float moveSpeed,
            float acceleration,
            float turnSpeedDegrees,
            float aggroRadius,
            float loseAggroRadius,
            float attackRange,
            float attackExitMargin)
        {
            MoveSpeed = moveSpeed;
            Acceleration = acceleration;
            TurnSpeedDegrees = turnSpeedDegrees;
            AggroRadius = aggroRadius;
            LoseAggroRadius = loseAggroRadius;
            AttackRange = attackRange;
            AttackExitMargin = attackExitMargin;
        }

        /// <summary>Top speed in metres per second.</summary>
        public float MoveSpeed { get; }

        /// <summary>Metres per second squared.</summary>
        public float Acceleration { get; }

        /// <summary>Maximum turn rate in degrees per second.</summary>
        public float TurnSpeedDegrees { get; }

        /// <summary>An idle enemy notices the player at or inside this distance.</summary>
        public float AggroRadius { get; }

        /// <summary>A chasing or attacking enemy gives up beyond this distance. At least the aggro radius.</summary>
        public float LoseAggroRadius { get; }

        /// <summary>The enemy attacks at or inside this distance. At most the aggro radius.</summary>
        public float AttackRange { get; }

        /// <summary>Extra distance beyond the attack range before an attacking enemy resumes the chase.</summary>
        public float AttackExitMargin { get; }

        /// <summary>
        /// Returns a copy in which every negative or NaN field is 0, a lose radius below the aggro radius is
        /// raised to it, and an attack range above the aggro radius is lowered to it. <paramref name="error"/>
        /// names the first field it changed, or is null when all are valid.
        /// </summary>
        public EnemyAiSettings Sanitize(out string error)
        {
            error = null;
            float move = Fix(MoveSpeed, "Move speed", ref error);
            float accel = Fix(Acceleration, "Acceleration", ref error);
            float turn = Fix(TurnSpeedDegrees, "Turn speed", ref error);
            float aggro = Fix(AggroRadius, "Aggro radius", ref error);
            float lose = Fix(LoseAggroRadius, "Lose aggro radius", ref error);
            float range = Fix(AttackRange, "Attack range", ref error);
            float margin = Fix(AttackExitMargin, "Attack exit margin", ref error);

            if (lose < aggro)
            {
                error ??= $"Lose aggro radius ({lose}) must be at least the aggro radius ({aggro}); using {aggro}.";
                lose = aggro;
            }

            if (range > aggro)
            {
                error ??= $"Attack range ({range}) must not exceed the aggro radius ({aggro}); using {aggro}.";
                range = aggro;
            }

            return error == null ? this : new EnemyAiSettings(move, accel, turn, aggro, lose, range, margin);
        }

        private static float Fix(float value, string field, ref string error)
        {
            if (value >= 0f)
            {
                return value;
            }

            error ??= $"{field} must not be negative or NaN (was {value}); using 0.";
            return 0f;
        }
    }
}
