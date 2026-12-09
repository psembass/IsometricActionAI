using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Tuning of how an enemy behaves while it waits for an attack slot: the ring it holds around the player,
    /// strafing, spacing, stepping back, feints and taunts. Edited inside <see cref="EnemyAiConfig"/>; the plain C#
    /// <see cref="CrowdCircler"/> and <see cref="CrowdSteering"/> only read it. Distances in metres, speeds in
    /// metres per second, chances 0..1.
    /// </summary>
    [Serializable]
    public sealed class EnemyCrowdSettings
    {
        [Tooltip("Off: a waiting enemy stands still in attack range, as before. Circling also needs the enemy's attack slots.")]
        [SerializeField] private bool enabled = true;

        [Header("Ring")]
        [Tooltip("The ring's radius is the attack range plus this, so waiting enemies stand just out of reach.")]
        [SerializeField, Min(0f)] private float ringMargin = 0.9f;

        [Tooltip("A chasing enemy starts circling at or inside ring radius + this.")]
        [SerializeField, Min(0f)] private float enterBand = 0.6f;

        [Tooltip("A circling enemy goes back to chasing beyond ring radius + this. At least the enter band.")]
        [SerializeField, Min(0f)] private float exitBand = 1.8f;

        [Tooltip("How hard the enemy is pulled back onto the ring: metres per second per metre off it.")]
        [SerializeField, Min(0f)] private float radialGain = 4f;

        [Tooltip("Top speed while circling.")]
        [SerializeField, Min(0f)] private float maxSpeed = 3f;

        [Tooltip("Metres per second squared while circling: how quickly the enemy changes its motion.")]
        [SerializeField, Min(0f)] private float acceleration = 14f;

        [Header("Strafe")]
        [SerializeField, Min(0f)] private float strafeSpeed = 1.5f;

        [Tooltip("Shortest strafe leg in seconds. Also the least time between two direction flips when a neighbour blocks the way.")]
        [SerializeField, Min(0f)] private float strafeSecondsMin = 0.9f;

        [SerializeField, Min(0f)] private float strafeSecondsMax = 2.4f;

        [Tooltip("Chance that a new strafe leg goes the other way.")]
        [SerializeField, Range(0f, 1f)] private float flipChance = 0.45f;

        [Tooltip("Chance that the next leg is a pause instead of a strafe.")]
        [SerializeField, Range(0f, 1f)] private float pauseChance = 0.25f;

        [SerializeField, Min(0f)] private float pauseSecondsMin = 0.3f;
        [SerializeField, Min(0f)] private float pauseSecondsMax = 0.9f;

        [Header("Spacing")]
        [Tooltip("Other enemies closer than this push this one away, and one ahead within it reverses the strafe.")]
        [SerializeField, Min(0f)] private float spacingRadius = 1.6f;

        [Tooltip("Push speed from a neighbour that touches this enemy; it fades to 0 at the spacing radius.")]
        [SerializeField, Min(0f)] private float spacingStrength = 2.5f;

        [Header("Step back")]
        [Tooltip("The player inside ring radius - this makes the enemy consider a step back.")]
        [SerializeField, Min(0f)] private float stepBackInset = 0.7f;

        [SerializeField, Range(0f, 1f)] private float stepBackChance = 0.6f;
        [SerializeField, Min(0f)] private float stepBackSpeed = 2.6f;
        [SerializeField, Min(0f)] private float stepBackSeconds = 0.45f;

        [Tooltip("Seconds after a step-back decision (taken or not) before the next one.")]
        [SerializeField, Min(0f)] private float stepBackCooldown = 1.2f;

        [Header("Feint")]
        [Tooltip("Chance that the next leg is a feint: a short step in and back out, without taking an attack slot.")]
        [SerializeField, Range(0f, 1f)] private float feintChance = 0.18f;

        [SerializeField, Min(0f)] private float feintSpeed = 3.2f;
        [SerializeField, Min(0f)] private float feintInSeconds = 0.22f;

        [Tooltip("Seconds to walk back out; the speed is chosen so the enemy ends where the feint started.")]
        [SerializeField, Min(0f)] private float feintOutSeconds = 0.35f;

        [Header("Taunt")]
        [Tooltip("Chance that the next leg is a taunt, once the taunt cooldown is over.")]
        [SerializeField, Range(0f, 1f)] private float tauntChance = 0.12f;

        [Tooltip("Seconds the enemy stands still for a taunt.")]
        [SerializeField, Min(0f)] private float tauntSeconds = 2.4f;

        [Tooltip("Seconds between two taunts of the same enemy, also counted from when it starts circling.")]
        [SerializeField, Min(0f)] private float tauntCooldown = 6f;

        [Header("Engage")]
        [Tooltip("An enemy that took an attack slot on the ring gives it back if it has not reached attack range after this many seconds.")]
        [SerializeField, Min(0f)] private float engageTimeout = 1.5f;

        public bool Enabled => enabled;
        public float RingMargin => ringMargin;
        public float EnterBand => enterBand;
        public float ExitBand => exitBand;
        public float RadialGain => radialGain;
        public float MaxSpeed => maxSpeed;
        public float Acceleration => acceleration;
        public float StrafeSpeed => strafeSpeed;
        public float StrafeSecondsMin => strafeSecondsMin;
        public float StrafeSecondsMax => strafeSecondsMax;
        public float FlipChance => flipChance;
        public float PauseChance => pauseChance;
        public float PauseSecondsMin => pauseSecondsMin;
        public float PauseSecondsMax => pauseSecondsMax;
        public float SpacingRadius => spacingRadius;
        public float SpacingStrength => spacingStrength;
        public float StepBackInset => stepBackInset;
        public float StepBackChance => stepBackChance;
        public float StepBackSpeed => stepBackSpeed;
        public float StepBackSeconds => stepBackSeconds;
        public float StepBackCooldown => stepBackCooldown;
        public float FeintChance => feintChance;
        public float FeintSpeed => feintSpeed;
        public float FeintInSeconds => feintInSeconds;
        public float FeintOutSeconds => feintOutSeconds;
        public float TauntChance => tauntChance;
        public float TauntSeconds => tauntSeconds;
        public float TauntCooldown => tauntCooldown;
        public float EngageTimeout => engageTimeout;

        /// <summary>Speed of the way back out of a feint, so it covers the distance of the way in.</summary>
        public float FeintOutSpeed => feintOutSeconds > 0f ? feintSpeed * feintInSeconds / feintOutSeconds : 0f;

        /// <summary>
        /// Returns a copy in which negative or NaN values are 0, chances are clamped to 0..1, a maximum below its
        /// minimum is raised to it and an exit band below the enter band is raised to it. <paramref name="error"/>
        /// names the first field it changed, or is null when all are valid.
        /// </summary>
        public EnemyCrowdSettings Sanitize(out string error)
        {
            error = null;
            var s = (EnemyCrowdSettings)MemberwiseClone();
            s.ringMargin = Fix(ringMargin, "Ring margin", ref error);
            s.enterBand = Fix(enterBand, "Enter band", ref error);
            s.exitBand = Fix(exitBand, "Exit band", ref error);
            s.radialGain = Fix(radialGain, "Radial gain", ref error);
            s.maxSpeed = Fix(maxSpeed, "Max speed", ref error);
            s.acceleration = Fix(acceleration, "Acceleration", ref error);
            s.strafeSpeed = Fix(strafeSpeed, "Strafe speed", ref error);
            s.strafeSecondsMin = Fix(strafeSecondsMin, "Strafe seconds min", ref error);
            s.strafeSecondsMax = Fix(strafeSecondsMax, "Strafe seconds max", ref error);
            s.flipChance = Chance(flipChance, "Flip chance", ref error);
            s.pauseChance = Chance(pauseChance, "Pause chance", ref error);
            s.pauseSecondsMin = Fix(pauseSecondsMin, "Pause seconds min", ref error);
            s.pauseSecondsMax = Fix(pauseSecondsMax, "Pause seconds max", ref error);
            s.spacingRadius = Fix(spacingRadius, "Spacing radius", ref error);
            s.spacingStrength = Fix(spacingStrength, "Spacing strength", ref error);
            s.stepBackInset = Fix(stepBackInset, "Step back inset", ref error);
            s.stepBackChance = Chance(stepBackChance, "Step back chance", ref error);
            s.stepBackSpeed = Fix(stepBackSpeed, "Step back speed", ref error);
            s.stepBackSeconds = Fix(stepBackSeconds, "Step back seconds", ref error);
            s.stepBackCooldown = Fix(stepBackCooldown, "Step back cooldown", ref error);
            s.feintChance = Chance(feintChance, "Feint chance", ref error);
            s.feintSpeed = Fix(feintSpeed, "Feint speed", ref error);
            s.feintInSeconds = Fix(feintInSeconds, "Feint in seconds", ref error);
            s.feintOutSeconds = Fix(feintOutSeconds, "Feint out seconds", ref error);
            s.tauntChance = Chance(tauntChance, "Taunt chance", ref error);
            s.tauntSeconds = Fix(tauntSeconds, "Taunt seconds", ref error);
            s.tauntCooldown = Fix(tauntCooldown, "Taunt cooldown", ref error);
            s.engageTimeout = Fix(engageTimeout, "Engage timeout", ref error);

            if (s.strafeSecondsMax < s.strafeSecondsMin)
            {
                error ??= $"Strafe seconds max ({s.strafeSecondsMax}) is below the min ({s.strafeSecondsMin}); using the min.";
                s.strafeSecondsMax = s.strafeSecondsMin;
            }

            if (s.pauseSecondsMax < s.pauseSecondsMin)
            {
                error ??= $"Pause seconds max ({s.pauseSecondsMax}) is below the min ({s.pauseSecondsMin}); using the min.";
                s.pauseSecondsMax = s.pauseSecondsMin;
            }

            if (s.exitBand < s.enterBand)
            {
                error ??= $"Exit band ({s.exitBand}) is below the enter band ({s.enterBand}); using the enter band.";
                s.exitBand = s.enterBand;
            }

            return error == null ? this : s;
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

        private static float Chance(float value, string field, ref string error)
        {
            if (value >= 0f && value <= 1f)
            {
                return value;
            }

            float fixedValue = value > 1f ? 1f : 0f;
            error ??= $"{field} must be between 0 and 1 (was {value}); using {fixedValue}.";
            return fixedValue;
        }
    }
}
