using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# steering rules of a waiting enemy on the ring around the player: when it circles instead of
    /// chasing, the velocity it wants for a <see cref="CrowdMode"/>, how its neighbours push it apart and when one
    /// blocks its strafe. Everything is on the ground plane (y is ignored); a strafe sign of +1 goes clockwise seen
    /// from above, -1 counter-clockwise.
    /// </summary>
    public static class CrowdSteering
    {
        private const float Epsilon = 1e-4f;

        /// <summary>Radius of the ring waiting enemies hold: the attack range plus the ring margin.</summary>
        public static float RingRadius(float attackRange, EnemyCrowdSettings s) => attackRange + s.RingMargin;

        /// <summary>
        /// True when an enemy at <paramref name="distance"/> from the player should circle (if it has no slot):
        /// inside ring + enter band, or, once circling, until beyond ring + exit band, so it does not flicker
        /// between circling and chasing at the edge.
        /// </summary>
        public static bool InCircleZone(bool circling, float distance, float ringRadius, EnemyCrowdSettings s)
        {
            float limit = ringRadius + (circling ? s.ExitBand : s.EnterBand);
            return distance <= limit;
        }

        /// <summary>Unit direction of the strafe at <paramref name="fromPlayer"/> (the enemy's offset from the player).</summary>
        public static Vector3 Tangent(Vector3 fromPlayer, int strafeSign)
        {
            Vector3 r = RadialDirection(fromPlayer);
            return new Vector3(r.z, 0f, -r.x) * (strafeSign >= 0 ? 1f : -1f);
        }

        /// <summary>
        /// Velocity the enemy wants: the mode's motion along the ring and toward or away from the player, plus the
        /// spacing push, clamped to the max speed. Strafe and Pause also pull it back onto the ring; Taunt keeps it in
        /// place apart from the spacing push.
        /// </summary>
        public static Vector3 Compose(
            Vector3 fromPlayer, float ringRadius, CrowdMode mode, int strafeSign, EnemyCrowdSettings s, Vector3 separation)
        {
            fromPlayer.y = 0f;
            separation.y = 0f;
            Vector3 radialDir = RadialDirection(fromPlayer);
            float distance = fromPlayer.magnitude;

            float radial;
            float tangential = 0f;
            switch (mode)
            {
                case CrowdMode.StepBack:
                    radial = s.StepBackSpeed;
                    break;
                case CrowdMode.FeintIn:
                    radial = -s.FeintSpeed;
                    break;
                case CrowdMode.FeintOut:
                    radial = s.FeintOutSpeed;
                    break;
                case CrowdMode.Taunt:
                    radial = 0f;
                    break;
                case CrowdMode.Strafe:
                    radial = RingPull(distance, ringRadius, s);
                    tangential = s.StrafeSpeed;
                    break;
                default:
                    radial = RingPull(distance, ringRadius, s);
                    break;
            }

            Vector3 v = radialDir * radial + Tangent(fromPlayer, strafeSign) * tangential + separation;
            return Vector3.ClampMagnitude(v, s.MaxSpeed);
        }

        /// <summary>
        /// Push away from every neighbour closer than the spacing radius: the spacing strength when touching,
        /// fading linearly to 0 at the radius. A neighbour on the same spot pushes nothing (no direction).
        /// </summary>
        public static Vector3 Separation(Vector3 self, IReadOnlyList<Vector3> neighbours, EnemyCrowdSettings s)
        {
            float radius = s.SpacingRadius;
            Vector3 push = Vector3.zero;
            if (!(radius > 0f) || neighbours == null)
            {
                return push;
            }

            for (int i = 0; i < neighbours.Count; i++)
            {
                Vector3 away = self - neighbours[i];
                away.y = 0f;
                float d = away.magnitude;
                if (d < Epsilon || d >= radius)
                {
                    continue;
                }

                push += away / d * (s.SpacingStrength * (1f - d / radius));
            }

            return push;
        }

        /// <summary>True when a neighbour within the spacing radius lies ahead in the strafe direction.</summary>
        public static bool IsBlockedAhead(
            Vector3 self, Vector3 fromPlayer, int strafeSign, IReadOnlyList<Vector3> neighbours, EnemyCrowdSettings s)
        {
            if (neighbours == null)
            {
                return false;
            }

            Vector3 ahead = Tangent(fromPlayer, strafeSign);
            float radiusSqr = s.SpacingRadius * s.SpacingRadius;
            for (int i = 0; i < neighbours.Count; i++)
            {
                Vector3 to = neighbours[i] - self;
                to.y = 0f;
                if (to.sqrMagnitude < radiusSqr && Vector3.Dot(to, ahead) > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private static float RingPull(float distance, float ringRadius, EnemyCrowdSettings s)
        {
            float pull = (ringRadius - distance) * s.RadialGain;
            return Mathf.Clamp(pull, -s.MaxSpeed, s.MaxSpeed);
        }

        // Away from the player; an enemy on the player's spot uses world forward so the rules stay defined.
        private static Vector3 RadialDirection(Vector3 fromPlayer)
        {
            fromPlayer.y = 0f;
            float d = fromPlayer.magnitude;
            return d > Epsilon ? fromPlayer / d : Vector3.forward;
        }
    }
}
