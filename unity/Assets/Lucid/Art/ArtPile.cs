using Unity.Collections;
using UnityEngine;

namespace Lucid.Art
{
    /// A list that grows outside the memory the app sweeps. A place is some hundred megabytes of corners while it is being
    /// made; in ordinary lists, each time one of them doubled, the thread that draws had to wait, and the view stood still
    /// for a fifth of a second. What is taken here is not given back by itself: whoever makes a pile calls `Free`.
    public sealed class ArtPile<T> where T : struct
    {
        NativeArray<T> all;

        public int Count { get; private set; }
        public T this[int i] { get => all[i]; set => all[i] = value; }
        /// All that is in it, without a copy. Good until the next `Add`, `Fill` or `Free`.
        public NativeArray<T> All => all.GetSubArray(0, Count);

        public void Add(T one)
        {
            if (Count == all.Length) Room(Mathf.Max(64, Count * 2));
            all[Count++] = one;
        }

        /// Exactly so many, all the same.
        public void Fill(int count, T one)
        {
            if (count > all.Length) Room(count);
            Count = count;
            for (var i = 0; i < count; i++) all[i] = one;
        }

        void Room(int room)
        {
            var more = new NativeArray<T>(room, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            if (Count > 0) NativeArray<T>.Copy(all, more, Count);
            if (all.IsCreated) all.Dispose();
            else System.Threading.Interlocked.Increment(ref ArtPiles.Held);
            all = more;
        }

        public void Free()
        {
            if (!all.IsCreated) return;
            all.Dispose();
            all = default;
            Count = 0;
            System.Threading.Interlocked.Decrement(ref ArtPiles.Held);
        }
    }

    public static class ArtPiles
    {
        /// How many piles have not been given back, for a test: none, once a place is made or left.
        public static int Held;
    }
}
