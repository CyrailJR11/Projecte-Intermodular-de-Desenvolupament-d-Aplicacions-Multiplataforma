using System.Collections.Generic;

namespace EntreDosMons.Puzzles
{
    // Puzles con una entrada a la izquierda y una salida a la derecha (tuberías, espejos).
    // [POO · Interfaz + Polimorfismo] La ventana dibuja las flechas de entrada y salida de CUALQUIER puzle que
    // la cumpla, sin preguntar si es de tuberías o de espejos.
    public interface IEntryExit
    {
        int EntryRow { get; }
        int ExitRow { get; }
    }

    // Espejos y láser: Volt apunta la linterna por la izquierda y hay que girar los espejos ('/' y '\')
    // para que el rayo llegue al receptor de la derecha. Las rocas paran la luz.
    // Fácil 5x4 (2 giros del rayo) · Normal 6x5 (3) · Difícil 7x5 (4 giros y más espejos de despiste).
    // Primero se inventa un camino que funciona, se ponen sus espejos bien, se añaden espejos y rocas que
    // despistan y, al final, se giran algunos espejos del camino para que haya que pensarlo.
    public class MirrorsPuzzle : PuzzleBase, IEntryExit
    {
        public const int Up = 1, Right = 2, Down = 4, Left = 8;
        const char Empty = '.', Slash = '/', Back = '\\', Rock = '#';

        readonly int cols, rows;
        readonly char[] grid;
        readonly char[] solution;     // cómo deben estar los espejos del camino ('\0' si no es del camino)
        readonly int[] beam;          // por dónde pasa el láser ahora (bits como las tuberías)

        public int EntryRow { get; }
        public int ExitRow { get; }

        public MirrorsPuzzle(Difficulty difficulty, int seed) : base(difficulty, seed)
        {
            cols = difficulty == Difficulty.Facil ? 5 : difficulty == Difficulty.Normal ? 6 : 7;
            rows = difficulty == Difficulty.Facil ? 4 : 5;
            int turns = difficulty == Difficulty.Facil ? 2 : difficulty == Difficulty.Normal ? 3 : 4;
            int decoys = difficulty == Difficulty.Facil ? 2 : difficulty == Difficulty.Normal ? 4 : 7;
            int rocks = difficulty == Difficulty.Facil ? 1 : difficulty == Difficulty.Normal ? 2 : 3;

            grid = new char[cols * rows];
            solution = new char[cols * rows];
            beam = new int[cols * rows];
            for (int i = 0; i < grid.Length; i++) grid[i] = Empty;

            // 1) Camino: columnas donde el rayo sube o baja (siempre hacia la derecha) y filas por las que pasa.
            var turnCols = new List<int>();
            while (turnCols.Count < turns)
            {
                int c = rng.Next(cols);
                if (!turnCols.Contains(c)) turnCols.Add(c);
            }
            turnCols.Sort();
            int row = rng.Next(rows);
            EntryRow = row;
            var onPath = new bool[cols * rows];
            int x = 0;
            foreach (int c in turnCols)
            {
                for (; x <= c; x++) onPath[x + row * cols] = true;   // tramo horizontal
                int next;
                do next = rng.Next(rows); while (next == row);
                char m = next < row ? Slash : Back;                 // '/' sube, '\' baja
                Put(c, row, m);
                int step = next < row ? -1 : 1;
                for (int r = row; r != next; r += step) onPath[c + r * cols] = true;   // tramo vertical
                Put(c, next, m);
                onPath[c + next * cols] = true;
                row = next;
                x = c;
            }
            for (; x < cols; x++) onPath[x + row * cols] = true;
            ExitRow = row;

            // 2) Espejos y rocas que despistan (fuera del camino).
            var free = new List<int>();
            for (int i = 0; i < grid.Length; i++) if (!onPath[i]) free.Add(i);
            Shuffle(free);
            int k = 0;
            for (int d = 0; d < decoys && k < free.Count; d++, k++) grid[free[k]] = rng.Next(2) == 0 ? Slash : Back;
            for (int r = 0; r < rocks && k < free.Count; r++, k++) grid[free[k]] = Rock;

            // 3) Se giran espejos del camino al azar (y como mínimo uno, para que no esté resuelto al abrirlo).
            var pathMirrors = new List<int>();
            for (int i = 0; i < grid.Length; i++) if (solution[i] != '\0') pathMirrors.Add(i);
            do
            {
                foreach (int i in pathMirrors) grid[i] = rng.Next(2) == 0 ? solution[i] : Flip(solution[i]);
                int forced = pathMirrors[rng.Next(pathMirrors.Count)];
                grid[forced] = Flip(solution[forced]);
                Trace();
            } while (IsSolved);
        }

