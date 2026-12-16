using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Levels
{
    public sealed class AtlasBoxMeshTests
    {
        private static readonly AtlasTile Side = new AtlasTile(new Rect(0.5f, 0.25f, 0.25f, 0.125f), new Vector2(3f, 2f));
        private static readonly AtlasTile Top = new AtlasTile(new Rect(0.1f, 0.1f, 0.1f, 0.1f), new Vector2(1f, 1f));

        private Mesh _mesh;

        [TearDown]
        public void TearDown()
        {
            if (_mesh != null)
            {
                Object.DestroyImmediate(_mesh);
            }
        }

        [Test]
        public void TheBoxHasTheRequestedSizeWithItsPivotAtTheBottomCentre()
        {
            _mesh = AtlasBoxMesh.Build(new Vector3(3f, 6f, 0.5f), Side, Top);

            Assert.That(Vector3.Distance(_mesh.bounds.size, new Vector3(3f, 6f, 0.5f)), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(_mesh.bounds.center, new Vector3(0f, 3f, 0f)), Is.LessThan(0.001f));
        }

        [Test]
        public void EveryTriangleFacesOutOfTheBox()
        {
            _mesh = AtlasBoxMesh.Build(new Vector3(3f, 4.5f, 0.5f), Side, Top);
            Vector3[] v = _mesh.vertices;
            int[] t = _mesh.triangles;
            Vector3 boxCenter = _mesh.bounds.center;

            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 front = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                Vector3 centroid = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                Assert.That(Vector3.Dot(front, centroid - boxCenter), Is.GreaterThan(0f), $"triangle {i / 3} faces inward");
            }
        }

        [Test]
        public void TheBoxIsClosedOnAllSixSides()
        {
            _mesh = AtlasBoxMesh.Build(new Vector3(3f, 3f, 0.5f), Side, Top);
            Vector3[] normals = _mesh.normals;

            foreach (Vector3 side in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Assert.That(System.Array.Exists(normals, n => Vector3.Distance(n, side) < 0.001f), Is.True, $"no face toward {side}");
            }
        }

        [Test]
        public void EveryUvLiesInsideItsAtlasRegion()
        {
            _mesh = AtlasBoxMesh.Build(new Vector3(3f, 6f, 0.5f), Side, Top);
            Vector3[] normals = _mesh.normals;
            var uvs = new System.Collections.Generic.List<Vector2>();
            _mesh.GetUVs(0, uvs);

            for (int i = 0; i < uvs.Count; i++)
            {
                Rect region = Mathf.Abs(normals[i].y) > 0.5f ? Top.Uv : Side.Uv;
                Assert.That(uvs[i].x, Is.InRange(region.xMin - 0.0001f, region.xMax + 0.0001f), $"vertex {i}");
                Assert.That(uvs[i].y, Is.InRange(region.yMin - 0.0001f, region.yMax + 0.0001f), $"vertex {i}");
            }
        }

        [Test]
        public void ATallFaceIsSplitIntoTilesSoTheTextureKeepsItsScale()
        {
            // 6 m tall over a region 2 m high: 3 rows of tiles on each side; 3 m wide over 3 m: 1 column.
            _mesh = AtlasBoxMesh.Build(new Vector3(3f, 6f, 0.5f), Side, Top);
            int southQuads = 0;
            Vector3[] normals = _mesh.normals;
            for (int i = 0; i < normals.Length; i += 4)
            {
                if (Vector3.Distance(normals[i], Vector3.back) < 0.001f)
                {
                    southQuads++;
                }
            }

            Assert.That(southQuads, Is.EqualTo(3));
        }

        [TestCase(3f, 3f, 1)]
        [TestCase(3.0001f, 3f, 1)]
        [TestCase(4f, 3f, 2)]
        [TestCase(0.5f, 3f, 1)]
        [TestCase(6f, 2f, 3)]
        public void TileCountCoversTheEdge(float length, float tile, int expected)
        {
            Assert.That(AtlasBoxMesh.TileCount(length, tile), Is.EqualTo(expected));
        }

        [Test]
        public void APartialTileMapsAProportionalCropOfTheRegion()
        {
            // 0.5 m wide over a region 3 m wide: the crop is a sixth of the region's width.
            _mesh = AtlasBoxMesh.Build(new Vector3(0.5f, 2f, 0.5f), Side, Top);
            Vector3[] normals = _mesh.normals;
            var uvs = new System.Collections.Generic.List<Vector2>();
            _mesh.GetUVs(0, uvs);

            float minU = float.MaxValue;
            float maxU = float.MinValue;
            for (int i = 0; i < normals.Length; i++)
            {
                if (Vector3.Distance(normals[i], Vector3.back) < 0.001f)
                {
                    minU = Mathf.Min(minU, uvs[i].x);
                    maxU = Mathf.Max(maxU, uvs[i].x);
                }
            }

            Assert.That(maxU - minU, Is.EqualTo(Side.Uv.width / 6f).Within(0.0001f));
        }
    }
}
