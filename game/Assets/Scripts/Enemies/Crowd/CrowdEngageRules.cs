using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# rules that keep unblockable hits from behind rare: an enemy outside the player's front arc must
    /// wait longer on the ring before it takes an attack slot, and it strafes toward the player's front meanwhile.
    /// Flat (ground-plane) directions.
    /// </summary>
    public static class CrowdEngageRules
    {
        private const float Epsilon = 1e-4f;

        /// <summary>
        /// True when the enemy at <paramref name="playerToEnemy"/> is within the player's front arc of
        /// <paramref name="arcDegrees"/> (centred on <paramref name="playerForward"/>). A player with no facing
        /// counts everyone as in front.
        /// </summary>
        public static bool InFrontArc(Vector3 playerForward, Vector3 playerToEnemy, float arcDegrees)
        {
            playerForward.y = 0f;
            playerToEnemy.y = 0f;
            if (playerForward.sqrMagnitude < Epsilon || playerToEnemy.sqrMagnitude < Epsilon)
            {
                return true;
            }

            return Vector3.Angle(playerForward, playerToEnemy) <= arcDegrees * 0.5f;
        }

        /// <summary>
        /// May a ready enemy take a slot? In front: yes. Behind: only after it has waited
        /// <paramref name="behindDelay"/> seconds, so a hit from behind stays possible but rare.
        /// </summary>
        public static bool MayEngage(bool inFront, float waitedSeconds, float behindDelay) =>
            inFront || waitedSeconds >= behindDelay;

        /// <summary>The strafe sign (see <see cref="CrowdSteering.Tangent"/>) that moves the enemy toward the player's front.</summary>
        public static int TowardFrontSign(Vector3 fromPlayer, Vector3 playerForward)
        {
            playerForward.y = 0f;
            return Vector3.Dot(CrowdSteering.Tangent(fromPlayer, 1), playerForward) >= 0f ? 1 : -1;
        }
    }
}
