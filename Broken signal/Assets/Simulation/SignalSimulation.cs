using System.Collections.Generic;
using UnityEngine;

namespace TornSignal
{
    public enum SignalState { Moving, Received, Lost }

    public sealed class SignalSimulation
    {
        public const int Size = 8;
        readonly char[,] board;
        HashSet<(Vector2Int cell, Vector2Int direction)> rays = new();
        readonly HashSet<HashSet<(Vector2Int, Vector2Int)>> seen = new(HashSet<(Vector2Int, Vector2Int)>.CreateSetComparer());
        readonly HashSet<Vector2Int> heads = new();
        readonly List<(Vector2Int from, Vector2Int to)> segments = new();
        public IReadOnlyList<(Vector2Int from, Vector2Int to)> Segments => segments;
        public SignalState State { get; private set; }

        internal SignalSimulation(char[,] snapshot)
        {
            board = snapshot;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (board[x, y] == '>')
                    {
                        var source = new Vector2Int(x, y);
                        rays.Add((source, Vector2Int.right));
                        heads.Add(source);
                        return;
                    }
        }

        public bool IsHead(int x, int y) => heads.Contains(new Vector2Int(x, y));

        public void Step()
        {
            if (State != SignalState.Moving) return;
            var next = new HashSet<(Vector2Int cell, Vector2Int direction)>();
            segments.Clear();
            heads.Clear();
            foreach (var (from, direction) in rays)
            {
                var cell = from + direction;
                if (cell.x < 0 || cell.y < 0 || cell.x >= Size || cell.y >= Size) continue;
                segments.Add((from, cell));
                switch (board[cell.x, cell.y])
                {
                    case '#': break;
                    case 'o': State = SignalState.Received; break;
                    case '/': next.Add((cell, new Vector2Int(-direction.y, -direction.x))); break;
                    case '\\': next.Add((cell, new Vector2Int(direction.y, direction.x))); break;
                    case '+':
                        var sideways = new Vector2Int(-direction.y, direction.x);
                        next.Add((cell, sideways));
                        next.Add((cell, -sideways));
                        break;
                    default: next.Add((cell, direction)); break;
                }
            }
            rays = next;
            foreach (var ray in rays) heads.Add(ray.cell);
            // Compare the entire wavefront. A looping branch can coexist with a productive one.
            if (State == SignalState.Moving && (next.Count == 0 || !seen.Add(next) || seen.Count >= 256))
                State = SignalState.Lost;
        }
    }
}
