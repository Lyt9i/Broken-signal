using System;

namespace TornSignal
{
    public sealed class LevelSession
    {
        readonly string[] original;
        readonly string tools;
        readonly char[,] board = new char[SignalSimulation.Size, SignalSimulation.Size];
        public int Used { get; private set; }

        public LevelSession(string[] rows, string tools)
        {
            int size = SignalSimulation.Size;
            if (rows == null || rows.Length != size || string.IsNullOrEmpty(tools))
                throw new ArgumentException("Нужны поле 8 × 8 и доступные символы.");
            foreach (char tool in tools)
                if ("/\\+".IndexOf(tool) < 0) throw new ArgumentException("Неизвестный инструмент: " + tool);
            int sources = 0, receivers = 0;
            original = (string[])rows.Clone();
            this.tools = tools;
            for (int y = 0; y < size; y++)
            {
                if (rows[y] == null || rows[y].Length != size)
                    throw new ArgumentException("В каждой строке должно быть 8 клеток.");
                for (int x = 0; x < size; x++)
                {
                    char cell = rows[y][x];
                    if (".>o#/\\+".IndexOf(cell) < 0) throw new ArgumentException("Неизвестная клетка: " + cell);
                    if (cell == '>') sources++;
                    if (cell == 'o') receivers++;
                    board[x, y] = cell;
                }
            }
            if (sources != 1 || receivers != 1)
                throw new ArgumentException("Для этого типа уровня нужны один источник и один приёмник.");
        }

        public char At(int x, int y) => board[x, y];
        public bool Editable(int x, int y) => original[y][x] == '.';

        public bool Place(int x, int y, char symbol)
        {
            if (!Editable(x, y) || (symbol != '.' && tools.IndexOf(symbol) < 0)) return false;
            if (board[x, y] == symbol) return false;
            if (board[x, y] != '.') Used--;
            board[x, y] = symbol;
            if (symbol != '.') Used++;
            return true;
        }

        public SignalSimulation Launch() => new SignalSimulation((char[,])board.Clone());
    }
}
