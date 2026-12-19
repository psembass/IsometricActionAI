using System;

namespace Game.Combat
{
    public enum RunVictoryPhase
    {
        /// <summary>Waves still running.</summary>
        Playing,

        /// <summary>All waves cleared; the delay before the screen is running.</summary>
        Waiting,

        /// <summary>The victory screen is shown; a restart is accepted.</summary>
        Shown,

        /// <summary>A restart was accepted. Final.</summary>
        Restarting,

        /// <summary>The player died before the screen showed. Final: no victory this run.</summary>
        Cancelled,
    }

    /// <summary>
    /// Plain C# rules of the run's victory: the delay after all waves are cleared, the single restart,
    /// and cancelling when the player dies first. Mirrors <see cref="PlayerDeathSequence"/>.
    /// </summary>
    public sealed class RunVictorySequence
    {
        private readonly float _delaySeconds;
        private float _elapsed;

        /// <param name="delaySeconds">Game time from all-cleared to the screen. Negative or NaN counts as 0.</param>
        public RunVictorySequence(float delaySeconds)
        {
            _delaySeconds = delaySeconds >= 0f ? delaySeconds : 0f;
        }

        /// <summary>Raised once, on entering Shown.</summary>
        public event Action Shown;

        /// <summary>Raised once, on the first accepted restart.</summary>
        public event Action RestartRequested;

        public RunVictoryPhase Phase { get; private set; } = RunVictoryPhase.Playing;

        /// <summary>Starts the delay. Only works while Playing, so a repeat never moves the schedule.</summary>
        public void NotifyAllCleared()
        {
            if (Phase != RunVictoryPhase.Playing)
            {
                return;
            }

            Phase = RunVictoryPhase.Waiting;
            _elapsed = 0f;
        }

        /// <summary>
        /// The player died. Before the screen shows, this cancels the victory for good. Once the
        /// screen is shown it changes nothing.
        /// </summary>
        public void Cancel()
        {
            if (Phase == RunVictoryPhase.Playing || Phase == RunVictoryPhase.Waiting)
            {
                Phase = RunVictoryPhase.Cancelled;
            }
        }

        /// <summary>Advances the delay. With a delay of 0 the screen shows on the first tick after all-cleared.</summary>
        public void Tick(float deltaTime)
        {
            if (Phase != RunVictoryPhase.Waiting)
            {
                return;
            }

            _elapsed += deltaTime > 0f ? deltaTime : 0f;
            if (_elapsed >= _delaySeconds)
            {
                Phase = RunVictoryPhase.Shown;
                Shown?.Invoke();
            }
        }

        /// <summary>Returns true only the first time it is called while Shown; otherwise does nothing.</summary>
        public bool RequestRestart()
        {
            if (Phase != RunVictoryPhase.Shown)
            {
                return false;
            }

            Phase = RunVictoryPhase.Restarting;
            RestartRequested?.Invoke();
            return true;
        }
    }
}
