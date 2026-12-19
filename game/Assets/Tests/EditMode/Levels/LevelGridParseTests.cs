using System.Linq;
using Game.Levels;
using NUnit.Framework;

namespace Game.Tests.Levels
{
    public sealed class LevelGridParseTests
    {
        private static readonly LevelMetrics Metrics = LevelMetrics.Default;

        // A small valid layout with one stair flight climbing north from the ground to a raised strip.
        //   line 1  #####   row 5
        //   line 2  #:::#   row 4  raised
        //   line 3  #.^.#   row 3  upper stair cell
        //   line 4  #.^.#   row 2  lower stair cell
        //   line 5  #S..#   row 1  foot at (2, 1)
        //   line 6  #####   row 0
        internal const string StairRoom =
            "#####\n" +
            "#:::#\n" +
            "#.^.#\n" +
            "#.^.#\n" +
            "#S..#\n" +
            "#####\n";

        [Test]
        public void TopLineIsNorthAndLeftColumnIsWest()
        {
            LevelGrid grid = LevelGrid.Parse(StairRoom);

            Assert.That(grid.IsValid, Is.True, string.Join("\n", grid.Errors));
            Assert.That(grid.Width, Is.EqualTo(5));
            Assert.That(grid.Height, Is.EqualTo(6));
            Assert.That(grid.Start, Is.EqualTo(new GridPos(1, 1)));
            Assert.That(grid[1, 4].Kind, Is.EqualTo(CellKind.Raised));
            Assert.That(grid[0, 0].Kind, Is.EqualTo(CellKind.Wall));
            Assert.That(grid.TextLine(5), Is.EqualTo(1));
        }

        [Test]
        public void ReadsEveryCellType()
        {
            Assert.That(Read(' ').Kind, Is.EqualTo(CellKind.Void));
            Assert.That(Read('.').Kind, Is.EqualTo(CellKind.Ground));
            Assert.That(Read(':').Kind, Is.EqualTo(CellKind.Raised));
            Assert.That(Read('#').Kind, Is.EqualTo(CellKind.Wall));
            Assert.That(Read('t').Kind, Is.EqualTo(CellKind.Torch));
            Assert.That(Read('P').Kind, Is.EqualTo(CellKind.Pillar));
            Assert.That(Read('S').Kind, Is.EqualTo(CellKind.Ground));
            Assert.That(Read('S').IsStart, Is.True);

            Assert.That(Read('s').GateId, Is.EqualTo("Hall_South"));
            Assert.That(Read('w').GateId, Is.EqualTo("Hall_West"));
            Assert.That(Read('e').GateId, Is.EqualTo("Hall_East"));
            Assert.That(Read('s').Kind, Is.EqualTo(CellKind.Ground));
            Assert.That(Read('n').GateId, Is.EqualTo("Sanctum"));
            Assert.That(Read('n').Kind, Is.EqualTo(CellKind.Raised));

            Assert.That(Read('^').Climb, Is.EqualTo(GridDirection.North));
            Assert.That(Read('>').Climb, Is.EqualTo(GridDirection.East));
            Assert.That(Read('v').Climb, Is.EqualTo(GridDirection.South));
            Assert.That(Read('<').Climb, Is.EqualTo(GridDirection.West));
            Assert.That(Read('<').Kind, Is.EqualTo(CellKind.Stair));
        }

        [Test]
        public void FloorHeights()
        {
            LevelGrid grid = LevelGrid.Parse(StairRoom);

            Assert.That(grid.LevelHeight(new GridPos(1, 1), Metrics), Is.EqualTo(0f));
            Assert.That(grid.LevelHeight(new GridPos(1, 4), Metrics), Is.EqualTo(3f));
            Assert.That(grid.LevelHeight(new GridPos(2, 2), Metrics), Is.EqualTo(3f), "stairs count as raised");
            Assert.That(grid.LowFloorHeight(new GridPos(2, 2), Metrics), Is.EqualTo(0f));
            Assert.That(grid.LowFloorHeight(new GridPos(2, 3), Metrics), Is.EqualTo(1.5f));
            Assert.That(grid.LowFloorHeight(new GridPos(1, 4), Metrics), Is.EqualTo(3f));
        }

        [Test]
        public void FindsStairFlightWithFootTopAndDirection()
        {
            LevelGrid grid = LevelGrid.Parse(StairRoom);

            Assert.That(grid.Flights.Count, Is.EqualTo(1));
            StairFlight flight = grid.Flights[0];
            Assert.That(flight.Climb, Is.EqualTo(GridDirection.North));
            Assert.That(flight.Lower, Is.EqualTo(new GridPos(2, 2)));
            Assert.That(flight.Upper, Is.EqualTo(new GridPos(2, 3)));
            Assert.That(flight.Foot, Is.EqualTo(new GridPos(2, 1)));
            Assert.That(flight.Top, Is.EqualTo(new GridPos(2, 4)));
        }

