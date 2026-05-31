using System;
using System.Collections.Generic;

namespace Bosnia
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "Mineweeper";
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            while (true)
            {
                var (redove, koloni, mini) = ChooseDifficulty();
                var game = new Game(redove, koloni, mini);
                game.Run();

                Console.WriteLine("\nPlay again? (yes or no): ");
                if (Console.ReadLine()?.Trim().ToLower() != "yes")
                    break;
            }
        }

        static (int redove, int koloni, int mini) ChooseDifficulty()
        {
            Console.Clear();
            Console.WriteLine("Minesweeper\n");
            Console.WriteLine("Enter the number of the desired difficulty:");
            Console.WriteLine("1. Beginner    (9x9,   10 mines)");
            Console.WriteLine("2. Intermediate(16x16, 40 mines)");
            Console.WriteLine("3. Expert      (16x30, 99 mines)");
            Console.WriteLine("4. Custom");
            Console.Write("\nYour choice: ");

            var input = Console.ReadLine()?.Trim();
            return input switch
            {
                "1" => (9, 9, 10),
                "2" => (16, 16, 40),
                "3" => (16, 30, 99),
                "4" => GetCustomDifficulty(),
                _ => (9, 9, 10)
            };
        }

        static (int redove, int koloni, int mini) GetCustomDifficulty()
        {
            int redove = ReadInt("redove (5-30): ", 5, 30);
            int koloni = ReadInt("koloni (5-50): ", 5, 50);
            int maxmini = redove * koloni - 9;
            int mini = ReadInt($"mini (1-{maxmini}): ", 1, maxmini);
            return (redove, koloni, mini);
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int val) && val >= min && val <= max)
                    return val;
                Console.WriteLine($"Enter a number between {min} and {max}.");
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Cell
    // ─────────────────────────────────────────────────────────────
    class Cell
    {
        public bool IsMine { get; set; }
        public bool IsRevealed { get; set; }
        public bool IsFlagged { get; set; }
        public int Adjacentmini { get; set; }
    }

    // ─────────────────────────────────────────────────────────────
    //  Game
    // ─────────────────────────────────────────────────────────────
    class Game
    {
        private readonly int _redove;
        private readonly int _koloni;
        private readonly int _totalmini;
        private readonly Cell[,] _grid;

        private bool _firstMove = true;
        private bool _gameOver = false;
        private bool _won = false;

        private int _cursorRow = 0;
        private int _cursorCol = 0;

        private int _flagsPlaced = 0;
        private int _revealedCount = 0;
        private DateTime _startTime;

        public Game(int redove, int koloni, int mini)
        {
            _redove = redove;
            _koloni = koloni;
            _totalmini = mini;
            _grid = new Cell[redove, koloni];

            for (int r = 0; r < redove; r++)
                for (int c = 0; c < koloni; c++)
                    _grid[r, c] = new Cell();
        }

        // ── Main loop ────────────────────────────────────────────
        public void Run()
        {
            Console.Clear();
            DrawAll();

            while (!_gameOver && !_won)
            {
                var key = Console.ReadKey(intercept: true);
                HandleInput(key);
                DrawAll();
                CheckWin();
            }

            // Final screen
            DrawAll();
            if (_won)
            {;
                Console.WriteLine("\n You won! ");
            }
            else
            {
                Console.WriteLine("\n You hit a mine! ");
                RevealAllmini();
                DrawAll();
            }
            Console.ResetColor();
            Console.WriteLine($"Time: {ElapsedSeconds()}s  |  Flags used: {_flagsPlaced}/{_totalmini}");
            Console.WriteLine();
        }

        // ── Input ────────────────────────────────────────────────
        void HandleInput(ConsoleKeyInfo key)
        {
            switch (key.Key)
            {
                // Movement
                case ConsoleKey.UpArrow: Move(-1, 0); break;
                case ConsoleKey.DownArrow: Move(1, 0); break;
                case ConsoleKey.LeftArrow: Move(0, -1); break;
                case ConsoleKey.RightArrow: Move(0, 1); break;

                // Reveal — Enter or Space
                case ConsoleKey.Enter:
                case ConsoleKey.Spacebar:
                    Reveal(_cursorRow, _cursorCol);
                    break;

                // Flag — F
                case ConsoleKey.F:
                    ToggleFlag(_cursorRow, _cursorCol);
                    break;

                // Quit — Esc
                case ConsoleKey.Escape:
                    _gameOver = true;
                    break;
            }
        }

        void Move(int dr, int dc)
        {
            _cursorRow = Math.Clamp(_cursorRow + dr, 0, _redove - 1);
            _cursorCol = Math.Clamp(_cursorCol + dc, 0, _koloni - 1);
        }

        // ── Reveal ───────────────────────────────────────────────
        void Reveal(int row, int col)
        {
            var cell = _grid[row, col];
            if (cell.IsRevealed || cell.IsFlagged) return;

            if (_firstMove)
            {
                Placemini(row, col);
                ComputeAdjacent();
                _firstMove = false;
                _startTime = DateTime.Now;
            }

            FloodReveal(row, col);
        }

        void FloodReveal(int row, int col)
        {
            var stack = new Stack<(int, int)>();
            stack.Push((row, col));

            while (stack.Count > 0)
            {
                var (r, c) = stack.Pop();
                var cell = _grid[r, c];
                if (cell.IsRevealed || cell.IsFlagged) continue;

                cell.IsRevealed = true;
                _revealedCount++;

                if (cell.IsMine)
                {
                    _gameOver = true;
                    return;
                }

                if (cell.Adjacentmini == 0)
                    foreach (var (nr, nc) in Neighbours(r, c))
                        if (!_grid[nr, nc].IsRevealed && !_grid[nr, nc].IsFlagged)
                            stack.Push((nr, nc));
            }
        }

        // ── Flag ─────────────────────────────────────────────────
        void ToggleFlag(int row, int col)
        {
            var cell = _grid[row, col];
            if (cell.IsRevealed) return;

            if (cell.IsFlagged)
            {
                cell.IsFlagged = false;
                _flagsPlaced--;
            }
            else
            {
                cell.IsFlagged = true;
                _flagsPlaced++;
            }
        }

        // ── Win check ────────────────────────────────────────────
        void CheckWin()
        {
            int safeCells = _redove * _koloni - _totalmini;
            if (_revealedCount == safeCells)
                _won = true;
        }

        // ── Mine placement ───────────────────────────────────────
        void Placemini(int safeRow, int safeCol)
        {
            // Make a set of safe cells (3x3 around first click)
            var safe = new HashSet<(int, int)>();
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    int nr = safeRow + dr, nc = safeCol + dc;
                    if (nr >= 0 && nr < _redove && nc >= 0 && nc < _koloni)
                        safe.Add((nr, nc));
                }

            var rng = new Random();
            int placed = 0;
            while (placed < _totalmini)
            {
                int r = rng.Next(_redove);
                int c = rng.Next(_koloni);
                if (_grid[r, c].IsMine || safe.Contains((r, c))) continue;
                _grid[r, c].IsMine = true;
                placed++;
            }
        }

        void ComputeAdjacent()
        {
            for (int r = 0; r < _redove; r++)
                for (int c = 0; c < _koloni; c++)
                    if (!_grid[r, c].IsMine)
                        foreach (var (nr, nc) in Neighbours(r, c))
                            if (_grid[nr, nc].IsMine)
                                _grid[r, c].Adjacentmini++;
        }

        void RevealAllmini()
        {
            for (int r = 0; r < _redove; r++)
                for (int c = 0; c < _koloni; c++)
                    if (_grid[r, c].IsMine)
                        _grid[r, c].IsRevealed = true;
        }

        // ── Neighbours ───────────────────────────────────────────
        IEnumerable<(int, int)> Neighbours(int row, int col)
        {
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = row + dr, nc = col + dc;
                    if (nr >= 0 && nr < _redove && nc >= 0 && nc < _koloni)
                        yield return (nr, nc);
                }
        }

        // ─────────────────────────────────────────────────────────
        //  Rendering
        // ─────────────────────────────────────────────────────────
        void DrawAll()
        {
            Console.SetCursorPosition(0, 0);
            Console.ResetColor();

            DrawHeader();
            DrawGrid();
            DrawFooter();
        }

        void DrawHeader()
        {
            int remaining = _totalmini - _flagsPlaced;
            string elapsed = _firstMove ? "0" : ElapsedSeconds().ToString();

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"mini: {remaining,3}    Time: {elapsed,5}s");
            Console.ResetColor();
            Console.WriteLine();
        }

        void DrawGrid()
        {
            //  Kolumn number
            Console.Write("  ");
            for (int c = 0; c < _koloni; c++)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write((c % 10).ToString());
            }
            Console.WriteLine();
            Console.WriteLine();

            for (int r = 0; r < _redove; r++)
            {
                // Row number
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write($"{r,3} ");
                Console.ResetColor();

                for (int c = 0; c < _koloni; c++)
                {
                    bool isCursor = (r == _cursorRow && c == _cursorCol);
                    DrawCell(_grid[r, c], isCursor);
                }
                Console.ResetColor();
                Console.WriteLine();
            }
            Console.WriteLine();
        }

        void DrawCell(Cell cell, bool isCursor)
        {
            if (isCursor)
            {
                Console.BackgroundColor = ConsoleColor.White;
                Console.ForegroundColor = ConsoleColor.Black;
            }

            if (cell.IsRevealed)
            {
                if (cell.IsMine)
                {
                    if (!isCursor) Console.BackgroundColor = ConsoleColor.DarkRed;
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.Write("*");
                }
                else if (cell.Adjacentmini == 0)
                {
                    if (!isCursor) Console.ResetColor();
                    Console.Write("·");
                }
                else
                {
                    if (!isCursor)
                    {
                        Console.ResetColor();
                        Console.ForegroundColor = NumberColor(cell.Adjacentmini);
                    }
                    Console.Write(cell.Adjacentmini);
                }
            }
            else if (cell.IsFlagged)
            {
                if (!isCursor) Console.ForegroundColor = ConsoleColor.Red;
                Console.Write("F");
            }
            else
            {
                if (!isCursor)
                {
                    Console.ResetColor();
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                }
                Console.Write("#");
            }

            Console.ResetColor();
        }

        static ConsoleColor NumberColor(int n) => n switch
        {
            1 => ConsoleColor.Blue,
            2 => ConsoleColor.Green,
            3 => ConsoleColor.Red,
            4 => ConsoleColor.DarkBlue,
            5 => ConsoleColor.DarkRed,
            6 => ConsoleColor.Cyan,
            7 => ConsoleColor.Magenta,
            _ => ConsoleColor.White
        };

        void DrawFooter()
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("Arrows: Move   Enter/Space: Reveal");
            Console.WriteLine("F: Flag   Esc: Quit");
            Console.ResetColor();
        }

        int ElapsedSeconds() =>
            _firstMove ? 0 : (int)(DateTime.Now - _startTime).TotalSeconds;
    }
}