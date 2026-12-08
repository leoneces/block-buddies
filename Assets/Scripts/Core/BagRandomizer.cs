using System;
using System.Collections.Generic;

namespace BlockBuddies.Core
{
    /// <summary>Bag randomizer: every group of <see cref="Tetromino.PieceCount"/> pieces contains each piece exactly once, in random order.</summary>
    public class BagRandomizer
    {
        readonly Random random;
        readonly List<PieceType> queue = new List<PieceType>();

        public BagRandomizer(int seed) { random = new Random(seed); }

        public PieceType Next()
        {
            Ensure(1);
            var p = queue[0];
            queue.RemoveAt(0);
            return p;
        }

        public PieceType Peek(int index)
        {
            Ensure(index + 1);
            return queue[index];
        }

        void Ensure(int count)
        {
            while (queue.Count < count) RefillBag();
        }

        void RefillBag()
        {
            var bag = new PieceType[Tetromino.PieceCount];
            for (int i = 0; i < bag.Length; i++) bag[i] = (PieceType)i;
            for (int i = bag.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
            queue.AddRange(bag);
        }
    }
}
