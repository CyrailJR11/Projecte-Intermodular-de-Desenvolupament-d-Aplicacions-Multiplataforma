using System.Collections.Generic;

namespace EntreDosMons.Puzzles
{
    // Paneles de luces: cada panel, al pulsarlo, cambia él y los de arriba, abajo, izquierda y derecha.
    // Hay que dejarlos TODOS encendidos para iluminar la galería. Fácil 3x3 · Normal 4x4 · Difícil 5x5.
    // Se genera "apagando" desde la solución, así siempre tiene solución.
    public class LightsPuzzle : PuzzleBase
    {
        readonly int n;
        readonly bool[] on;
        public readonly HashSet<int> Solution = new HashSet<int>();   // paneles que quedan por pulsar (una vez cada uno)

        public LightsPuzzle(Difficulty difficulty, int seed) : base(difficulty, seed)
        {
            n = difficulty == Difficulty.Facil ? 3 : difficulty == Difficulty.Normal ? 4 : 5;
            on = new bool[n * n];
            for (int i = 0; i < on.Length; i++) on[i] = true;
            int presses = difficulty == Difficulty.Facil ? 3 : difficulty == Difficulty.Normal ? 5 : 7;
            while (Solution.Count < presses) Solution.Add(rng.Next(n * n));
            foreach (int i in Solution) Toggle(i % n, i / n);
        }

        public override int Columns => n;
        public override int Rows => n;

        public bool IsOn(int x, int y) => on[x + y * n];

        public override PuzzleCell Cell(int x, int y) =>
            PuzzleCell.Of("", on[x + y * n] ? CellTone.Encendido : CellTone.Apagado);

        public override string Instructions =>
            L.T("Cada panel cambia él mismo y los de al lado (arriba, abajo, izquierda y derecha). Enciéndelos todos.");

        public override string Status
        {
            get { int c = 0; foreach (bool b in on) if (b) c++; return IsSolved ? L.T("¡La galería se ilumina!") : L.T("Encendidos: ") + c + L.T(" de ") + on.Length; }
        }

        public override void Press(int x, int y)
        {
            if (IsSolved || x < 0 || y < 0 || x >= n || y >= n) return;
            Toggle(x, y);
            int i = x + y * n;
            if (!Solution.Remove(i)) Solution.Add(i);
            Moves++;
            IsSolved = System.Array.TrueForAll(on, b => b);
        }

        void Toggle(int x, int y)
        {
            Flip(x, y); Flip(x + 1, y); Flip(x - 1, y); Flip(x, y + 1); Flip(x, y - 1);
        }

        void Flip(int x, int y)
        {
            if (x < 0 || y < 0 || x >= n || y >= n) return;
            on[x + y * n] = !on[x + y * n];
        }

        public override string Hint()
        {
            foreach (int i in Solution)
                return L.T("Prueba con el panel de la fila ") + (i / n + 1) + L.T(", columna ") + (i % n + 1) + ".";
            return L.T("Ya está.");
        }
    }
}
