using System.Collections.Generic;

namespace Game.Enemies.Waves
{
    /// <summary>
    /// Plain logic: holds batches of pending items (one batch per wave) and releases a whole batch once its
    /// summon time has passed. Time only advances through <see cref="Tick"/>, so a delta time of 0 (game paused)
    /// holds everything.
    /// </summary>
    public sealed class SummonQueue<T>
    {
        private sealed class Batch
        {
            public float Remaining;
            public readonly List<T> Items = new List<T>();
        }

        private readonly List<Batch> batches = new List<Batch>();

        /// <summary>Number of items still waiting, over all batches.</summary>
        public int PendingCount
        {
            get
            {
                int count = 0;
                foreach (Batch batch in batches)
                {
                    count += batch.Items.Count;
                }

                return count;
            }
        }

        /// <summary>
        /// Queues <paramref name="items"/> as one batch released after <paramref name="summonTime"/> seconds.
        /// A summon time of 0 or less releases on the next <see cref="Tick"/>. An empty batch is ignored.
        /// </summary>
        public void Enqueue(IEnumerable<T> items, float summonTime)
        {
            var batch = new Batch { Remaining = summonTime > 0f ? summonTime : 0f };
            batch.Items.AddRange(items);
            if (batch.Items.Count > 0)
            {
                batches.Add(batch);
            }
        }

        /// <summary>
        /// Advances every batch by <paramref name="deltaTime"/> and appends the items of each batch whose summon
        /// time has passed to <paramref name="released"/>, in the order they were queued.
        /// </summary>
        public void Tick(float deltaTime, List<T> released)
        {
            float dt = deltaTime > 0f ? deltaTime : 0f;
            for (int i = 0; i < batches.Count; i++)
            {
                Batch batch = batches[i];
                batch.Remaining -= dt;
                if (batch.Remaining <= 0f)
                {
                    released.AddRange(batch.Items);
                    batches.RemoveAt(i);
                    i--;
                }
            }
        }

        /// <summary>Appends every pending item to <paramref name="dropped"/> and empties the queue.</summary>
        public void Clear(List<T> dropped = null)
        {
            if (dropped != null)
            {
                foreach (Batch batch in batches)
                {
                    dropped.AddRange(batch.Items);
                }
            }

            batches.Clear();
        }
    }
}
