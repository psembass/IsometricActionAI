using Game.Enemies.Waves;
using NUnit.Framework;

namespace Game.Tests.EditMode.Enemies.Waves
{
    /// <summary>EditMode coverage for "An enemy removed without dying also counts as gone" (exactly once).</summary>
    public sealed class GoneOnceTests
    {
        [Test]
        public void FirstReportIsAcceptedAndLaterOnesAreNot()
        {
            var gone = new GoneOnce();

            Assert.IsTrue(gone.TryReport());
            Assert.IsFalse(gone.TryReport());
            Assert.IsFalse(gone.TryReport());
        }
    }
}
