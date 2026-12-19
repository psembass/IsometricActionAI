using System.Collections.Generic;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode.UI
{
    /// <summary>EditMode coverage for the moves-list sequence parsing.</summary>
    public sealed class MoveListInputTests
    {
        [Test]
        public void MixedSequenceKeepsOrder()
        {
            var buttons = new List<MoveButton>();

            Assert.IsTrue(MoveListInput.TryParse("LLR", buttons, out string error), error);
            CollectionAssert.AreEqual(new[] { MoveButton.Left, MoveButton.Left, MoveButton.Right }, buttons);
        }

        [Test]
        public void MiddleIsMiddle()
        {
            var buttons = new List<MoveButton>();

            Assert.IsTrue(MoveListInput.TryParse("M", buttons, out _));
            CollectionAssert.AreEqual(new[] { MoveButton.Middle }, buttons);
        }

        [Test]
        public void LowerCaseMeansTheSame()
        {
            var buttons = new List<MoveButton>();

            Assert.IsTrue(MoveListInput.TryParse("lr", buttons, out _));
            CollectionAssert.AreEqual(new[] { MoveButton.Left, MoveButton.Right }, buttons);
        }

        [Test]
        public void TypoNamesCharacterAndPosition()
        {
            var buttons = new List<MoveButton>();

            Assert.IsFalse(MoveListInput.TryParse("LXR", buttons, out string error));
            StringAssert.Contains("'X'", error);
            StringAssert.Contains("position 2", error);
            Assert.IsEmpty(buttons);
        }

        [Test]
        public void EmptySequenceFails()
        {
            var buttons = new List<MoveButton>();

            Assert.IsFalse(MoveListInput.TryParse("", buttons, out string error));
            Assert.IsNotNull(error);
            Assert.IsFalse(MoveListInput.TryParse(null, buttons, out _));
        }

        [Test]
        public void ResultIsClearedBeforeParsing()
        {
            var buttons = new List<MoveButton> { MoveButton.Middle };

            Assert.IsTrue(MoveListInput.TryParse("R", buttons, out _));
            CollectionAssert.AreEqual(new[] { MoveButton.Right }, buttons);
        }
    }
}
