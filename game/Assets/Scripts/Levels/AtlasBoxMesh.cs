using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// One region of a texture atlas and the world size it covers once, for <see cref="AtlasBoxMesh"/>.
    /// </summary>
    [System.Serializable]
    public struct AtlasTile
    {
        /// <summary>The region in UV space (0 to 1).</summary>
        public Rect Uv;

        /// <summary>World width and height, in metres, that the region covers once.</summary>
        public Vector2 WorldSize;

        public AtlasTile(Rect uv, Vector2 worldSize)
        {
            Uv = uv;
            WorldSize = worldSize;
        }
    }

    /// <summary>
    /// Builds closed boxes textured from one region of an atlas (design.md decision 3a). An atlas region cannot wrap, so
    /// each face is split into tiles no larger than the region's world size, and each tile maps a crop of the region:
    /// the texture keeps its scale on a box of any size instead of stretching.
    /// </summary>
    public static class AtlasBoxMesh
    {
        private const float Epsilon = 0.0001f;

        /// <summary>
        /// A box of <paramref name="size"/> with its pivot at the centre of its bottom face. The four sides use
        /// <paramref name="side"/>, upright and tiled from the bottom; the top and bottom use <paramref name="top"/>,
        /// tiled from the box's south-west corner.
        /// </summary>
        public static Mesh Build(Vector3 size, AtlasTile side, AtlasTile top, string name = "AtlasBox")
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            Vector3 half = new Vector3(size.x * 0.5f, 0f, size.z * 0.5f);
            Vector3 min = new Vector3(-half.x, 0f, -half.z);
            Vector3 max = new Vector3(half.x, size.y, half.z);

            // Each side: origin at its bottom-left seen from outside, u to the viewer's right, v up.
            AddFace(new Vector3(min.x, 0f, min.z), Vector3.right, size.x, Vector3.up, size.y, Vector3.back, side, vertices, normals, uvs, triangles);
            AddFace(new Vector3(max.x, 0f, min.z), Vector3.forward, size.z, Vector3.up, size.y, Vector3.right, side, vertices, normals, uvs, triangles);
            AddFace(new Vector3(max.x, 0f, max.z), Vector3.left, size.x, Vector3.up, size.y, Vector3.forward, side, vertices, normals, uvs, triangles);
            AddFace(new Vector3(min.x, 0f, max.z), Vector3.back, size.z, Vector3.up, size.y, Vector3.left, side, vertices, normals, uvs, triangles);

            AddFace(new Vector3(min.x, max.y, min.z), Vector3.right, size.x, Vector3.forward, size.z, Vector3.up, top, vertices, normals, uvs, triangles);
            AddFace(new Vector3(min.x, 0f, max.z), Vector3.right, size.x, Vector3.back, size.z, Vector3.down, top, vertices, normals, uvs, triangles);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>How many tiles a face edge of <paramref name="length"/> is split into for a region covering <paramref name="tileLength"/>.</summary>
        public static int TileCount(float length, float tileLength)
        {
            return Mathf.Max(1, Mathf.CeilToInt(length / tileLength - Epsilon));
        }

        private static void AddFace(
            Vector3 origin, Vector3 uAxis, float uLength, Vector3 vAxis, float vLength, Vector3 normal, AtlasTile tile,
            List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            int uTiles = TileCount(uLength, tile.WorldSize.x);
            int vTiles = TileCount(vLength, tile.WorldSize.y);
            for (int j = 0; j < vTiles; j++)
            {
                float v0 = j * tile.WorldSize.y;
                float v1 = Mathf.Min(vLength, v0 + tile.WorldSize.y);
                for (int i = 0; i < uTiles; i++)
                {
                    float u0 = i * tile.WorldSize.x;
                    float u1 = Mathf.Min(uLength, u0 + tile.WorldSize.x);
                    AddQuad(origin, uAxis, vAxis, normal, u0, u1, v0, v1, tile, vertices, normals, uvs, triangles);
                }
            }
        }

        private static void AddQuad(
            Vector3 origin, Vector3 uAxis, Vector3 vAxis, Vector3 normal, float u0, float u1, float v0, float v1,
            AtlasTile tile, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            int first = vertices.Count;
            Vector3 p00 = origin + uAxis * u0 + vAxis * v0;
            Vector3 p10 = origin + uAxis * u1 + vAxis * v0;
            Vector3 p11 = origin + uAxis * u1 + vAxis * v1;
            Vector3 p01 = origin + uAxis * u0 + vAxis * v1;
            vertices.Add(p00);
            vertices.Add(p10);
            vertices.Add(p11);
            vertices.Add(p01);

            // The crop starts at the region's corner, so every tile shows the same part of the texture's scale.
            float uSpan = (u1 - u0) / tile.WorldSize.x;
            float vSpan = (v1 - v0) / tile.WorldSize.y;
            Vector2 a = tile.Uv.min;
            Vector2 b = new Vector2(tile.Uv.xMin + tile.Uv.width * uSpan, tile.Uv.yMin + tile.Uv.height * vSpan);
            uvs.Add(new Vector2(a.x, a.y));
            uvs.Add(new Vector2(b.x, a.y));
            uvs.Add(new Vector2(b.x, b.y));
            uvs.Add(new Vector2(a.x, b.y));

            for (int k = 0; k < 4; k++)
            {
                normals.Add(normal);
            }

            // Unity draws a triangle's front where Cross(b - a, c - a) points.
            bool frontIsOut = Vector3.Dot(Vector3.Cross(p01 - p00, p11 - p00), normal) > 0f;
            if (frontIsOut)
            {
                triangles.AddRange(new[] { first, first + 3, first + 2, first, first + 2, first + 1 });
            }
            else
            {
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
        }
    }
}