        void Put(int x, int y, char mirror)
        {
            grid[x + y * cols] = mirror;
            solution[x + y * cols] = mirror;
        }

        void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = list[i]; list[i] = list[j]; list[j] = t; }
        }

        static char Flip(char m) => m == Slash ? Back : Slash;

        public override int Columns => cols;
        public override int Rows => rows;

        public override PuzzleCell Cell(int x, int y)
        {
            int i = x + y * cols;
            char g = grid[i];
            var cell = new PuzzleCell { Pipes = beam[i], Flow = beam[i] != 0, Laser = true };
            if (g == Rock) { cell.Tone = CellTone.Acento; cell.Text = "#"; }
            else if (g == Slash || g == Back) { cell.Tone = CellTone.Boton; cell.Text = g.ToString(); }
            else cell.Tone = CellTone.Vacio;
            return cell;
        }

        public override string Instructions =>
            L.T("Pulsa un espejo para girarlo (/ o \\). Lleva el láser de la linterna de Volt (izquierda, fila ") + (EntryRow + 1) +
            L.T(") hasta el receptor (derecha, fila ") + (ExitRow + 1) + L.T("). Las rocas # paran la luz.");

        public override string Status => IsSolved ? L.T("¡La luz llega al receptor!") : L.T("Giros: ") + Moves;

        public override void Press(int x, int y)
        {
            if (IsSolved || x < 0 || y < 0 || x >= cols || y >= rows) return;
            int i = x + y * cols;
            if (grid[i] != Slash && grid[i] != Back) return;   // solo se giran los espejos
            grid[i] = Flip(grid[i]);
            Moves++;
            Trace();
        }

        // Para los tests: pone bien los espejos del camino.
        public void ApplySolution()
        {
            for (int i = 0; i < grid.Length; i++) if (solution[i] != '\0') grid[i] = solution[i];
            Trace();
        }

        // Sigue el rayo desde la linterna (izquierda) hasta que sale de la cuadrícula o choca con una roca.
        void Trace()
        {
            for (int i = 0; i < beam.Length; i++) beam[i] = 0;
            IsSolved = false;
            int x = 0, y = EntryRow, dir = Right;
            for (int steps = 0; steps < cols * rows * 4; steps++)
            {
                if (x < 0 || y < 0 || x >= cols || y >= rows)
                {
                    IsSolved = x >= cols && y == ExitRow;
                    return;
                }
                int i = x + y * cols;
                beam[i] |= Opposite(dir);              // por dónde entra
                char g = grid[i];
                if (g == Rock) return;
                if (g == Slash) dir = dir == Right ? Up : dir == Up ? Right : dir == Left ? Down : Left;
                else if (g == Back) dir = dir == Right ? Down : dir == Down ? Right : dir == Left ? Up : Left;
                beam[i] |= dir;                        // por dónde sale
                if (dir == Right) x++; else if (dir == Left) x--; else if (dir == Up) y--; else y++;
            }
        }

        static int Opposite(int d) => d == Up ? Down : d == Down ? Up : d == Left ? Right : Left;

        public override string Hint()
        {
            for (int i = 0; i < grid.Length; i++)
                if (solution[i] != '\0' && grid[i] != solution[i])
                    return L.T("El espejo de la fila ") + (i / cols + 1) + L.T(", columna ") + (i % cols + 1) + L.T(" está al revés.");
            return L.T("Sigue el rayo con el dedo desde la linterna.");
        }
    }
}
