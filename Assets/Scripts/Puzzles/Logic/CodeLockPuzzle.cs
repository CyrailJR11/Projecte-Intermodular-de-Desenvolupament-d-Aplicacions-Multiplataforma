namespace EntreDosMons.Puzzles
{
    // Candado de ruedas. El código lo tiene el OTRO personaje (pista 'Q' en su mundo), escrito con una trampa
    // que hay que pensar según la dificultad:
    //   Fácil: tal cual · Normal: cada número está uno por encima · Difícil: con letras (A = 1 ... I = 9, J = 0).
    public class CodeLockPuzzle : PuzzleBase
    {
        public readonly int[] Code;
        readonly int[] wheels;
        string status = "";
        bool[] right;

        public CodeLockPuzzle(Difficulty difficulty, int seed) : base(difficulty, seed)
        {
            int n = difficulty == Difficulty.Facil ? 3 : difficulty == Difficulty.Normal ? 4 : 5;
            Code = new int[n];
            wheels = new int[n];
            right = new bool[n];
            for (int i = 0; i < n; i++) Code[i] = rng.Next(10);
            if (System.Array.TrueForAll(Code, d => d == 0)) Code[0] = 7;   // el 0-0-0 sería demasiado fácil
        }

        public override int Columns => Code.Length + 1;   // las ruedas + el botón PROBAR
        public override int Rows => 1;
        public override bool UsesDials => true;

        public override PuzzleCell Cell(int x, int y)
        {
            if (x == Code.Length) return PuzzleCell.Of(L.T("OK"), CellTone.Boton);
            CellTone tone = IsSolved || right[x] ? CellTone.Correcto : CellTone.Apagado;
            return PuzzleCell.Of(wheels[x].ToString(), tone);
        }

        public override string Instructions =>
            L.T("Arriba/abajo cambian el número. Pulsa OK para probar. El código lo tiene ") +
            L.T("el otro personaje: pídeselo por el walkie.");

        public override string Status => status;

        public override void Press(int x, int y)
        {
            if (IsSolved) return;
            if (x == Code.Length) { Try(); return; }
            Adjust(x, y, 1);
        }

        public override void Adjust(int x, int y, int delta)
        {
            if (IsSolved || x < 0 || x >= Code.Length) return;
            wheels[x] = Mod(wheels[x] + delta, 10);
            right[x] = false;
            status = "";
        }

        public void SetWheel(int i, int value) => wheels[i] = Mod(value, 10);

        void Try()
        {
            Moves++;
            int ok = 0;
            for (int i = 0; i < Code.Length; i++)
            {
                bool good = wheels[i] == Code[i];
                if (good) ok++;
                right[i] = good && Difficulty == Difficulty.Facil;
            }
            if (ok == Code.Length) { IsSolved = true; status = L.T("¡Clic! El candado se abre."); return; }
            if (Difficulty == Difficulty.Dificil) status = L.T("No se abre.");
            else status = ok == 1 ? L.T("No se abre. Hay 1 número en su sitio.") : L.T("No se abre. Hay ") + ok + L.T(" números en su sitio.");
        }

        public override string ClueText
        {
            get
            {
                var sb = new System.Text.StringBuilder();
                switch (Difficulty)
                {
                    case Difficulty.Facil:
                        sb.Append(L.T("Código del candado: "));
                        foreach (int d in Code) sb.Append(d).Append(' ');
                        break;
                    case Difficulty.Normal:
                        sb.Append(L.T("«Para que nadie lo adivine, cada número está uno por encima (el 9 pasa a 0)»: "));
                        foreach (int d in Code) sb.Append((d + 1) % 10).Append(' ');
                        break;
                    default:
                        sb.Append(L.T("«Cada letra es un número: A=1, B=2, C=3... I=9 y J=0»: "));
                        foreach (int d in Code) sb.Append(d == 0 ? 'J' : (char)('A' + d - 1)).Append(' ');
                        break;
                }
                return sb.ToString().TrimEnd();
            }
        }

        public override string Hint()
        {
            for (int i = 0; i < Code.Length; i++)
                if (wheels[i] != Code[i]) return L.T("La rueda ") + (i + 1) + L.T(" va en el ") + Code[i] + ".";
            return L.T("Ya está: pulsa OK.");
        }
    }
}
