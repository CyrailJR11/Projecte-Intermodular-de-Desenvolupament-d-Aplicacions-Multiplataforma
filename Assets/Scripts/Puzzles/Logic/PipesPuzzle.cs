using System.Collections.Generic;

namespace EntreDosMons.Puzzles
{
    // Tuberías: girar piezas (Intro / clic) hasta que el agua vaya de la entrada (izquierda) a la salida (derecha).
    // Fácil 4x4 · Normal 5x5 · Difícil 6x6. Se genera primero un camino y luego se giran las piezas al azar.
    public class PipesPuzzle : PuzzleBase, IEntryExit
    {
        public const int Up = 1, Right = 2, Down = 4, Left = 8;

        readonly int n;
        readonly int[] pipes;      // salidas de cada pieza tal como está ahora
        readonly int[] solution;   // cómo tiene que estar cada pieza del camino (0 = no es del camino)
        readonly bool[] flow;
        public int EntryRow { get; }
        public int ExitRow { get; }

        public PipesPuzzle(Difficulty difficulty, int seed) : base(difficulty, seed)
        {
            n = difficulty == Difficulty.Facil ? 4 : difficulty == Difficulty.Normal ? 5 : 6;
            pipes = new int[n * n];
            solution = new int[n * n];
            flow = new bool[n * n];
            EntryRow = rng.Next(n);
            ExitRow = rng.Next(n);

            List<int> path = FindPath();
            for (int k = 0; k < path.Count; k++)
            {
                int c = path[k];
                int mask = 0;
                mask |= k == 0 ? Left : DirTo(c, path[k - 1]);
                mask |= k == path.Count - 1 ? Right : DirTo(c, path[k + 1]);
                solution[c] = mask;
                pipes[c] = mask;
            }
            // El resto: piezas sueltas (rectas, codos y T) para despistar.
            int[] decoys = { Up | Down, Up | Right, Up | Right | Down, Left | Right };
            for (int i = 0; i < pipes.Length; i++)
                if (pipes[i] == 0) pipes[i] = decoys[rng.Next(decoys.Length)];
            // Se giran todas al azar (y se repite si por casualidad ya funciona).
            do
            {
                for (int i = 0; i < pipes.Length; i++)
                    for (int r = rng.Next(4); r > 0; r--) pipes[i] = Rotate(pipes[i]);
                UpdateFlow();
            } while (IsSolved);
        }

        public override int Columns => n;
        public override int Rows => n;

        public override PuzzleCell Cell(int x, int y)
        {
            int i = x + y * n;
            return new PuzzleCell { Pipes = pipes[i], Flow = flow[i], Tone = flow[i] ? CellTone.Correcto : CellTone.Apagado, Text = "" };
        }

        public override string Instructions =>
            L.T("Pulsa una pieza para girarla. Conecta la entrada (izquierda, fila ") + (EntryRow + 1) +
            L.T(") con la salida (derecha, fila ") + (ExitRow + 1) + ").";

        public override string Status => IsSolved ? L.T("¡El agua llega a la salida!") : L.T("Giros: ") + Moves;

        public override void Press(int x, int y)
        {
            if (IsSolved || x < 0 || y < 0 || x >= n || y >= n) return;
            pipes[x + y * n] = Rotate(pipes[x + y * n]);
            Moves++;
            UpdateFlow();
        }

        // Para los tests: deja las piezas del camino como en la solución.
        public void ApplySolution()
        {
            for (int i = 0; i < pipes.Length; i++) if (solution[i] != 0) pipes[i] = solution[i];
            UpdateFlow();
        }

        public static int Rotate(int mask)
        {
            int r = 0;
            if ((mask & Up) != 0) r |= Right;
            if ((mask & Right) != 0) r |= Down;
            if ((mask & Down) != 0) r |= Left;
            if ((mask & Left) != 0) r |= Up;
            return r;
        }

        void UpdateFlow()
        {
            for (int i = 0; i < flow.Length; i++) flow[i] = false;
            int start = EntryRow * n;
            IsSolved = false;
            if ((pipes[start] & Left) == 0) return;
            var queue = new Queue<int>();
            flow[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                int x = c % n, y = c / n;
                if (x == n - 1 && y == ExitRow && (pipes[c] & Right) != 0) IsSolved = true;
                TryFlow(c, x, y - 1, Up, Down, queue);
                TryFlow(c, x + 1, y, Right, Left, queue);
                TryFlow(c, x, y + 1, Down, Up, queue);
                TryFlow(c, x - 1, y, Left, Right, queue);
            }
        }

        void TryFlow(int from, int x, int y, int outDir, int inDir, Queue<int> queue)
        {
            if (x < 0 || y < 0 || x >= n || y >= n) return;
            int to = x + y * n;
            if (flow[to] || (pipes[from] & outDir) == 0 || (pipes[to] & inDir) == 0) return;
            flow[to] = true;
            queue.Enqueue(to);
        }

        int DirTo(int from, int to)
        {
            int fx = from % n, fy = from / n, tx = to % n, ty = to / n;
            if (tx > fx) return Right;
            if (tx < fx) return Left;
            return ty > fy ? Down : Up;
        }

        // Camino aleatorio sin cruzarse (búsqueda en profundidad con vuelta atrás) de la entrada a la salida.
        List<int> FindPath()
        {
            var path = new List<int>();
            var used = new bool[n * n];
            int minLength = n + n / 2;
            if (!Walk(EntryRow * n, used, path, minLength)) { path.Clear(); used = new bool[n * n]; Walk(EntryRow * n, used, path, 0); }
            return path;
        }

        bool Walk(int c, bool[] used, List<int> path, int minLength)
        {
            used[c] = true;
            path.Add(c);
            int x = c % n, y = c / n;
            if (x == n - 1 && y == ExitRow && path.Count >= minLength) return true;
            var options = new List<int>();
            if (y > 0) options.Add(c - n);
            if (y < n - 1) options.Add(c + n);
            if (x > 0) options.Add(c - 1);
            if (x < n - 1) options.Add(c + 1);
            for (int i = options.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = options[i]; options[i] = options[j]; options[j] = t; }
            foreach (int next in options)
                if (!used[next] && Walk(next, used, path, minLength)) return true;
            used[c] = false;
            path.RemoveAt(path.Count - 1);
            return false;
        }

        public override string Hint()
        {
            for (int i = 0; i < pipes.Length; i++)
                if (solution[i] != 0 && pipes[i] != solution[i])
                    return L.T("La pieza de la fila ") + (i / n + 1) + L.T(", columna ") + (i % n + 1) + L.T(" está mal girada.");
            return L.T("Fíjate en la salida de la derecha.");
        }
    }
}
