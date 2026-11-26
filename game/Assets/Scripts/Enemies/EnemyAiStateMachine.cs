using System;

namespace Game.Enemies
{
    /// <summary>
    /// Plain C# transition table for the enemy AI. Entering a state uses "at or inside" (&lt;=), leaving uses
    /// "beyond" (&gt;). Distances are flat (horizontal) distances to the target.
    /// </summary>
    public sealed class EnemyAiStateMachine
    {
        private readonly EnemyAiSettings _settings;

        public EnemyAiStateMachine(EnemyAiSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            State = EnemyAiState.Idle;
        }

        public EnemyAiState State { get; private set; }

        /// <summary>Raised with (old, new) only on a real change.</summary>
        public event Action<EnemyAiState, EnemyAiState> StateChanged;

        /// <summary>Applies the transition table once and returns the resulting state.</summary>
        public EnemyAiState Evaluate(bool hasTarget, float distance)
        {
            switch (State)
            {
                case EnemyAiState.Dead:
                    return State;

                case EnemyAiState.Idle:
                    if (hasTarget)
                    {
                        if (distance <= _settings.AttackRange)
                        {
                            SetState(EnemyAiState.Attack);
                        }
                        else if (distance <= _settings.AggroRadius)
                        {
                            SetState(EnemyAiState.Chase);
                        }
                    }

                    break;

                case EnemyAiState.Chase:
                    if (!hasTarget || distance > _settings.LoseAggroRadius)
                    {
                        SetState(EnemyAiState.Idle);
                    }
                    else if (distance <= _settings.AttackRange)
                    {
                        SetState(EnemyAiState.Attack);
                    }

                    break;

                case EnemyAiState.Attack:
                    if (!hasTarget || distance > _settings.LoseAggroRadius)
                    {
                        SetState(EnemyAiState.Idle);
                    }
                    else if (distance > _settings.AttackRange + _settings.AttackExitMargin)
                    {
                        SetState(EnemyAiState.Chase);
                    }

                    break;
            }

            return State;
        }

        /// <summary>Switches to Dead from any state. A second call does nothing.</summary>
        public void Kill() => SetState(EnemyAiState.Dead);

        private void SetState(EnemyAiState next)
        {
            if (State == next)
            {
                return;
            }

            EnemyAiState old = State;
            State = next;
            StateChanged?.Invoke(old, next);
        }
    }
}