        [Test]
        public void FindsEastClimbingFlight()
        {
            LevelGrid grid = LevelGrid.Parse(
                "######\n" +
                "#S>>:#\n" +
                "######\n");

            Assert.That(grid.IsValid, Is.True, string.Join("\n", grid.Errors));
            StairFlight flight = grid.Flights.Single();
            Assert.That(flight.Foot, Is.EqualTo(new GridPos(1, 1)));
            Assert.That(flight.Top, Is.EqualTo(new GridPos(4, 1)));
        }

        [Test]
        public void UnknownCharacterIsReportedByLineAndColumn()
        {
            LevelGrid grid = LevelGrid.Parse(
                "####\n" +
                "#S?#\n" +
                "####\n");

            LevelGridError error = grid.Errors.Single();
            Assert.That(error.Line, Is.EqualTo(2));
            Assert.That(error.Column, Is.EqualTo(3));
            StringAssert.Contains("unknown character '?'", error.Message);
        }

        [Test]
        public void MissingStartIsAnError()
        {
            LevelGrid grid = LevelGrid.Parse("###\n#.#\n###\n");

            Assert.That(grid.HasStart, Is.False);
            StringAssert.Contains("no player start", grid.Errors.Single().Message);
        }

        [Test]
        public void DuplicateStartIsReportedAtTheSecond()
        {
            LevelGrid grid = LevelGrid.Parse(
                "####\n" +
                "#S.#\n" +
                "#.S#\n" +
                "####\n");

            LevelGridError error = grid.Errors.Single();
            StringAssert.Contains("duplicate player start", error.Message);
            Assert.That(error.Line, Is.EqualTo(3));
            Assert.That(error.Column, Is.EqualTo(3));
        }

        [Test]
        public void GateCellsMustBeOneStraightRun()
        {
            LevelGrid bent = LevelGrid.Parse(
                "#####\n" +
                "#ss.#\n" +
                "#.sS#\n" +
                "#####\n");
            LevelGrid broken = LevelGrid.Parse(
                "######\n" +
                "#s.sS#\n" +
                "######\n");

            StringAssert.Contains("gate 'Hall_South'", bent.Errors.Single().Message);
            StringAssert.Contains("not in one straight unbroken run", broken.Errors.Single().Message);
            Assert.That(bent.Gates, Is.Empty);
        }

        [Test]
        public void StairFlightMustBeTwoCells()
        {
            LevelGrid oneCell = LevelGrid.Parse(
                "#####\n" +
                "#S>:#\n" +
                "#####\n");
            LevelGrid threeCells = LevelGrid.Parse(
                "#######\n" +
                "#S>>>:#\n" +
                "#######\n");

            StringAssert.Contains("1 cell(s) long", oneCell.Errors.Single().Message);
            Assert.That(oneCell.Errors.Single().Column, Is.EqualTo(3));
            StringAssert.Contains("3 cell(s) long", threeCells.Errors.Single().Message);
        }

        [Test]
        public void StairFlightMustRunFromGroundToRaised()
        {
            LevelGrid noFoot = LevelGrid.Parse(
                "#######\n" +
                "#S#>>:#\n" +
                "#######\n");
            LevelGrid noTop = LevelGrid.Parse(
                "######\n" +
                "#S>>.#\n" +
                "######\n");

            StringAssert.Contains("does not start from a ground floor cell", noFoot.Errors.Single().Message);
            StringAssert.Contains("does not end at a raised floor cell", noTop.Errors.Single().Message);
            Assert.That(noTop.Flights, Is.Empty);
        }

        [Test]
        public void TorchNeedsFloorToItsSouthOrWest()
        {
            LevelGrid good = LevelGrid.Parse(
                "#t#t\n" +
                "#S#.\n" +
                "####\n");
            LevelGrid bad = LevelGrid.Parse(
                "####\n" +
                "#S.#\n" +
                "#t##\n");

            Assert.That(good.IsValid, Is.True, string.Join("\n", good.Errors));
            LevelGridError error = bad.Errors.Single();
            StringAssert.Contains("torch 't' has no flat floor", error.Message);
            Assert.That(error.Line, Is.EqualTo(3));
            Assert.That(error.Column, Is.EqualTo(2));
        }

        [Test]
        public void TorchFacesSouthFirstThenWest()
        {
            LevelGrid grid = LevelGrid.Parse(
                "#t#\n" +
                "#St\n" +
                "###\n");

            Assert.That(TorchRules.TryGetFace(grid, new GridPos(1, 2), out GridDirection top), Is.True);
            Assert.That(top, Is.EqualTo(GridDirection.South));
            Assert.That(TorchRules.TryGetFace(grid, new GridPos(2, 1), out GridDirection side), Is.True);
            Assert.That(side, Is.EqualTo(GridDirection.West));
        }

        private static LevelCell Read(char symbol)
        {
            Assert.That(LevelSymbols.TryRead(symbol, out LevelCell cell), Is.True, $"'{symbol}' should be known");
            return cell;
        }
    }
}
