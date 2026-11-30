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

        /// <summary>Applies the transition table once and returns the resulting state. Same as with no swing running.</summary>
        public EnemyAiState Evaluate(bool hasTarget, float distance) => Evaluate(hasTarget, distance, false);

        /// <summary>
        /// Applies the transition table once and returns the resulting state. While <paramref name="swinging"/>
        /// is true an enemy in Attack that still has a target stays in Attack: the swing is committed, so the
        /// lose-aggro and exit-margin checks wait for it to end. With no target it still goes to Idle.
        /// </summary>
        public EnemyAiState Evaluate(bool hasTarget, float distance, bool swinging)
        {
            switch (State)
            {
                case EnemyAiState.Dead:
                case EnemyAiState.Stunned:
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
                    if (hasTarget && swinging)
                    {
                        break;
                    }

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

        /// <summary>Switches to Stunned from any state except Dead. Does nothing when already Stunned.</summary>
        public void Stun()
        {
            if (State != EnemyAiState.Dead)
            {
                SetState(EnemyAiState.Stunned);
            }
        }

        /// <summary>
        /// Leaves Stunned and applies the normal rules at once from the current distance: Attack inside the
        /// attack range, Chase inside the lose-aggro radius, otherwise Idle (also with no target). Does
        /// nothing when not Stunned.
        /// </summary>
        public void EndStun(bool hasTarget, float distance)
        {
            if (State != EnemyAiState.Stunned)
            {
                return;
            }

            if (!hasTarget || distance > _settings.LoseAggroRadius)
            {
                SetState(EnemyAiState.Idle);
            }
            else if (distance <= _settings.AttackRange)
            {
                SetState(EnemyAiState.Attack);
            }
            else
            {
                SetState(EnemyAiState.Chase);
            }
        }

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
