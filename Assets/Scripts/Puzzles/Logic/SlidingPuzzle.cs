namespace EntreDosMons.Puzzles
{
    // Piezas deslizantes: ordenar los números (1, 2, 3...) dejando el hueco abajo a la derecha.
    // Fácil 3x3 poco desordenado · Normal 3x3 · Difícil 4x4. Se desordena con movimientos válidos (siempre tiene solución).
    public class SlidingPuzzle : PuzzleBase
    {
        readonly int n;
        readonly int[] tiles;    // 0 = hueco
        int empty;

        public SlidingPuzzle(Difficulty difficulty, int seed) : base(difficulty, seed)
        {
            n = difficulty == Difficulty.Dificil ? 4 : 3;
            tiles = new int[n * n];
            for (int i = 0; i < tiles.Length - 1; i++) tiles[i] = i + 1;
            empty = tiles.Length - 1;
            int shuffle = difficulty == Difficulty.Facil ? 14 : difficulty == Difficulty.Normal ? 40 : 90;
            int last = -1;
            do
            {
                for (int s = 0; s < shuffle; s++)
                {
                    int[] options = Neighbours(empty);
                    int pick;
                    do pick = options[rng.Next(options.Length)]; while (pick == last || pick < 0);
                    last = empty;
                    Swap(pick);
                }
            } while (Ordered);
        }

        public override int Columns => n;
        public override int Rows => n;

        bool Ordered
        {
            get
            {
                for (int i = 0; i < tiles.Length - 1; i++) if (tiles[i] != i + 1) return false;
                return true;
            }
        }

        public int TileAt(int x, int y) => tiles[x + y * n];

        public override PuzzleCell Cell(int x, int y)
        {
            int t = tiles[x + y * n];
            if (t == 0) return new PuzzleCell { Hidden = true, Text = "", Tone = CellTone.Vacio };
            bool home = t == x + y * n + 1;
            return PuzzleCell.Of(t.ToString(), IsSolved ? CellTone.Correcto : home ? CellTone.Acento : CellTone.Apagado);
        }

        public override string Instructions => L.T("Pulsa una pieza que esté al lado del hueco para moverla. Ordena los números del 1 al ") + (n * n - 1) + ".";
        public override string Status => IsSolved ? L.T("¡Imagen completa!") : L.T("Movimientos: ") + Moves;

        public override void Press(int x, int y)
        {
            if (IsSolved || x < 0 || y < 0 || x >= n || y >= n) return;
            int c = x + y * n;
            int ex = empty % n, ey = empty / n;
            if (System.Math.Abs(ex - x) + System.Math.Abs(ey - y) != 1) return;
            Swap(c);
            Moves++;
            IsSolved = Ordered;
        }

        // Mueve la pieza de la casilla c al hueco.
        void Swap(int c)
        {
            tiles[empty] = tiles[c];
            tiles[c] = 0;
            empty = c;
        }

        int[] Neighbours(int c)
        {
            int x = c % n, y = c / n;
            var list = new System.Collections.Generic.List<int>();
            if (x > 0) list.Add(c - 1);
            if (x < n - 1) list.Add(c + 1);
            if (y > 0) list.Add(c - n);
            if (y < n - 1) list.Add(c + n);
            return list.ToArray();
        }

        public override string Hint()
        {
            for (int i = 0; i < tiles.Length - 1; i++)
                if (tiles[i] != i + 1)
                {
                    int row = i / n + 1, col = i % n + 1;
                    return L.T("Truco: coloca primero la fila de arriba. Ahora falta el ") + (i + 1) + L.T(" en la fila ") + row + L.T(", columna ") + col + ".";
                }
            return L.T("Ya casi está.");
        }
    }
}
