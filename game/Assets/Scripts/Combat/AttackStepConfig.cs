using System;
using System.Collections.Generic;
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
        [Tooltip("Startup, active and recovery in 60 fps frames (their lengths also set the animation speed of each phase), the Hit, Chain and Cancel windows as phase points, and hitstop. The attack state covers startup and active, the recovery state covers recovery.")]
        public MoveData move;

        [Tooltip("Meters moved along the facing over the lunge frames. 0 means no movement.")]
        public float lungeDistance;

        [Tooltip("Where the lunge ends: it is spread from the move's start to this point, which must lie in startup or active (or at recovery 0).")]
        public MovePoint lungeEnd;

        [Tooltip("Damage and hitbox of the move's first Hit window. The hit window itself is the move's Hit window.")]
        public AttackHitConfig hit;

        [Tooltip("Damage and hitbox of the move's later Hit windows, in start-frame order: entry 0 is the second Hit window. The move needs exactly 1 + this many Hit windows.")]
        public List<AttackHitConfig> extraHits;

        [Tooltip("Frames an enemy hit by this attack is stunned, before the enemy's own stun scale. Must not be negative. 0 means this attack does not stun.")]
        public int stunFrames;

        [Tooltip("Meters an enemy hit by this attack is pushed away from the player, before the enemy's own knockback scale. 0 means no push.")]
        public float knockbackDistance;

        [Tooltip("Frames at 60 fps the push takes. It eases out: fast at first, settling at the end. Must be greater than zero when the knockback distance is set.")]
        public int knockbackFrames;

        [Tooltip("Meters an enemy hit by this attack is lifted into the air, before the enemy's own launch scale. 0 means no launch.")]
        public float launchHeight;

        [Tooltip("Frames at 60 fps an airborne enemy hit by this attack stops falling. 0 means no hold.")]
        public int airHoldFrames;

        [Tooltip("When on, an airborne enemy hit by this attack is driven straight down.")]
        public bool slamsAirborne;

        [Tooltip("Degrees the player's facing turns when this move ends (through its recovery, or by a cancel, stun or death from the turn frame on). 0 means no turn.")]
        public float endTurnDegrees;

        [Tooltip("Point from which an early end (cancel, stun, death) also applies the end turn. Ending before it does not turn.")]
        public MovePoint endTurnFrom;

        /// <summary>A step whose lunge ends at frame <paramref name="lungeFrames"/> under the move's current phase lengths.</summary>
        public AttackStepConfig(
            MoveData move, float lungeDistance, int lungeFrames, AttackHitConfig hit, int stunFrames = 0,
            float knockbackDistance = 0f, int knockbackFrames = 0)
        {
            this.move = move;
            this.lungeDistance = lungeDistance;
            lungeEnd = MovePoint.AtFrame(move, lungeFrames, true);
            this.hit = hit;
            this.stunFrames = stunFrames;
            this.knockbackDistance = knockbackDistance;
            this.knockbackFrames = knockbackFrames;
            launchHeight = 0f;
            airHoldFrames = 0;
            slamsAirborne = false;
            extraHits = null;
            endTurnDegrees = 0f;
            endTurnFrom = MovePoint.MoveStart;
        }

        /// <summary>Number of configured hits: 1 (the first Hit window's) plus the extra hits.</summary>
        public int HitCount => 1 + (extraHits != null ? extraHits.Count : 0);

        /// <summary>Hit values of Hit window <paramref name="index"/> (0 is the first). Out of range falls back to the first hit.</summary>
        public AttackHitConfig GetHit(int index)
        {
            return index > 0 && extraHits != null && index - 1 < extraHits.Count ? extraHits[index - 1] : hit;
        }

        /// <summary>True when the move turns the facing as it ends.</summary>
        public bool HasEndTurn => endTurnDegrees != 0f;

        /// <summary>Seconds from the move's start from which an early end applies the end turn.</summary>
        public float EndTurnFromSeconds => FrameTime.ToSeconds(EndTurnFromFrame);

        /// <summary>Frame, from the move's start, from which an early end applies the end turn.</summary>
        public int EndTurnFromFrame => endTurnFrom.Resolve(move);

        /// <summary>Frames, from the move's start, over which the lunge is spread.</summary>
        public int LungeFrames => lungeEnd.Resolve(move);

        /// <summary>Seconds the attack state lasts: the move's startup plus active phases.</summary>
        public float AttackSeconds => FrameTime.ToSeconds(move.ActiveEndFrame);

        /// <summary>Seconds the recovery state lasts.</summary>
        public float RecoverySeconds => FrameTime.ToSeconds(move.recoveryFrames);

        /// <summary>Seconds over which the lunge is spread.</summary>
        public float LungeSeconds => FrameTime.ToSeconds(LungeFrames);

        /// <summary>Seconds an enemy hit by this attack is stunned, before the enemy's own scale.</summary>
        public float StunSeconds => FrameTime.ToSeconds(stunFrames);

        /// <summary>Seconds the knockback push takes.</summary>
        public float KnockbackSeconds => FrameTime.ToSeconds(knockbackFrames);

        /// <summary>The air effect this attack's hits carry: launch, hold or slam.</summary>
        public AirHit Air => new AirHit(launchHeight, FrameTime.ToSeconds(airHoldFrames), slamsAirborne);

        /// <summary>True when the move has a Hit window with a length, so the attack can hit.</summary>
        public bool HasHitWindow => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindowFrames hitWindow)
            && hitWindow.endFrame > hitWindow.startFrame;

        /// <summary>Seconds after the attack starts at which its first Hit window opens. 0 without one.</summary>
        public float HitStartSeconds => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindowFrames w)
            ? FrameTime.ToSeconds(w.startFrame) : 0f;

        /// <summary>Seconds after the attack starts at which its first Hit window closes. 0 without one.</summary>
        public float HitEndSeconds => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Hit, out MoveWindowFrames w)
            ? FrameTime.ToSeconds(w.endFrame) : 0f;

        /// <summary>True when the move has a Chain window.</summary>
        public bool HasChainWindow => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Chain, out _);

        /// <summary>Seconds after the attack starts at which its Chain window opens. 0 without one.</summary>
        public float ChainStartSeconds => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Chain, out MoveWindowFrames w)
            ? FrameTime.ToSeconds(w.startFrame) : 0f;

        /// <summary>Seconds after the attack starts at which its Chain window closes. May be after <see cref="AttackSeconds"/>. 0 without one.</summary>
        public float ChainEndSeconds => MoveTimeline.TryGetFirstWindow(move, MoveWindowType.Chain, out MoveWindowFrames w)
            ? FrameTime.ToSeconds(w.endFrame) : 0f;

        /// <summary>Seconds from the attack's start to the end of its recovery.</summary>
        public float TotalSeconds => FrameTime.ToSeconds(move.TotalFrames);

        /// <summary>Returns a copy whose move data is not shared with this one, so a snapshot can't be changed through the asset.</summary>
        public AttackStepConfig Clone()
        {
            AttackStepConfig copy = this;
            // A default struct has no move; an empty one is rejected by validation instead of throwing here.
            copy.move = move != null ? move.Clone() : new MoveData();
            copy.extraHits = extraHits != null ? new List<AttackHitConfig>(extraHits) : new List<AttackHitConfig>();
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
