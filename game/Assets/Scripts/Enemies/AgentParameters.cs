namespace Game.Enemies
{
    /// <summary>
    /// Values the adapter writes to the NavMeshAgent, derived from <see cref="EnemyAiSettings"/>.
    /// Angular speed is 0 because turning belongs to <see cref="FacingSolver"/>.
    /// </summary>
    public readonly struct AgentParameters
    {
        public AgentParameters(float speed, float acceleration, float stoppingDistance, float angularSpeed)
        {
            Speed = speed;
            Acceleration = acceleration;
            StoppingDistance = stoppingDistance;
            AngularSpeed = angularSpeed;
        }

        public float Speed { get; }

        public float Acceleration { get; }

        public float StoppingDistance { get; }

        public float AngularSpeed { get; }

        public static AgentParameters From(EnemyAiSettings settings) =>
            new AgentParameters(settings.MoveSpeed, settings.Acceleration, settings.AttackRange, 0f);
    }
}
