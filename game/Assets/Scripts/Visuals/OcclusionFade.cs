using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// How much a wall point fades because it stands between the camera and the fade centre (design.md decision 15
    /// of dungeon-scene). The <c>_OCCLUSION_FADE</c> feature of <c>Game/ToonLit</c> computes the same thing per pixel;
    /// keep the two in step.
    /// </summary>
    public static class OcclusionFade
    {
        /// <summary>
        /// Fade amount from 0 (solid) to 1 (fully cut) for <paramref name="point"/>:
        /// <list type="bullet">
        /// <item>0 unless the point is more than <paramref name="margin"/> nearer the camera than the centre, measured
        /// along <paramref name="viewForward"/> (the camera's forward, unit length; the camera is orthographic).</item>
        /// <item>Then 1 within <paramref name="radius"/> - <paramref name="softness"/> of the view line through the
        /// centre, falling smoothly to 0 at <paramref name="radius"/>.</item>
        /// <item>A radius of 0 or less fades nothing.</item>
        /// </list>
        /// </summary>
        public static float Amount(Vector3 point, Vector3 center, Vector3 viewForward, float radius, float softness, float margin)
        {
            if (radius <= 0f)
            {
                return 0f;
            }

            Vector3 offset = point - center;
            float alongTowardCamera = -Vector3.Dot(offset, viewForward);
            if (alongTowardCamera <= margin)
            {
                return 0f;
            }

            float distanceFromLine = (offset + alongTowardCamera * viewForward).magnitude;
            float inner = Mathf.Max(0f, radius - Mathf.Max(0f, softness));
            return 1f - SmoothStep(inner, radius, distanceFromLine);
        }

        /// <summary>HLSL <c>smoothstep</c>: 0 at or below <paramref name="from"/>, 1 at or above <paramref name="to"/>.</summary>
        private static float SmoothStep(float from, float to, float x)
        {
            if (to <= from)
            {
                return x < to ? 0f : 1f;
            }

            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }
    }
}
