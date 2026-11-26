using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>EditMode coverage for the values handed to the NavMeshAgent.</summary>
    public sealed class AgentParametersTests
    {
        [Test]
        public void ValuesComeFromTheSettingsAndAngularSpeedIsZero()
        {
            var settings = new EnemyAiSettings(3f, 25f, 300f, 7f, 11f, 2f, 0.3f);

            AgentParameters p = AgentParameters.From(settings);

            Assert.AreEqual(3f, p.Speed);
            Assert.AreEqual(25f, p.Acceleration);
            Assert.AreEqual(2f, p.StoppingDistance);
            Assert.AreEqual(0f, p.AngularSpeed);
        }
    }
}
