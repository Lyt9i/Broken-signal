using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TornSignal
{
    public enum SignalState { Moving, Received, Lost }

    public sealed class SignalSimulation
    {
        public const int Size = 8;
        const int StepLimit = 256;
        static readonly Vector2Int[] Directions =
        {
            new(1, 0), new(1, 1), new(0, 1), new(-1, 1),
            new(-1, 0), new(-1, -1), new(0, -1), new(1, -1)
        };

        readonly char[,] board;
        readonly bool requireLens;
        readonly int receivers;
        readonly List<Vector2Int> ports = new(2);
        // A cell's byte holds its receiver mask, lens hit count or mirror orientation.
        readonly byte[] cellStates = new byte[Size * Size];
        readonly HashSet<string> seen = new();
        readonly HashSet<int> heads = new();
        readonly List<(Vector2Int from, Vector2Int to)> segments = new();
        HashSet<int> rays = new();
        int received, steps;
        bool lensReady;

        public IReadOnlyList<(Vector2Int from, Vector2Int to)> Segments => segments;
        public int ReceivedCount => received;
        public SignalState State { get; private set; }

        internal SignalSimulation(char[,] snapshot, bool requireLens)
        {
            board = snapshot;
            this.requireLens = requireLens;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var cell = new Vector2Int(x, y);
                    switch (board[x, y])
                    {
                        case '>': rays.Add(CellId(cell) * 8); heads.Add(CellId(cell)); break;
                        case 'o':
                        case 'X': receivers++; break;
                        case '1': ports.Add(cell); break;
                    }
                }
        }

        static int CellId(Vector2Int cell) => cell.y * Size + cell.x;
        public bool IsHead(int x, int y) => heads.Contains(y * Size + x);
        public bool IsFlipped(int x, int y) => board[x, y] == '!' && cellStates[y * Size + x] != 0;

        public bool IsLit(int x, int y)
        {
            int state = cellStates[y * Size + x];
            return board[x, y] switch
            {
                'o' => state != 0,
                'X' => (state & (state - 1)) != 0,
                '(' => state == 2,
                _ => false
            };
        }

        public void Step()
        {
            if (State != SignalState.Moving) return;
            var next = new HashSet<int>();
            var toggles = new HashSet<int>();
            segments.Clear();
            heads.Clear();
            foreach (int ray in rays)
            {
                int fromId = ray / 8, direction = ray % 8;
                var from = new Vector2Int(fromId % Size, fromId / Size);
                var cell = from + Directions[direction];
                if (cell.x < 0 || cell.y < 0 || cell.x >= Size || cell.y >= Size) continue;
                segments.Add((from, cell));
                int id = CellId(cell);
                char symbol = board[cell.x, cell.y];
                if (symbol == '!')
                {
                    symbol = cellStates[id] == 0 ? '/' : '\\';
                    if (!toggles.Add(id)) toggles.Remove(id);
                }

                switch (symbol)
                {
                    case '#': break;
                    case 'o':
                    case 'X':
                        bool wasLit = IsLit(cell.x, cell.y);
                        cellStates[id] |= (byte)(1 << direction);
                        if (!wasLit && IsLit(cell.x, cell.y)) received++;
                        break;
                    case '(':
                        if (cellStates[id] == 2) break;
                        if (++cellStates[id] == 2)
                        {
                            lensReady = true;
                            next.Add(id * 8);
                        }
                        break;
                    case '1':
                        if (ports.Count == 2)
                        {
                            var exit = ports[0] == cell ? ports[1] : ports[0];
                            next.Add(CellId(exit) * 8 + direction);
                        }
                        break;
                    case '+':
                    case ')':
                        int offset = symbol == '+' ? 2 : 1;
                        next.Add(id * 8 + (direction + offset) % 8);
                        next.Add(id * 8 + (direction + 8 - offset) % 8);
                        break;
                    default:
                        int outgoing = symbol == '/' ? (14 - direction) % 8 :
                            symbol == '\\' ? (10 - direction) % 8 : direction;
                        next.Add(id * 8 + outgoing);
                        break;
                }
            }

            // All rays in this tick saw the same orientation.
            foreach (int id in toggles) cellStates[id] ^= 1;
            rays = next;
            foreach (int ray in rays) heads.Add(ray / 8);

            steps++;
            if (received == receivers && (!requireLens || lensReady))
                State = SignalState.Received;
            else if (rays.Count == 0 || steps >= StepLimit ||
                !seen.Add(Convert.ToBase64String(cellStates) + ":" + string.Join(",", rays.OrderBy(ray => ray))))
                State = SignalState.Lost;
        }
    }
}
