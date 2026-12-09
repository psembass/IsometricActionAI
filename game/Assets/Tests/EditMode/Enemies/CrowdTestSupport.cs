using System;
using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;

namespace Game.Tests.EditMode.Enemies
{
    /// <summary>Builds crowd settings with chosen fields (JSON over the defaults) and scripted random rolls.</summary>
    internal static class CrowdTestSupport
    {
        public static EnemyCrowdSettings Settings(string json = null)
        {
            var s = new EnemyCrowdSettings();
            if (!string.IsNullOrEmpty(json))
            {
                JsonUtility.FromJsonOverwrite(json, s);
            }

            return s;
        }
    }

    /// <summary>Returns the queued rolls in order, then <see cref="Fallback"/>, and counts the calls.</summary>
    internal sealed class ScriptedRolls
    {
        private readonly Queue<float> _rolls;

        public ScriptedRolls(params float[] rolls)
        {
            _rolls = new Queue<float>(rolls);
        }

        /// <summary>Returned once the queue is empty: high enough to fail every chance below 1.</summary>
        public float Fallback { get; set; } = 0.99f;

        public int Calls { get; private set; }

        public int Left => _rolls.Count;

        public void Push(params float[] rolls)
        {
            foreach (float r in rolls)
            {
                _rolls.Enqueue(r);
            }
        }

        public Func<float> Source => Next;

        private float Next()
        {
            Calls++;
            return _rolls.Count > 0 ? _rolls.Dequeue() : Fallback;
        }
    }
}
