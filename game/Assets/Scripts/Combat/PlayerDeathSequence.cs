using System;

namespace Game.Combat
{
    /// <summary>The phases of <see cref="PlayerDeathSequence"/>.</summary>
    public enum PlayerDeathPhase
    {
        Alive,
        Dead,
        PromptShown,
        Restarting,
    }

    /// <summary>
    /// Plain C# death and restart rules: Alive, then after <see cref="NotifyDied"/> Dead, PromptShown
    /// once the delay has passed and Restarting after the first accepted <see cref="RequestRestart"/>.
    /// Ticked by game time, so it is frame-rate independent and testable without a scene.
    /// </summary>
    public sealed class PlayerDeathSequence
    {
        private readonly PlayerDeathTimings _timings;
        private float _elapsed;

        public PlayerDeathSequence(PlayerDeathTimings timings)
        {
            _timings = timings ?? throw new ArgumentNullException(nameof(timings));
        }

        /// <summary>Raised once, on entering Dead.</summary>
        public event Action Died;

        /// <summary>Raised once, on entering PromptShown.</summary>
        public event Action PromptShown;

        /// <summary>Raised once, on the first accepted restart.</summary>
        public event Action RestartRequested;

        public PlayerDeathPhase Phase { get; private set; } = PlayerDeathPhase.Alive;

        /// <summary>Enters Dead. A second call does nothing, so the schedule never moves.</summary>
        public void NotifyDied()
        {
            if (Phase != PlayerDeathPhase.Alive)
            {
                return;
            }

            Phase = PlayerDeathPhase.Dead;
            _elapsed = 0f;
            Died?.Invoke();
        }

        /// <summary>
        /// Advances the prompt timer. Does nothing while Alive. With a delay of 0 the prompt shows on the
        /// first tick after death.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (Phase != PlayerDeathPhase.Dead)
            {
                return;
            }

            _elapsed += deltaTime > 0f ? deltaTime : 0f;
            if (_elapsed >= _timings.PromptDelaySeconds)
            {
                Phase = PlayerDeathPhase.PromptShown;
                PromptShown?.Invoke();
            }
        }

        /// <summary>
        /// Returns true only the first time it is called while the prompt is shown. Before the prompt, and
        /// after a restart was accepted, it returns false and does nothing.
        /// </summary>
        public bool RequestRestart()
        {
            if (Phase != PlayerDeathPhase.PromptShown)
            {
                return false;
            }

            Phase = PlayerDeathPhase.Restarting;
            RestartRequested?.Invoke();
            return true;
        }
    }
}
