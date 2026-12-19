using Game.Combat;
using Game.Combat.Moves;
using Game.Enemies;
using Game.Tests.EditMode.Enemies;
using NUnit.Framework;

namespace Game.Tests.EditMode.Combat
{
    /// <summary>Armor and Invulnerability windows of running moves, including a move that is cut short.</summary>
    public sealed class MoveWindowStateTests
    {
        private const float Frame = 1f / 60f;

        [TestCase(MoveWindowType.Armor)]
        [TestCase(MoveWindowType.Invulnerability)]
        public void AComboWindowClosesWhenTheMoveIsCutShort(MoveWindowType type)
        {
            ComboTimings timings = TestTimings.With();
            timings.GetStep(1).move.windows.Add(MoveWindow.FromFrames(timings.GetStep(1).move, type, 0, 30));
            var machine = new ComboStateMachine(timings);
            Assert.IsFalse(machine.IsMoveWindowOpen(type));
            Assert.AreEqual(MovePhase.None, machine.CurrentPhase);

            machine.PressAttack();
            machine.Tick(8 * Frame);
            Assert.IsTrue(machine.IsMoveWindowOpen(type));
            Assert.AreEqual(MovePhase.Startup, machine.CurrentPhase);

            machine.ForceEnd();
            Assert.IsFalse(machine.IsMoveWindowOpen(type));
            Assert.AreEqual(MovePhase.None, machine.CurrentPhase);
        }

        [TestCase(MoveWindowType.Armor)]
        [TestCase(MoveWindowType.Invulnerability)]
        public void ASwingWindowClosesOnTimeAndWhenCancelled(MoveWindowType type)
        {
            MoveData swing = TestSwings.Swing(21, 6, 24);
            swing.windows.Add(MoveWindow.FromFrames(swing, type, 0, 21));
            var timeline = new EnemyAttackTimeline(new EnemyAttackSettings(
                8, swing, 36, TestSwings.Center, TestSwings.Size, 20f));

            timeline.TryBegin();
            Assert.IsTrue(timeline.IsMoveWindowOpen(type));
            timeline.Tick(21 * Frame);
            Assert.IsFalse(timeline.IsMoveWindowOpen(type));
            Assert.AreEqual(MovePhase.Active, timeline.CurrentPhase);

            timeline.Cancel();
            timeline.TryBegin();
            timeline.Tick(8 * Frame);
            Assert.IsTrue(timeline.IsMoveWindowOpen(type));

            timeline.Cancel();
            Assert.IsFalse(timeline.IsMoveWindowOpen(type));
            Assert.AreEqual(MovePhase.None, timeline.CurrentPhase);
        }
    }
}
