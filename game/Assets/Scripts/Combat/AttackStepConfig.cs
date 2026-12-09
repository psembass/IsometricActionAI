using System;
using Game.Combat.Moves;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// One attack of the combo, authored as a move in 60 fps frames plus its lunge, stun and hit values.
    /// Serialized inside <see cref="ComboConfig"/> and copied into <see cref="ComboTimings"/>, so the
    /// state machine never touches a Unity object. The seconds properties convert frames at 60 fps and
    /// are measured from the start of the attack (the timeline keeps counting through the recovery).
    /// </summary>
    [Serializable]
    public struct AttackStepConfig
    {
        [Tooltip("Frames at 60 fps: startup, active and recovery, plus the Hit, Chain and Cancel windows and hitstop. The attack state covers startup and active, the recovery state covers recovery.")]
        public MoveData move;

        [Tooltip("Meters moved along the facing over the lunge frames. 0 means no movement.")]
        public float lungeDistance;

        [Tooltip("Frames, from the start of the attack, over which the lunge is spread. Must not exceed startup plus active.")]
        public int lungeFrames;

        [Tooltip("Damage and hitbox. The hit window itself is the move's Hit window.")]
        public AttackHitConfig hit;

        [Tooltip("Frames an enemy hit by this attack is stunned, before the enemy's own stun scale. Must not be negative. 0 means this attack does not stun.")]
        public int stunFrames;

        [Tooltip("Meters an enemy hit by this attack is pushed away from the player, before the enemy's own knockback scale. 0 means no push.")]
        public float knockbackDistance;

        [Tooltip("Frames at 60 fps the push takes. It eases out: fast at first, settling at the end. Must be greater than zero when the knockback distance is set.")]
        public int knockbackFrames;

        public AttackStepConfig(
            MoveData move, float lungeDistance, int lungeFrames, AttackHitConfig hit, int stunFrames = 0,
            float knockbackDistance = 0f, int knockbackFrames = 0)
        {
            this.move = move;
            this.lungeDistance = lungeDistance;
            this.lungeFrames = lungeFrames;
            this.hit = hit;
            this.stunFrames = stunFrames;
            this.knockbackDistance = knockbackDistance;
            this.knockbackFrames = knockbackFrames;
        }

        /// <summary>Seconds the attack state lasts: the move's startup plus active phases.</summary>
        public float AttackSeconds => FrameTime.ToSeconds(move.ActiveEndFrame);

        /// <summary>Seconds the recovery state lasts.</summary>
        public float RecoverySeconds => FrameTime.ToSeconds(move.recoveryFrames);

        /// <summary>Seconds over which the lunge is spread.</summary>
        public float LungeSeconds => FrameTime.ToSeconds(lungeFrames);

        /// <summary>Seconds an enemy hit by this attack is stunned, before the enemy's own scale.</summary>
        public float StunSeconds => FrameTime.ToSeconds(stunFrames);

        /// <summary>Seconds the knockback push takes.</summary>
        public float KnockbackSeconds => FrameTime.ToSeconds(knockbackFrames);

        /// <summary>True when the move has a Hit window with a length, so the attack can hit.</summary>
        public bool HasHitWindow => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindow hitWindow)
            && hitWindow.endFrame > hitWindow.startFrame;

        /// <summary>Seconds after the attack starts at which its first Hit window opens. 0 without one.</summary>
        public float HitStartSeconds => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindow w)
            ? FrameTime.ToSeconds(w.startFrame) : 0f;

        /// <summary>Seconds after the attack starts at which its first Hit window closes. 0 without one.</summary>
        public float HitEndSeconds => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindow w)
            ? FrameTime.ToSeconds(w.endFrame) : 0f;

        /// <summary>True when the move has a Chain window.</summary>
        public bool HasChainWindow => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Chain, out _);

        /// <summary>Seconds after the attack starts at which its Chain window opens. 0 without one.</summary>
        public float ChainStartSeconds => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Chain, out MoveWindow w)
            ? FrameTime.ToSeconds(w.startFrame) : 0f;

        /// <summary>Seconds after the attack starts at which its Chain window closes. May be after <see cref="AttackSeconds"/>. 0 without one.</summary>
        public float ChainEndSeconds => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Chain, out MoveWindow w)
            ? FrameTime.ToSeconds(w.endFrame) : 0f;

        /// <summary>Seconds from the attack's start to the end of its recovery.</summary>
        public float TotalSeconds => FrameTime.ToSeconds(move.TotalFrames);

        /// <summary>Returns a copy whose move data is not shared with this one, so a snapshot can't be changed through the asset.</summary>
        public AttackStepConfig Clone()
        {
            AttackStepConfig copy = this;
            // A default struct has no move; an empty one is rejected by validation instead of throwing here.
            copy.move = move != null ? move.Clone() : new MoveData();
            return copy;
        }
    }

    /// <summary>
    /// Damage and hitbox of one attack. The hitbox is in the attacker's local space (x right, y up,
    /// z forward) and <see cref="hitboxSize"/> is the full size. The hit window is on the move.
    /// </summary>
    [Serializable]
    public struct AttackHitConfig
    {
        [Tooltip("Damage dealt to each target once per swing. At least 1 when the move has a Hit window.")]
        public int damage;

        [Tooltip("Center of the hitbox in the attacker's local space: x right, y up, z forward.")]
        public Vector3 hitboxCenter;

        [Tooltip("Full size of the hitbox in meters. Must be greater than zero on every axis when the move has a Hit window.")]
        public Vector3 hitboxSize;

        public AttackHitConfig(int damage, Vector3 hitboxCenter, Vector3 hitboxSize)
        {
            this.damage = damage;
            this.hitboxCenter = hitboxCenter;
            this.hitboxSize = hitboxSize;
        }
    }
}
