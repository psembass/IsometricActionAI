using System.Collections.Generic;
using System.Globalization;
using Game.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    /// <summary>
    /// <c>Game &gt; Level &gt; Build Dungeon</c>: builds the layout grid into the open scene under <c>Dungeon/Generated</c>
    /// (design.md decisions 2–10). Everything under <c>Generated</c> is replaced on each run; <c>Dungeon/Dressing</c> is
    /// never touched. Kit pieces get no colliders; the colliders are separate boxes from <see cref="LevelColliders"/>.
    /// </summary>
    public static class DungeonBuilder
    {
        public const string RootName = "Dungeon";
        public const string GeneratedName = "Generated";
        public const string DressingName = "Dressing";
        public const string PlayerStartName = "PlayerStart";

        private static readonly string[] Groups = { "Floor", "Foundations", "Walls", "Stairs", "Railings", "Pillars", "Colliders", "Torches", "Gates" };

        /// <summary>What one build made.</summary>
        public struct Report
        {
            public int Pieces;
            public int Colliders;
            public int Torches;
            public int Gates;
            public int Replaced;

            public override string ToString() =>
                $"Build Dungeon: made {Pieces} kit pieces, {Colliders} colliders, {Torches} torches and {Gates} gate markers; " +
                $"replaced {Replaced} objects under {RootName}/{GeneratedName}.";
        }

        [MenuItem("Game/Level/Build Dungeon")]
        public static void BuildFromMenu()
        {
            string[] guids = AssetDatabase.FindAssets("t:" + nameof(DungeonBuildConfig));
            if (guids.Length != 1)
            {
                Debug.LogError($"Build Dungeon: expected exactly one {nameof(DungeonBuildConfig)} asset in the project, found {guids.Length}.");
                return;
            }

            var config = AssetDatabase.LoadAssetAtPath<DungeonBuildConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
            Build(config, SceneManager.GetActiveScene());
        }

        /// <summary>Builds into <paramref name="scene"/>. Logs and returns false if the config has problems.</summary>
        public static bool Build(DungeonBuildConfig config, Scene scene, out Report report)
        {
            report = default;
            List<string> problems = config.Validate();
            if (problems.Count > 0)
            {
                Debug.LogError($"Build Dungeon: {config.name} has problems, nothing was built:\n" + string.Join("\n", problems), config);
                return false;
            }

            LevelGrid grid = config.ParseLayout();
            GameObject root = FindOrCreateRoot(scene);
            report.Replaced = ReplaceGenerated(root.transform, out Transform generated);
            EnsureChild(root.transform, DressingName);

            var groups = new Dictionary<string, Transform>();
            foreach (string group in Groups)
            {
                groups[group] = EnsureChild(generated, group);
            }

            var wallMeshes = new WallMeshStore(config);
            var context = new BuildContext(config, grid, groups, wallMeshes);
            context.BuildCells();
            context.BuildRailings();
            context.BuildColliders();
            context.BuildTorches();
            context.BuildGates();

            var start = new GameObject(PlayerStartName);
            start.transform.SetParent(generated, false);
            start.transform.localPosition = LevelColliders.CellCenter(grid.Start, config.metrics.CellSize);

            wallMeshes.Save();
            report.Pieces = context.Pieces;
            report.Colliders = context.Colliders;
            report.Torches = context.Torches;
            report.Gates = context.Gates;
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log(report.ToString(), root);
            return true;
        }

        public static bool Build(DungeonBuildConfig config, Scene scene) => Build(config, scene, out _);

        private static GameObject FindOrCreateRoot(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == RootName)
                {
                    return go;
                }
            }

            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            Undo.RegisterCreatedObjectUndo(root, "Build Dungeon");
            return root;
        }

        private static int ReplaceGenerated(Transform root, out Transform generated)
        {
            int replaced = 0;
            Transform old = root.Find(GeneratedName);
            if (old != null)
            {
                replaced = old.GetComponentsInChildren<Transform>(true).Length - 1;
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            var go = new GameObject(GeneratedName);
            go.transform.SetParent(root, false);
            go.transform.SetSiblingIndex(0);
            Undo.RegisterCreatedObjectUndo(go, "Build Dungeon");
            generated = go.transform;
            return replaced;
        }

        private static Transform EnsureChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Build Dungeon");
            return go.transform;
        }

        private sealed class BuildContext
        {
            private readonly DungeonBuildConfig _config;
            private readonly LevelGrid _grid;
            private readonly Dictionary<string, Transform> _groups;
            private readonly LevelMetrics _m;
            private readonly System.Random _random;
            private readonly float _floorThickness;
            private readonly float _blockHeight;
            private readonly float _lowBlockHeight;
            private readonly WallMeshStore _wallMeshes;

            public int Pieces;
            public int Colliders;
            public int Torches;
            public int Gates;

            public BuildContext(DungeonBuildConfig config, LevelGrid grid, Dictionary<string, Transform> groups, WallMeshStore wallMeshes)
            {
                _wallMeshes = wallMeshes;
                _config = config;
                _grid = grid;
                _groups = groups;
                _m = config.metrics;
                _random = new System.Random(config.seed);
                _floorThickness = UsesFloorVariants ? 0f : MeshHeight(config.floor) * config.pieceScale;
                _blockHeight = MeshHeight(config.wall) * config.pieceScale;
                _lowBlockHeight = MeshHeight(config.wallLow) * config.pieceScale;
            }

            public void BuildCells()
            {
                for (int row = 0; row < _grid.Height; row++)
                {
                    for (int col = 0; col < _grid.Width; col++)
                    {
                        var pos = new GridPos(col, row);
                        Vector3 center = Center(pos);
                        switch (_grid[pos].Kind)
                        {
                            case CellKind.Ground:
                                FloorTile(center, 0f);
                                break;
                            case CellKind.Raised:
                                // The foundation sits under the tile so its top face does not fight the tile's.
                                Piece(_config.wall, "Foundations", center + Vector3.up * -Mathf.Max(_floorThickness, _config.foundationDrop), 0f, Uniform);
                                FloorTile(center, _m.RaisedHeight);
                                break;
                            case CellKind.Wall:
                            case CellKind.Torch:
                                WallColumn(pos, center, WallHeightRule.Height(_grid, pos, _m));
                                break;
                            case CellKind.Pillar:
                                // A slim column in the middle of an ordinary ground cell (design.md decision 12a).
                                FloorTile(center, 0f);
                                Piece(_config.column, "Pillars", center, 0f, Uniform);
                                break;
                            case CellKind.Stair:
                                StairCell(pos, center);
                                break;
                        }
                    }
                }
            }

            public void BuildRailings()
            {
                foreach (RailingEdge edge in RailingRule.Edges(_grid, _m))
                {
                    // The panel spans its local X, so turn it to run along the edge, and stand it in the middle of
                    // the railing collider just inside the edge.
                    float yaw = GridDirections.IsNorthSouth(edge.Side) ? 0f : 90f;
                    float inset = _m.CellSize * 0.5f - _m.RailingColliderThickness * 0.5f;
                    Vector3 position = Center(edge.Cell) + LevelColliders.Direction(edge.Side) * inset + Vector3.up * edge.BaseHeight;
                    GameObject panel = Piece(_config.railing, "Railings", position, yaw, Uniform);

                    // Thin bars cast a busy shadow pattern on the floor below; the panel reads better without it.
                    foreach (Renderer renderer in panel.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }

            public void BuildColliders()
            {
                Transform blockers = MakeBlockersGroup(_groups["Colliders"]);
                var counts = new Dictionary<LevelBoxKind, int>();
                foreach (LevelBox box in LevelColliders.Build(_grid, _m))
                {
                    counts.TryGetValue(box.Kind, out int n);
                    counts[box.Kind] = n + 1;
                    var go = new GameObject($"{box.Kind}_{n}");
                    bool blocker = box.Kind == LevelBoxKind.Wall || box.Kind == LevelBoxKind.Pillar || box.Kind == LevelBoxKind.Railing;
                    go.transform.SetParent(blocker ? blockers : _groups["Colliders"], false);
                    go.transform.localPosition = box.Center;
                    go.transform.localRotation = box.Rotation;
                    go.AddComponent<BoxCollider>().size = box.Size;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                    Colliders++;
                }
            }

            /// <summary>
            /// Walls, pillars and railings go under <c>Colliders/Blockers</c>, which carries a NavMeshModifier set to the
            /// Not Walkable area: the boxes still cut the NavMesh, but their flat tops do not bake into unreachable
            /// islands. The modifier is added by type name so that this assembly needs no reference to the AI
            /// Navigation package.
            /// </summary>
            private static Transform MakeBlockersGroup(Transform colliders)
            {
                var go = new GameObject("Blockers");
                go.transform.SetParent(colliders, false);
                System.Type modifierType = System.Type.GetType(NavMeshModifierType);
                if (modifierType == null)
                {
                    Debug.LogError($"Build Dungeon: type {NavMeshModifierType} not found; wall tops will bake as NavMesh islands.");
                    return go.transform;
                }

                var modifier = go.AddComponent(modifierType);
                var serialized = new SerializedObject(modifier);
                serialized.FindProperty("m_OverrideArea").boolValue = true;
                serialized.FindProperty("m_Area").intValue = UnityEngine.AI.NavMesh.GetAreaFromName(NotWalkableArea);
                serialized.FindProperty("m_ApplyToChildren").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return go.transform;
            }

            private const string NavMeshModifierType = "Unity.AI.Navigation.NavMeshModifier, Unity.AI.Navigation";
            private const string NotWalkableArea = "Not Walkable";

            public void BuildTorches()
            {
                if (_config.torch == null)
                {
                    return;
                }

                for (int row = 0; row < _grid.Height; row++)
                {
                    for (int col = 0; col < _grid.Width; col++)
                    {
                        var pos = new GridPos(col, row);
                        if (_grid[pos].Kind != CellKind.Torch || !TorchRules.TryGetFace(_grid, pos, out GridDirection face))
                        {
                            continue;
                        }

                        float floor = _grid.LevelHeight(pos.Step(face), _m);
                        Vector3 position = Center(pos)
                            + LevelColliders.Direction(face) * (_m.CellSize * 0.5f + _config.torchWallOffset)
                            + Vector3.up * (floor + _config.torchHeight);
                        var torch = (GameObject)PrefabUtility.InstantiatePrefab(_config.torch, _groups["Torches"]);
                        torch.name = $"Torch_{col}_{row}";
                        torch.transform.localPosition = position;
                        torch.transform.localRotation = Quaternion.Euler(0f, GridDirections.Yaw(face), 0f);
                        Torches++;
                    }
                }
            }

            public void BuildGates()
            {
                foreach (GateSpan span in _grid.Gates)
                {
                    var go = new GameObject("Gate_" + span.Id);
                    go.transform.SetParent(_groups["Gates"], false);
                    go.transform.localPosition = new Vector3(span.Center.x * _m.CellSize, span.FloorHeight(_m), span.Center.y * _m.CellSize);
                    go.transform.localRotation = Quaternion.Euler(0f, GridDirections.Yaw(span.Facing), 0f);
                    go.AddComponent<GateMarker>().Configure(span.Id, span.WidthCells * _m.CellSize);
                    Gates++;
                }
            }

            private Vector3 Uniform => Vector3.one * _config.pieceScale;

            private Vector3 Center(GridPos pos) => LevelColliders.CellCenter(pos, _m.CellSize);

            private bool UsesFloorVariants => _config.floorVariants != null && _config.floorVariants.Length > 0;

            private void FloorTile(Vector3 center, float top)
            {
                float yaw = _random.Next(4) * 90f;
                if (!UsesFloorVariants)
                {
                    Piece(_config.floor, "Floor", center + Vector3.up * (top - _floorThickness), yaw, Uniform);
                    return;
                }

                // Centre the tile's bounds on the cell, with its top at the floor height, whatever its pivot.
                GameObject tile = _config.floorVariants[_random.Next(_config.floorVariants.Length)];
                Bounds bounds = MeshBounds(tile);
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                Vector3 offset = rotation * (bounds.center * _config.floorVariantScale);
                var position = new Vector3(center.x - offset.x, top - bounds.max.y * _config.floorVariantScale, center.z - offset.z);
                GameObject placed = Piece(tile, "Floor", position, yaw, Vector3.one * _config.floorVariantScale);
                if (_config.floorMaterial != null)
                {
                    foreach (Renderer renderer in placed.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.sharedMaterial = _config.floorMaterial;
                    }
                }
            }

            /// <summary>
            /// The generated boxes of one wall column: slabs against the floors next to it and posts at outer corners
            /// (design.md decision 3a). Each stands from just below the ground floor to the wall's height. A column with
            /// no floor next to it draws nothing; its collider is built separately.
            /// </summary>
            private void WallColumn(GridPos pos, Vector3 center, float height)
            {
                float bottom = -_config.foundationDrop;
                foreach (WallPiece piece in WallPieceRule.Pieces(_grid, pos))
                {
                    WallPieceRule.Footprint(piece, _m, out Vector2 offset, out Vector2 footprint);
                    var size = new Vector3(footprint.x, height - bottom, footprint.y);

                    var go = new GameObject($"Wall_{piece.Kind}");
                    go.transform.SetParent(_groups["Walls"], false);
                    go.transform.localPosition = center + new Vector3(offset.x, bottom, offset.y);
                    go.AddComponent<MeshFilter>().sharedMesh = _wallMeshes.Get(size);
                    go.AddComponent<MeshRenderer>().sharedMaterial = _config.wallMaterial;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                    Pieces++;
                }
            }

            private void StairCell(GridPos pos, Vector3 center)
            {
                if (!_grid.TryGetFlight(pos, out StairFlight flight))
                {
                    return;
                }

                float bottom = 0f;
                if (pos == flight.Upper)
                {
                    Piece(_config.wallLow, "Stairs", center, 0f, Uniform);
                    bottom = _lowBlockHeight;
                }

                // Two half-width kit stairs side by side fill the cell; the kit piece climbs toward its local +Z.
                float yaw = GridDirections.Yaw(flight.Climb);
                Vector3 across = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * (_m.CellSize * 0.25f);
                Piece(_config.stairs, "Stairs", center - across + Vector3.up * bottom, yaw, _config.stairScale);
                Piece(_config.stairs, "Stairs", center + across + Vector3.up * bottom, yaw, _config.stairScale);
            }

            private GameObject Piece(GameObject prefab, string group, Vector3 localPosition, float yaw, Vector3 scale)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _groups[group]);
                go.transform.localPosition = localPosition;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = scale;
                foreach (Collider collider in go.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(collider);
                }

                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                Pieces++;
                return go;
            }

            /// <summary>Mesh bounds in the piece's own space (root unscaled).</summary>
            private static Bounds MeshBounds(GameObject piece)
            {
                MeshFilter filter = piece.GetComponentInChildren<MeshFilter>();
                Matrix4x4 toRoot = piece.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                return GeometryUtility.CalculateBounds(filter.sharedMesh.vertices, toRoot);
            }

            private static float MeshHeight(GameObject piece)
            {
                MeshFilter filter = piece.GetComponentInChildren<MeshFilter>();
                return filter.sharedMesh.bounds.size.y * filter.transform.lossyScale.y;
            }
        }

        /// <summary>
        /// The generated wall meshes, one per box size, kept as sub-assets of one asset file so the scene references
        /// stay valid across rebuilds: a mesh that exists is rebuilt in place, and a mesh no wall uses any more is removed.
        /// </summary>
        private sealed class WallMeshStore
        {
            private readonly DungeonBuildConfig _config;
            private readonly Dictionary<string, Mesh> _existing = new Dictionary<string, Mesh>();
            private readonly HashSet<string> _used = new HashSet<string>();
            private Object _main;

            public WallMeshStore(DungeonBuildConfig config)
            {
                _config = config;
                _main = AssetDatabase.LoadMainAssetAtPath(config.wallMeshesPath);
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(config.wallMeshesPath))
                {
                    if (asset is Mesh mesh)
                    {
                        _existing[mesh.name] = mesh;
                    }
                }
            }

            public Mesh Get(Vector3 size)
            {
                string name = string.Format(CultureInfo.InvariantCulture, "WallBox_{0:0.00}x{1:0.00}x{2:0.00}", size.x, size.y, size.z);
                if (_existing.TryGetValue(name, out Mesh mesh))
                {
                    if (_used.Add(name))
                    {
                        Mesh fresh = AtlasBoxMesh.Build(size, _config.wallSide, _config.wallTop, name);
                        CopyInto(fresh, mesh);
                        Object.DestroyImmediate(fresh);
                        EditorUtility.SetDirty(mesh);
                    }

                    return mesh;
                }

                mesh = AtlasBoxMesh.Build(size, _config.wallSide, _config.wallTop, name);
                if (_main == null)
                {
                    AssetDatabase.CreateAsset(mesh, _config.wallMeshesPath);
                    _main = mesh;
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, _main);
                }

                _existing[name] = mesh;
                _used.Add(name);
                return mesh;
            }

            public void Save()
            {
                foreach (KeyValuePair<string, Mesh> entry in _existing)
                {
                    if (!_used.Contains(entry.Key) && entry.Value != _main)
                    {
                        AssetDatabase.RemoveObjectFromAsset(entry.Value);
                        Object.DestroyImmediate(entry.Value, true);
                    }
                }

                if (_main != null)
                {
                    EditorUtility.SetDirty(_main);
                    AssetDatabase.SaveAssetIfDirty(_main);
                }
            }

            private static void CopyInto(Mesh source, Mesh target)
            {
                target.Clear();
                target.SetVertices(source.vertices);
                target.SetNormals(source.normals);
                target.SetTangents(source.tangents);
                target.SetUVs(0, source.uv);
                target.SetTriangles(source.triangles, 0);
                target.RecalculateBounds();
            }
        }
    }
}
