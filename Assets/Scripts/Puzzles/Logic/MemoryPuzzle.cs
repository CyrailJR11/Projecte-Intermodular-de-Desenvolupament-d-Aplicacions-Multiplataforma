using System.Collections.Generic;

namespace EntreDosMons.Puzzles
{
    // Memoria: la consola enciende sus luces en un orden y hay que repetirlo. Si fallas, lo enseña otra vez.
    // Fácil: 2x2 y 4 pasos · Normal: 3x3 y 5 pasos · Difícil: 3x3 y 7 pasos (más rápido).
    public class MemoryPuzzle : PuzzleBase
    {
        static readonly string[] Symbols = { "A", "B", "C", "D", "E", "F", "G", "H", "I" };

        readonly int n;
        public readonly List<int> Sequence = new List<int>();
        int typed;               // cuántos pasos lleva bien el jugador
        float timer;
        int showing = -1;        // paso que se está enseñando (-1 = turno del jugador)
        bool lit;
        int flash = -1;          // casilla que se ilumina un momento al pulsarla
        float flashTimer;
        string status = L.T("Mira bien...");
        readonly float onTime, offTime;

        public MemoryPuzzle(Difficulty difficulty, int seed) : base(difficulty, seed)
        {
            n = difficulty == Difficulty.Facil ? 2 : 3;
            int length = difficulty == Difficulty.Facil ? 4 : difficulty == Difficulty.Normal ? 5 : 7;
            onTime = difficulty == Difficulty.Dificil ? 0.45f : 0.65f;
            offTime = 0.25f;
            for (int i = 0; i < length; i++)
            {
                int c;
                do c = rng.Next(n * n); while (i > 0 && c == Sequence[i - 1]);   // nunca dos seguidas iguales
                Sequence.Add(c);
            }
            StartShow();
        }

        public override int Columns => n;
        public override int Rows => n;
        public override bool AcceptsInput => !IsSolved && showing < 0;
        public bool IsShowing => showing >= 0;

        void StartShow()
        {
            showing = 0;
            lit = false;
            timer = 0.6f;   // pequeña pausa antes de empezar
            typed = 0;
            status = L.T("Mira bien...");
        }

        public override void Tick(float seconds)
        {
            if (flashTimer > 0f) { flashTimer -= seconds; if (flashTimer <= 0f) flash = -1; }
            if (showing < 0) return;
            timer -= seconds;
            if (timer > 0f) return;
            if (!lit) { lit = true; timer = onTime; return; }
            lit = false;
            timer = offTime;
            showing++;
            if (showing >= Sequence.Count) { showing = -1; status = L.T("Tu turno: repite la secuencia."); }
        }

        public override PuzzleCell Cell(int x, int y)
        {
            int i = x + y * n;
            bool on = (showing >= 0 && lit && Sequence[showing] == i) || flash == i || IsSolved;
            return PuzzleCell.Of(Symbols[i], on ? CellTone.Encendido : CellTone.Apagado);
        }

        public override string Instructions => L.T("Fíjate en qué orden se encienden las luces y repítelo pulsándolas.");
        public override string Status => IsSolved ? L.T("¡Secuencia correcta!") : status + "  (" + typed + "/" + Sequence.Count + ")";

        public override void Press(int x, int y)
        {
            if (!AcceptsInput) return;
            int i = x + y * n;
            flash = i;
            flashTimer = 0.2f;
            Moves++;
            if (Sequence[typed] == i)
            {
                typed++;
                if (typed == Sequence.Count) IsSolved = true;
                return;
            }
            status = L.T("¡Fallo! Otra vez...");
            showing = 0;
            lit = false;
            timer = 0.8f;
            typed = 0;
        }

        public override string Hint()
        {
            StartShow();
            return L.T("La consola vuelve a enseñar la secuencia.");
        }
    }
}
