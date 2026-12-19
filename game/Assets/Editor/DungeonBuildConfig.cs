using System.Collections.Generic;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// What <c>Game &gt; Level &gt; Build Dungeon</c> builds from (design.md decision 2): the layout text, the kit pieces,
    /// their scale, the layout metrics and the torch placement.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Level/Dungeon Build Config", fileName = "DungeonBuildConfig")]
    public sealed class DungeonBuildConfig : ScriptableObject
    {
        [Header("Layout")]
        [Tooltip("The text grid, one character per cell (design.md decision 2).")]
        public TextAsset layout;

        [Tooltip("Cell size, heights and collider sizes in metres.")]
        public LevelMetrics metrics = LevelMetrics.Default;

        [Header("Kit pieces (FBX models)")]
        [Tooltip("Floor tile, used when no floor variants are set. Its thickness sets how far foundations sit below the floor.")]
        public GameObject floor;

        [Tooltip("Floor tiles picked per cell from the seed (design.md decision 14). Placed by their bounds, so pivots do not matter. Empty: use 'floor'.")]
        public GameObject[] floorVariants;

        [Tooltip("Material put on the floor variants instead of their own, or none to keep it. VagrantFree: Vagrant_Floor, without alpha clipping, so tiles drawn small are not cut out (design.md decision 14).")]
        public Material floorMaterial;

        [Tooltip("Uniform scale of the floor variants (VagrantFree: 1.5, so a 2 m tile fills a 3 m cell).")]
        [Min(0.01f)] public float floorVariantScale = 1.5f;

        [Tooltip("Smallest drop of a raised cell's foundation top below the floor, so the two faces do not fight.")]
        [Min(0f)] public float foundationDrop = 0.02f;

        [Tooltip("Full block under raised floors (the foundations).")]
        public GameObject wall;

        [Tooltip("Half-height block: the base of a stair's upper cell.")]
        public GameObject wallLow;

        [Header("Generated walls (design.md decision 3a)")]
        [Tooltip("Material of the generated wall boxes: Game/ToonLit on the VagrantFree atlas, with the wall fade on.")]
        public Material wallMaterial;

        [Tooltip("Atlas region and the world size it covers once, for the four sides of a wall.")]
        public AtlasTile wallSide = new AtlasTile(new Rect(0.8125f, 0.295f, 0.172f, 0.154f), new Vector2(3f, 3f));

        [Tooltip("Atlas region and the world size it covers once, for the top of a wall.")]
        public AtlasTile wallTop = new AtlasTile(new Rect(0.787f, 0.348f, 0.182f, 0.072f), new Vector2(1.25f, 1.25f));

        [Tooltip("Asset the builder writes the wall meshes into, one per box size.")]
        public string wallMeshesPath = "Assets/Scenes/Dungeon/DungeonWallMeshes.asset";

        [Tooltip("Pillar piece, standing in the middle of its cell.")]
        public GameObject column;

        public GameObject stairs;

        [Tooltip("Railing panel, centred on its pivot and spanning one cell along its local X.")]
        public GameObject railing;

        [Tooltip("Uniform scale of every kit piece except the stairs.")]
        [Min(0.01f)] public float pieceScale = 3f;

        [Tooltip("Stair pieces: across, height, along the climb. Half height keeps a 2-cell flight at about 27 degrees.")]
        public Vector3 stairScale = new Vector3(3f, 1.5f, 3f);

        [Header("Torches")]
        [Tooltip("Placed on each 't' wall column. Needed only when the layout has torches.")]
        public GameObject torch;

        [Tooltip("Height of the torch above the floor it lights.")]
        [Min(0f)] public float torchHeight = 2.4f;

        [Tooltip("Distance of the torch out from the wall face.")]
        [Min(0f)] public float torchWallOffset = 0.3f;

        [Header("Variation")]
        [Tooltip("Seed for the floor tiles' random quarter turns; the same seed always builds the same scene.")]
        public int seed = 1337;

        /// <summary>The parsed layout, or null when there is no layout.</summary>
        public LevelGrid ParseLayout() => layout == null ? null : LevelGrid.Parse(layout.text);

        /// <summary>Lists every problem that stops a build. Empty means the config is usable.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            if (layout == null)
            {
                problems.Add("No layout text asset.");
            }
            else
            {
                LevelGrid grid = ParseLayout();
                foreach (LevelGridError error in grid.Errors)
                {
                    problems.Add($"Layout {layout.name}, {error}");
                }

                if (HasTorches(grid) && torch == null)
                {
                    problems.Add("The layout has torches ('t') but no torch prefab is set.");
                }
            }

            RequirePiece(problems, floor, nameof(floor));
            if (floorVariants != null)
            {
                for (int i = 0; i < floorVariants.Length; i++)
                {
                    RequirePiece(problems, floorVariants[i], $"{nameof(floorVariants)}[{i}]");
                }
            }
            RequirePiece(problems, wall, nameof(wall));
            RequirePiece(problems, wallLow, nameof(wallLow));
            RequirePiece(problems, column, nameof(column));
            RequirePiece(problems, stairs, nameof(stairs));
            RequirePiece(problems, railing, nameof(railing));

            if (metrics.CellSize <= 0f || metrics.RaisedHeight <= 0f)
            {
                problems.Add("Cell size and raised height must be above 0.");
            }

            if (wallMaterial == null)
            {
                problems.Add("No wall material is set.");
            }

            RequireTile(problems, wallSide, nameof(wallSide));
            RequireTile(problems, wallTop, nameof(wallTop));
            if (string.IsNullOrEmpty(wallMeshesPath) || !wallMeshesPath.StartsWith("Assets/") || !wallMeshesPath.EndsWith(".asset"))
            {
                problems.Add("The wall meshes path must be an .asset path under Assets/.");
            }

            if (metrics.WallRise <= 0f)
            {
                problems.Add("Wall rise must be above 0.");
            }

            if (metrics.WallThickness <= 0f || metrics.WallThickness >= metrics.CellSize * 0.5f)
            {
                problems.Add("Wall thickness must be above 0 and under half a cell.");
            }

            if (metrics.PillarColliderWidth <= 0f || metrics.PillarColliderWidth > metrics.CellSize)
            {
                problems.Add("Pillar collider width must be above 0 and no wider than a cell.");
            }

            if (stairScale.x <= 0f || stairScale.y <= 0f || stairScale.z <= 0f)
            {
                problems.Add("Stair scale must be above 0 on every axis.");
            }

            return problems;
        }

        private static bool HasTorches(LevelGrid grid)
        {
            for (int row = 0; row < grid.Height; row++)
            {
                for (int col = 0; col < grid.Width; col++)
                {
                    if (grid[col, row].Kind == CellKind.Torch)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void RequireTile(List<string> problems, AtlasTile tile, string field)
        {
            Rect uv = tile.Uv;
            if (uv.width <= 0f || uv.height <= 0f || uv.xMin < 0f || uv.yMin < 0f || uv.xMax > 1f || uv.yMax > 1f)
            {
                problems.Add($"'{field}' needs an atlas region inside 0 to 1 with a size above 0.");
            }

            if (tile.WorldSize.x <= 0f || tile.WorldSize.y <= 0f)
            {
                problems.Add($"'{field}' needs a world size above 0.");
            }
        }

        private static void RequirePiece(List<string> problems, GameObject piece, string field)
        {
            if (piece == null)
            {
                problems.Add($"Kit piece '{field}' is not set.");
            }
            else if (piece.GetComponentInChildren<MeshFilter>() == null)
            {
                problems.Add($"Kit piece '{field}' ({piece.name}) has no mesh.");
            }
        }
    }

    [CustomEditor(typeof(DungeonBuildConfig))]
    public sealed class DungeonBuildConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            List<string> problems = ((DungeonBuildConfig)target).Validate();
            if (problems.Count == 0)
            {
                EditorGUILayout.HelpBox("Config is valid.", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox(string.Join("\n", problems), MessageType.Error);
            }

            if (GUILayout.Button("Build Dungeon in the open scene"))
            {
                DungeonBuilder.BuildFromMenu();
            }
        }
    }
}
