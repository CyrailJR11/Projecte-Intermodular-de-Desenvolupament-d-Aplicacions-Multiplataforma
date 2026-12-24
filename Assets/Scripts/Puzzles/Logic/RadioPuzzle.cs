namespace EntreDosMons.Puzzles
{
    // Radio de la estación: girar los diales hasta la frecuencia de la pista del otro mundo.
    //   Fácil: 3 diales y medidor de señal · Normal: 4 diales, la frecuencia está apuntada al revés y hay medidor
    //   Difícil: 4 diales, la frecuencia está escrita con palabras y no hay medidor.
    public class RadioPuzzle : PuzzleBase
    {
        public readonly int[] Target;
        readonly int[] dials;
        static readonly string[] Words = { "cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve" };

        public RadioPuzzle(Difficulty difficulty, int seed) : base(difficulty, seed)
        {
            int n = difficulty == Difficulty.Facil ? 3 : 4;
            Target = new int[n];
            dials = new int[n];
            Target[0] = n == 3 ? 8 + rng.Next(2) : 1;          // 80-99 MHz o 100-109 MHz, como una radio de verdad
            for (int i = 1; i < n; i++) Target[i] = rng.Next(10);
            if (n == 4) Target[1] = 0;
            for (int i = 0; i < n; i++) dials[i] = Mod(Target[i] + 1 + rng.Next(8), 10);
        }

        public override int Columns => Target.Length;
        public override int Rows => 1;
        public override bool UsesDials => true;

        int Matching
        {
            get { int ok = 0; for (int i = 0; i < Target.Length; i++) if (dials[i] == Target[i]) ok++; return ok; }
        }

        public override PuzzleCell Cell(int x, int y) =>
            PuzzleCell.Of(dials[x] + (x == Target.Length - 2 ? "." : ""), IsSolved ? CellTone.Correcto : CellTone.Apagado);

        public override string Instructions =>
            L.T("Arriba/abajo giran cada dial. Sintoniza la frecuencia que encuentre el otro personaje.");

        public override string Status
        {
            get
            {
                string freq = L.T("Frecuencia: ") + Format(dials) + L.T(" MHz");
                if (IsSolved) return freq + L.T("   ¡Señal limpia!");
                if (Difficulty == Difficulty.Dificil) return freq + L.T("   (solo ruido)");
                string bars = new string('#', Matching) + new string('-', Target.Length - Matching);
                return freq + L.T("   Señal: ") + bars;
            }
        }

        public override void Adjust(int x, int y, int delta)
        {
            if (IsSolved || x < 0 || x >= dials.Length) return;
            dials[x] = Mod(dials[x] + delta, 10);
            Moves++;
            if (Matching == Target.Length) IsSolved = true;
        }

        public override void Press(int x, int y) => Adjust(x, y, 1);

        static string Format(int[] d)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < d.Length; i++)
            {
                if (i == d.Length - 1) sb.Append('.');
                sb.Append(d[i]);
            }
            return sb.ToString();
        }

        public override string ClueText
        {
            get
            {
                switch (Difficulty)
                {
                    case Difficulty.Facil: return L.T("Frecuencia de la estación: ") + Format(Target) + L.T(" MHz");
                    case Difficulty.Normal:
                    {
                        string f = Format(Target);
                        char[] r = f.ToCharArray();
                        System.Array.Reverse(r);
                        return L.T("Papá la apuntó al revés, como en un espejo: ") + new string(r);
                    }
                    default:
                    {
                        var sb = new System.Text.StringBuilder(L.T("Frecuencia: "));
                        for (int i = 0; i < Target.Length; i++)
                        {
                            if (i == Target.Length - 1) sb.Append(L.T("coma "));
                            sb.Append(Words[Target[i]]).Append(i < Target.Length - 1 ? " " : "");
                        }
                        return sb.ToString();
                    }
                }
            }
        }

        public override string Hint()
        {
            for (int i = 0; i < Target.Length; i++)
                if (dials[i] != Target[i]) return L.T("El dial ") + (i + 1) + L.T(" va en el ") + Target[i] + ".";
            return L.T("Ya está sintonizada.");
        }
    }
}
