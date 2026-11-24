using Game.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.Combat
{
    public sealed class ComboConfigTests
    {
        [Test]
        public void DefaultConfigProducesValidTimings()
        {
            var config = ScriptableObject.CreateInstance<ComboConfig>();
            try
            {
                Assert.IsNull(config.ToTimings().Validate());
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
