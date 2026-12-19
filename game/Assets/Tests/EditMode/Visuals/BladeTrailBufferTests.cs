using Game.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Visuals
{
    public sealed class BladeTrailBufferTests
    {
        private static (Vector3[] v, Vector2[] uv) Arrays(BladeTrailBuffer b, int subdivisions)
        {
            int n = b.MaxVertices(subdivisions);
            return (new Vector3[n], new Vector2[n]);
        }

        [Test]
        public void FewerThanTwoSamplesBuildNothing()
        {
            var buffer = new BladeTrailBuffer(8, 1f);
            var (v, uv) = Arrays(buffer, 2);
            Assert.AreEqual(0, buffer.Build(0f, 2, v, uv));
            buffer.Add(Vector3.zero, Vector3.up, 0f);
            Assert.AreEqual(0, buffer.Build(0f, 2, v, uv));
        }

        [Test]
        public void TwoSamplesWithoutSubdivisionGiveOneQuad()
        {
            var buffer = new BladeTrailBuffer(8, 1f);
            buffer.Add(Vector3.zero, Vector3.up, 0f);
            buffer.Add(Vector3.right, Vector3.right + Vector3.up, 0.5f);
            var (v, uv) = Arrays(buffer, 1);

            int count = buffer.Build(0.5f, 1, v, uv);

            Assert.AreEqual(4, count);
            // Newest first, base then tip.
            Assert.AreEqual(Vector3.right, v[0]);
            Assert.AreEqual(Vector3.right + Vector3.up, v[1]);
            Assert.AreEqual(Vector3.zero, v[2]);
            Assert.AreEqual(Vector3.up, v[3]);
            Assert.AreEqual(new Vector2(0f, 0f), uv[0]);
            Assert.AreEqual(new Vector2(0f, 1f), uv[1]);
            Assert.AreEqual(0.5f, uv[2].x, 1e-5f);
        }

        [Test]
        public void SubdivisionPassesThroughTheSamples()
        {
            var buffer = new BladeTrailBuffer(8, 1f);
            buffer.Add(new Vector3(0, 0, 0), new Vector3(0, 1, 0), 0f);
            buffer.Add(new Vector3(1, 0, 1), new Vector3(1, 1, 1), 0.1f);
            buffer.Add(new Vector3(2, 0, 0), new Vector3(2, 1, 0), 0.2f);
            var (v, uv) = Arrays(buffer, 4);

            int count = buffer.Build(0.2f, 4, v, uv);

            Assert.AreEqual((2 * 4 + 1) * 2, count);
            Assert.That(Vector3.Distance(v[0], new Vector3(2, 0, 0)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(v[8], new Vector3(1, 0, 1)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(v[count - 2], Vector3.zero), Is.LessThan(1e-4f));
        }

        [Test]
        public void PruneDropsSamplesOlderThanLifetime()
        {
            var buffer = new BladeTrailBuffer(8, 0.1f);
            buffer.Add(Vector3.zero, Vector3.up, 0f);
            buffer.Add(Vector3.zero, Vector3.up, 0.05f);
            buffer.Add(Vector3.zero, Vector3.up, 0.12f);

            buffer.Prune(0.13f);

            Assert.AreEqual(2, buffer.Count);
        }

        [Test]
        public void FullBufferDropsTheOldestSample()
        {
            var buffer = new BladeTrailBuffer(3, 10f);
            for (int i = 0; i < 5; i++)
            {
                buffer.Add(new Vector3(i, 0, 0), new Vector3(i, 1, 0), i * 0.01f);
            }

            var (v, uv) = Arrays(buffer, 1);
            int count = buffer.Build(0.05f, 1, v, uv);

            Assert.AreEqual(3, buffer.Count);
            Assert.AreEqual(6, count);
            Assert.AreEqual(new Vector3(4, 0, 0), v[0]);
            Assert.AreEqual(new Vector3(2, 0, 0), v[4]);
        }

        [Test]
        public void MaxVerticesCoversAFullBuild()
        {
            var buffer = new BladeTrailBuffer(5, 10f);
            for (int i = 0; i < 5; i++)
            {
                buffer.Add(new Vector3(i, 0, 0), new Vector3(i, 1, 0), i * 0.01f);
            }

            var (v, uv) = Arrays(buffer, 3);
            Assert.AreEqual(v.Length, buffer.Build(0.05f, 3, v, uv));
        }
    }
}
