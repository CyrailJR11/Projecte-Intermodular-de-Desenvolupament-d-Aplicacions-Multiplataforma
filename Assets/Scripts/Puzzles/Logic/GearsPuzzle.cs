using System.Collections.Generic;

namespace EntreDosMons.Puzzles
{
    // Engranajes: una fila de engranajes que se tocan. Al girar uno, sus vecinos giran al revés (como en la
    // realidad). Cada engranaje tiene una marca en una de 6 posiciones (1-6) y hay que dejarlas como en el
    // PLANO, que está en el otro mundo. Fácil: 3 engranajes · Normal: 4 · Difícil: 5.
    public class GearsPuzzle : PuzzleBase
    {
        public const int Positions = 6;
        public readonly int[] Target;
        readonly int[] marks;

        public GearsPuzzle(Difficulty difficulty, int seed) : base(difficulty, seed)
        {
            int n = difficulty == Difficulty.Facil ? 3 : difficulty == Difficulty.Normal ? 4 : 5;
            Target = new int[n];
            marks = new int[n];
            for (int i = 0; i < n; i++) Target[i] = rng.Next(Positions);
            System.Array.Copy(Target, marks, n);
            // Se desordena girando engranajes desde la solución: así siempre tiene solución.
            int turns = difficulty == Difficulty.Facil ? 3 : difficulty == Difficulty.Normal ? 5 : 7;
            do
            {
                for (int t = 0; t < turns; t++) Turn(rng.Next(n), rng.Next(2) == 0 ? 1 : -1, false);
            } while (Aligned == n);
        }

        public override int Columns => Target.Length;
        public override int Rows => 1;
        public override bool UsesDials => true;

        public int Aligned
        {
            get { int ok = 0; for (int i = 0; i < Target.Length; i++) if (marks[i] == Target[i]) ok++; return ok; }
        }

        public int MarkOf(int i) => marks[i];

        public override PuzzleCell Cell(int x, int y)
        {
            CellTone tone = IsSolved ? CellTone.Correcto : (x % 2 == 0 ? CellTone.Apagado : CellTone.Acento);
            return PuzzleCell.Of((marks[x] + 1).ToString(), tone);
        }

        public override string Instructions =>
            L.T("Arriba/abajo giran un engranaje... y los de al lado giran al revés. ") +
            L.T("Deja las marcas como en el plano del otro personaje.");

        public override string Status => IsSolved ? L.T("¡El mecanismo encaja!") :
            Difficulty == Difficulty.Dificil ? "" : L.T("Marcas como en el plano: ") + Aligned + L.T(" de ") + Target.Length;

        public override void Adjust(int x, int y, int delta)
        {
            if (IsSolved || x < 0 || x >= marks.Length) return;
            Turn(x, delta, true);
        }

        public override void Press(int x, int y) => Adjust(x, y, 1);

        void Turn(int i, int delta, bool byPlayer)
        {
            marks[i] = Mod(marks[i] + delta, Positions);
            if (i > 0) marks[i - 1] = Mod(marks[i - 1] - delta, Positions);
            if (i < marks.Length - 1) marks[i + 1] = Mod(marks[i + 1] - delta, Positions);
            if (!byPlayer) return;
            Moves++;
            if (Aligned == marks.Length) IsSolved = true;
        }

        public override string ClueText
        {
            get
            {
                var sb = new System.Text.StringBuilder(L.T("Plano del mecanismo (marca de cada engranaje, de izquierda a derecha): "));
                foreach (int t in Target) sb.Append(t + 1).Append(' ');
                return sb.ToString().TrimEnd();
            }
        }

        // Busca el giro que lleva antes a la solución (búsqueda en anchura: 6^5 = 7.776 estados como mucho).
        public int[] BestMove()
        {
            int n = marks.Length;
            int start = Encode(marks), goal = Encode(Target);
            if (start == goal) return null;
            var first = new Dictionary<int, int>();   // estado → primer movimiento (gear * 2 + (delta > 0 ? 1 : 0))
            var queue = new Queue<int>();
            first[start] = -1;
            queue.Enqueue(start);
            var tmp = new int[n];
            while (queue.Count > 0)
            {
                int s = queue.Dequeue();
                for (int g = 0; g < n; g++)
                    for (int d = -1; d <= 1; d += 2)
                    {
                        Decode(s, tmp);
                        tmp[g] = Mod(tmp[g] + d, Positions);
                        if (g > 0) tmp[g - 1] = Mod(tmp[g - 1] - d, Positions);
                        if (g < n - 1) tmp[g + 1] = Mod(tmp[g + 1] - d, Positions);
                        int next = Encode(tmp);
                        if (first.ContainsKey(next)) continue;
                        int move = first[s] >= 0 ? first[s] : g * 2 + (d > 0 ? 1 : 0);
                        if (next == goal) return new[] { move / 2, move % 2 == 1 ? 1 : -1 };
                        first[next] = move;
                        queue.Enqueue(next);
                    }
            }
            return null;
        }

        static int Encode(int[] v) { int s = 0; foreach (int x in v) s = s * Positions + x; return s; }
        static void Decode(int s, int[] v) { for (int i = v.Length - 1; i >= 0; i--) { v[i] = s % Positions; s /= Positions; } }

        public override string Hint()
        {
            int[] m = BestMove();
            if (m == null) return L.T("Ya está como en el plano.");
            return L.T("Gira el engranaje ") + (m[0] + 1) + (m[1] > 0 ? L.T(" hacia arriba.") : L.T(" hacia abajo."));
        }
    }
}
