using System;

namespace EntreDosMons.Puzzles
{
    // ================================================================================================
    // Lógica de los puzles de las consolas 'Z' (la ventana que se abre en pantalla).
    // Aquí NO hay nada de Unity: solo C# normal. Así cada puzle se puede probar en los tests EditMode
    // y la ventana (PuzzleWindow) solo tiene que dibujar las casillas y pasarles las teclas.
    //
    // [POO · Herencia + Polimorfismo] PuzzleBase dice lo que tiene cualquier puzle (casillas, pulsar, pista...)
    // y cada clase hija (CodeLockPuzzle, PipesPuzzle...) decide cómo funciona.
    // ================================================================================================

    // Cómo se pinta una casilla.
    public enum CellTone { Vacio, Apagado, Encendido, Acento, Correcto, Error, Boton }

    public struct PuzzleCell
    {
        public string Text;        // número o letra que se ve en la casilla
        public CellTone Tone;      // color
        public int Pipes;          // tuberías: bits de las salidas (1 = arriba, 2 = derecha, 4 = abajo, 8 = izquierda)
        public bool Flow;          // tuberías: por esta pieza ya pasa el agua
        public bool Hidden;        // casilla vacía (hueco del puzle deslizante)
        public bool Laser;         // espejos: lo que se ve encendido es luz (se pinta dorado), no agua

        public static PuzzleCell Of(string text, CellTone tone) => new PuzzleCell { Text = text, Tone = tone };
    }

    public abstract class PuzzleBase
    {
        protected readonly Random rng;

        protected PuzzleBase(Difficulty difficulty, int seed)
        {
            Difficulty = difficulty;
            rng = new Random(seed);
        }

        public Difficulty Difficulty { get; }
        public bool IsSolved { get; protected set; }
        public int Moves { get; protected set; }

        // Tamaño de la cuadrícula de casillas.
        public abstract int Columns { get; }
        public abstract int Rows { get; }
        public abstract PuzzleCell Cell(int x, int y);

        // Texto que explica qué hay que hacer (se ve encima de las casillas).
        public abstract string Instructions { get; }
        // Una línea de estado debajo ("3 números en su sitio", "Señal: ###--").
        public virtual string Status => "";

        // true: arriba/abajo cambian el número de la casilla (candado, radio, engranajes).
        public virtual bool UsesDials => false;
        // false mientras la consola enseña algo (la secuencia del juego de memoria).
        public virtual bool AcceptsInput => !IsSolved;

        // Pulsar una casilla (Intro, E o clic).
        public virtual void Press(int x, int y) { }
        // Girar una rueda: +1 (arriba / clic) o -1 (abajo / clic derecho).
        public virtual void Adjust(int x, int y, int delta) { Press(x, y); }
        // Tiempo real (aunque el juego esté en pausa).
        public virtual void Tick(float seconds) { }

        // Lo que pone la pista 'Q' que está en el OTRO mundo (null si este puzle no usa pista).
        public virtual string ClueText => null;

        // Una ayuda (tecla H). Según la dificultad se puede usar antes, después o nunca.
        public abstract string Hint();

        protected static int Mod(int a, int m) => ((a % m) + m) % m;
    }

    // Fábrica: crea el puzle de cada tipo con la dificultad y la semilla (la misma semilla da el mismo puzle,
    // así la pista del otro mundo y la consola siempre coinciden).
    public static class PuzzleFactory
    {
        public static PuzzleBase Create(EntreDosMons.Levels.PuzzleKind kind, Difficulty difficulty, int seed)
        {
            switch (kind)
            {
                case EntreDosMons.Levels.PuzzleKind.Candado: return new CodeLockPuzzle(difficulty, seed);
                case EntreDosMons.Levels.PuzzleKind.Tuberias: return new PipesPuzzle(difficulty, seed);
                case EntreDosMons.Levels.PuzzleKind.Luces: return new LightsPuzzle(difficulty, seed);
                case EntreDosMons.Levels.PuzzleKind.Radio: return new RadioPuzzle(difficulty, seed);
                case EntreDosMons.Levels.PuzzleKind.Memoria: return new MemoryPuzzle(difficulty, seed);
                case EntreDosMons.Levels.PuzzleKind.Deslizante: return new SlidingPuzzle(difficulty, seed);
                case EntreDosMons.Levels.PuzzleKind.Espejos: return new MirrorsPuzzle(difficulty, seed);
                default: return new GearsPuzzle(difficulty, seed);
            }
        }

        // Semilla de un puzle: depende de la partida, del nivel y de la letra de la consola.
        public static int SeedFor(int gameSeed, int level, char channel) => unchecked(gameSeed * 7919 + level * 131 + channel * 17);

        public static string KindName(EntreDosMons.Levels.PuzzleKind kind)
        {
            switch (kind)
            {
                case EntreDosMons.Levels.PuzzleKind.Candado: return L.T("Candado");
                case EntreDosMons.Levels.PuzzleKind.Tuberias: return L.T("Tuberías");
                case EntreDosMons.Levels.PuzzleKind.Luces: return L.T("Luces");
                case EntreDosMons.Levels.PuzzleKind.Radio: return L.T("Radio");
                case EntreDosMons.Levels.PuzzleKind.Memoria: return L.T("Memoria");
                case EntreDosMons.Levels.PuzzleKind.Deslizante: return L.T("Piezas deslizantes");
                case EntreDosMons.Levels.PuzzleKind.Espejos: return L.T("Espejos y láser");
                default: return L.T("Engranajes");
            }
        }
    }
}
