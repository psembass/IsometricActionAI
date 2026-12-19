using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Levels
{
    /// <summary>
    /// Checks the planned layout in Assets/Data/Levels/Dungeon_Layout.txt against the dungeon-scene spec.
    /// Rectangles below use the text's columns and 0-based line indices (line 0 is the top, northmost line).
    /// </summary>
    public sealed class DungeonLayoutTests
    {
        private const string LayoutPath = "Data/Levels/Dungeon_Layout.txt";
        private const float Cell = 3f;

        private static readonly Area Entry = new Area("Entry", 1, 20, 4, 23);
        private static readonly Area GuardHall = new Area("Guard hall", 9, 20, 14, 23);
        private static readonly Area Rampart = new Area("Rampart", 15, 20, 16, 23);
        private static readonly Area GreatHall = new Area("Great hall", 8, 10, 15, 17);
        private static readonly Area Gallery = new Area("Gallery", 8, 8, 15, 9);
        private static readonly Area Crypt = new Area("Crypt", 1, 12, 5, 16);
        private static readonly Area Prison = new Area("Prison", 18, 12, 20, 16);
        private static readonly Area Walkway = new Area("Walkway", 21, 12, 22, 16);
        private static readonly Area Sanctum = new Area("Sanctum", 9, 1, 14, 5);

        private LevelGrid _grid;

        [OneTimeSetUp]
        public void LoadLayout()
        {
            _grid = LevelGrid.Parse(File.ReadAllText(Path.Combine(Application.dataPath, LayoutPath)));
        }

        [Test]
        public void ParsesWithNoErrors()
        {
            Assert.That(_grid.IsValid, Is.True, string.Join("\n", _grid.Errors));
        }

        [Test]
        public void GroundRoomsHaveAtLeastTheirSpecSize()
        {
            AssertArea(Entry, 12f, 12f, CellKind.Ground);
            AssertArea(GuardHall, 18f, 12f, CellKind.Ground, CellKind.Stair);
            AssertArea(GreatHall, 24f, 24f, CellKind.Ground, CellKind.Stair, CellKind.Pillar);
            AssertArea(Crypt, 15f, 15f, CellKind.Ground);
            AssertArea(Prison, 9f, 15f, CellKind.Ground, CellKind.Stair);
        }

        [Test]
        public void RaisedAreasHaveAtLeastTheirSpecSize()
        {
            AssertArea(Rampart, 6f, 12f, CellKind.Raised);
            AssertArea(Gallery, 24f, 6f, CellKind.Raised);
            AssertArea(Walkway, 6f, 15f, CellKind.Raised);
            AssertArea(Sanctum, 18f, 15f, CellKind.Raised);
        }

        [Test]
        public void StaircasesClimbNorthOrEastInTheirRooms()
        {
            Assert.That(_grid.Flights.Count, Is.EqualTo(4));
            Assert.That(_grid.Flights.All(f => f.Climb == GridDirection.North || f.Climb == GridDirection.East), Is.True);
            Assert.That(_grid.Flights.Count(f => GreatHall.Contains(_grid, f.Lower) && Gallery.Contains(_grid, f.Top)), Is.EqualTo(2), "two gallery staircases inside the Great hall");
            Assert.That(_grid.Flights.Count(f => GuardHall.Contains(_grid, f.Lower) && Rampart.Contains(_grid, f.Top)), Is.EqualTo(1));
            Assert.That(_grid.Flights.Count(f => Prison.Contains(_grid, f.Lower) && Walkway.Contains(_grid, f.Top)), Is.EqualTo(1));
        }

        [Test]
        public void FourGatesSixMetresWide()
        {
            Dictionary<string, GateSpan> gates = _grid.Gates.ToDictionary(g => g.Id);

            CollectionAssert.AreEquivalent(new[] { "Hall_South", "Hall_West", "Hall_East", "Sanctum" }, gates.Keys);
            Assert.That(gates.Values.All(g => g.WidthCells * Cell >= 6f), Is.True);
            Assert.That(gates["Sanctum"].Raised, Is.True);
            Assert.That(gates["Hall_South"].Raised || gates["Hall_West"].Raised || gates["Hall_East"].Raised, Is.False);
        }

        [Test]
        public void EntryToGuardHallPassageIsSixMetresWide()
        {
            AssertArea(new Area("Entry passage", 5, 21, 8, 22), 12f, 6f, CellKind.Ground);
        }

        [Test]
        public void EveryWalkableCellIsReachableFromTheStart()
        {
            HashSet<GridPos> reached = Reach(_grid, null);

            List<GridPos> missed = AllWalkable(_grid).Where(p => !reached.Contains(p)).ToList();
            Assert.That(missed, Is.Empty, "unreachable cells: " + string.Join(", ", missed));
        }

        [Test]
        public void CryptAndPrisonAreReachableOnlyThroughTheGreatHall()
        {
            HashSet<GridPos> reached = Reach(_grid, GreatHall);

            Assert.That(Reaches(reached, Crypt), Is.False);
            Assert.That(Reaches(reached, Prison), Is.False);
            Assert.That(Reaches(reached, Walkway), Is.False);
            Assert.That(Reaches(reached, Sanctum), Is.False);
            Assert.That(Reaches(reached, Rampart), Is.True);
        }

        [Test]
        public void SanctumIsReachableOnlyThroughTheGallery()
        {
            HashSet<GridPos> reached = Reach(_grid, Gallery);

            Assert.That(Reaches(reached, Sanctum), Is.False);
            Assert.That(Reaches(reached, Crypt), Is.True);
            Assert.That(Reaches(reached, Prison), Is.True);
        }

        [Test]
        public void GreatHallIsReachableOnlyThroughTheGuardHall()
        {
            HashSet<GridPos> reached = Reach(_grid, GuardHall);

            Assert.That(Reaches(reached, GreatHall), Is.False);
        }

        private void AssertArea(Area area, float minWidth, float minDepth, params CellKind[] kinds)
        {
            Assert.That(area.Cols * Cell, Is.GreaterThanOrEqualTo(minWidth), area.Name + " width");
            Assert.That(area.Lines * Cell, Is.GreaterThanOrEqualTo(minDepth), area.Name + " depth");
            foreach (GridPos pos in area.Cells(_grid))
            {
                Assert.That(kinds, Does.Contain(_grid[pos].Kind), $"{area.Name}: cell {pos} is {_grid[pos].Kind}");
            }
        }

        private static IEnumerable<GridPos> AllWalkable(LevelGrid grid)
        {
            for (int row = 0; row < grid.Height; row++)
            {
                for (int col = 0; col < grid.Width; col++)
                {
                    if (grid[col, row].IsWalkable)
                    {
                        yield return new GridPos(col, row);
                    }
                }
            }
        }

        private bool Reaches(HashSet<GridPos> reached, Area area) => area.Cells(_grid).Any(reached.Contains);

        /// <summary>
        /// Flood fill from the start over walkable cells. Ground and raised cells connect only to cells of their own
        /// height; a stair cell connects only within its flight and to its flight's foot and top.
        /// </summary>
        private static HashSet<GridPos> Reach(LevelGrid grid, Area blocked)
        {
            var reached = new HashSet<GridPos>();
            var queue = new Queue<GridPos>();
            reached.Add(grid.Start);
            queue.Enqueue(grid.Start);
            while (queue.Count > 0)
            {
                GridPos from = queue.Dequeue();
                foreach (GridDirection direction in GridDirections.All)
                {
                    GridPos to = from.Step(direction);
                    if (reached.Contains(to) || (blocked != null && blocked.Contains(grid, to)) || !CanStep(grid, from, to))
                    {
                        continue;
                    }

                    reached.Add(to);
                    queue.Enqueue(to);
                }
            }

            return reached;
        }

        private static bool CanStep(LevelGrid grid, GridPos from, GridPos to)
        {
            LevelCell a = grid[from];
            LevelCell b = grid[to];
            if (!a.IsWalkable || !b.IsWalkable)
            {
                return false;
            }

            if (a.Kind == CellKind.Stair)
            {
                return grid.TryGetFlight(from, out StairFlight flight) && (flight.Contains(to) || to == flight.Foot || to == flight.Top);
            }

            if (b.Kind == CellKind.Stair)
            {
                return grid.TryGetFlight(to, out StairFlight flight) && (from == flight.Foot || from == flight.Top);
            }

            return a.Kind == b.Kind;
        }

        private sealed class Area
        {
            public readonly string Name;
            private readonly int _minCol;
            private readonly int _minLine;
            private readonly int _maxCol;
            private readonly int _maxLine;

            public Area(string name, int minCol, int minLine, int maxCol, int maxLine)
            {
                Name = name;
                _minCol = minCol;
                _minLine = minLine;
                _maxCol = maxCol;
                _maxLine = maxLine;
            }

            public int Cols => _maxCol - _minCol + 1;
            public int Lines => _maxLine - _minLine + 1;

            public bool Contains(LevelGrid grid, GridPos pos)
            {
                int line = grid.Height - 1 - pos.Row;
                return pos.Col >= _minCol && pos.Col <= _maxCol && line >= _minLine && line <= _maxLine;
            }

            public IEnumerable<GridPos> Cells(LevelGrid grid)
            {
                for (int line = _minLine; line <= _maxLine; line++)
                {
                    for (int col = _minCol; col <= _maxCol; col++)
                    {
                        yield return new GridPos(col, grid.Height - 1 - line);
                    }
                }
            }
        }
    }
}
