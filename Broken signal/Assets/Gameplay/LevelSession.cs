using System;

namespace TornSignal
{
    public sealed class LevelSession
    {
        readonly string[] original;
        readonly string tools;
        readonly char[,] board = new char[SignalSimulation.Size, SignalSimulation.Size];
        readonly bool requireLens;
        public int Ports { get; private set; }
        public int Used { get; private set; }

        public LevelSession(string[] rows, string tools, bool requireLens = false)
        {
            int size = SignalSimulation.Size;
            if (rows == null || rows.Length != size || string.IsNullOrEmpty(tools))
                throw new ArgumentException("Нужны поле 8 × 8 и доступные символы.");
            foreach (char tool in tools)
                if ("/\\+()1!".IndexOf(tool) < 0) throw new ArgumentException("Неизвестный инструмент: " + tool);
            int sources = 0, receivers = 0;
            original = (string[])rows.Clone();
            this.tools = tools;
            this.requireLens = requireLens;
            for (int y = 0; y < size; y++)
            {
                if (rows[y] == null || rows[y].Length != size)
                    throw new ArgumentException("В каждой строке должно быть 8 клеток.");
                for (int x = 0; x < size; x++)
                {
                    char cell = rows[y][x];
                    if (".>oX#/\\+()1!".IndexOf(cell) < 0) throw new ArgumentException("Неизвестная клетка: " + cell);
                    if (cell == '>') sources++;
                    if (cell == 'o' || cell == 'X') receivers++;
                    if (cell == '1') Ports++;
                    board[x, y] = cell;
                }
            }
            if (sources != 1 || receivers == 0 || Ports > 2)
                throw new ArgumentException("На поле нужны один источник, хотя бы один приёмник и не больше двух портов.");
        }

        public char At(int x, int y) => board[x, y];
        public bool Editable(int x, int y) => original[y][x] == '.';

        public bool Place(int x, int y, char symbol)
        {
            if (!Editable(x, y) || (symbol != '.' && tools.IndexOf(symbol) < 0)) return false;
            char previous = board[x, y];
            if (previous == symbol || (symbol == '1' && Ports >= 2)) return false;
            if (previous == '1') Ports--;
            if (symbol == '1') Ports++;
            if (previous != '.') Used--;
            board[x, y] = symbol;
            if (symbol != '.') Used++;
            return true;
        }

        public SignalSimulation Launch() => new SignalSimulation((char[,])board.Clone(), requireLens);
    }
}
