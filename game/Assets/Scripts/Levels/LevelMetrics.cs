using System;
using UnityEngine.Serialization;

namespace Game.Levels
{
    /// <summary>
    /// Sizes the layout rules work with, in metres. The defaults are the planned dungeon (design.md decisions 2, 3, 6, 7);
    /// the builder config holds the tunable copy.
    /// </summary>
    [Serializable]
    public struct LevelMetrics
    {
        /// <summary>Width of one grid cell.</summary>
        public float CellSize;

        /// <summary>Floor top of a raised cell above the ground floor.</summary>
        public float RaisedHeight;

        /// <summary>How far every wall rises above the highest floor next to it.</summary>
        [FormerlySerializedAs("BackWallRise")]
        public float WallRise;

        /// <summary>Thickness of a wall slab and the side of a corner post.</summary>
        public float WallThickness;

        /// <summary>Height of a pillar above the ground floor.</summary>
        public float PillarHeight;

        /// <summary>Width of a pillar's square collider, centred in its cell; the rest of the cell is floor.</summary>
        public float PillarColliderWidth;

        /// <summary>How far wall, pillar and railing colliders reach above the highest floor next to them.</summary>
        public float ColliderRise;

        /// <summary>Thickness of floor and stair colliders (their top is the walkable surface).</summary>
        public float FloorColliderThickness;

        /// <summary>Thickness of railing colliders, measured inward from the cell edge.</summary>
        public float RailingColliderThickness;

        public static LevelMetrics Default => new LevelMetrics
        {
            CellSize = 3f,
            RaisedHeight = 3f,
            WallRise = 3f,
            WallThickness = 0.5f,
            PillarHeight = 3f,
            PillarColliderWidth = 0.9f,
            ColliderRise = 6f,
            FloorColliderThickness = 0.3f,
            RailingColliderThickness = 0.3f,
        };
    }
}
