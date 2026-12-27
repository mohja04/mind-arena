using System.Collections.Generic;

namespace SyndicateMafia.Server
{
    /// <summary>Deterministic seat-ordered turn queue. No Unity or networking dependencies.</summary>
    public sealed class MafiaTurnRules
    {
        private readonly List<int> turnOrder = new List<int>();
        private int cursor = -1;

        public void Begin(IEnumerable<int> alivePlayerIds, IDictionary<int, int> seatByPlayer)
        {
            turnOrder.Clear();
            foreach (int id in alivePlayerIds) turnOrder.Add(id);
            turnOrder.Sort((a, b) => seatByPlayer[a].CompareTo(seatByPlayer[b]));
            cursor = -1;
        }

        public int Next()
        {
            cursor++;
            return cursor >= 0 && cursor < turnOrder.Count ? turnOrder[cursor] : -1;
        }

        public bool HasNext => cursor + 1 < turnOrder.Count;
        public void Remove(int playerId)
        {
            int index = turnOrder.IndexOf(playerId);
            if (index < 0) return;
            turnOrder.RemoveAt(index);
            if (index <= cursor) cursor--;
        }
    }
}