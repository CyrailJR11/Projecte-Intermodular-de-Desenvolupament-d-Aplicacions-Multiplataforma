using System.Collections.Generic;
using NUnit.Framework;
using EntreDosMons.Levels;
using EntreDosMons.Levels.Validation;
using EntreDosMons.Puzzles;

namespace EntreDosMons.Tests
{
    // Pruebas de los puzles de las consolas (la lógica no usa Unity, se prueba muy rápido):
    // con cualquier semilla y en las tres dificultades, cada puzle empieza sin resolver y se puede resolver.
    public class PuzzleTests
    {
        static readonly Difficulty[] All = { Difficulty.Facil, Difficulty.Normal, Difficulty.Dificil };

        [Test]
        public void TodosLosPuzlesSePuedenResolver()
        {
            foreach (Difficulty d in All)
                for (int seed = 0; seed < 100; seed++)
                {
                    var c = new CodeLockPuzzle(d, seed);
                    Assert.IsFalse(c.IsSolved);
                    for (int i = 0; i < c.Code.Length; i++) c.SetWheel(i, c.Code[i]);
                    c.Press(c.Code.Length, 0);
                    Assert.IsTrue(c.IsSolved, $"Candado {d} {seed}");

                    var g = new GearsPuzzle(d, seed);
                    for (int k = 0; k < 50 && !g.IsSolved; k++) { int[] m = g.BestMove(); g.Adjust(m[0], 0, m[1]); }
                    Assert.IsTrue(g.IsSolved, $"Engranajes {d} {seed}");

                    var l = new LightsPuzzle(d, seed);
                    Assert.IsFalse(l.IsSolved);
                    foreach (int i in new List<int>(l.Solution)) l.Press(i % l.Columns, i / l.Columns);
                    Assert.IsTrue(l.IsSolved, $"Luces {d} {seed}");

                    var p = new PipesPuzzle(d, seed);
                    Assert.IsFalse(p.IsSolved);
                    p.ApplySolution();
                    Assert.IsTrue(p.IsSolved, $"Tuberías {d} {seed}");

                    var mirrors = new MirrorsPuzzle(d, seed);
                    Assert.IsFalse(mirrors.IsSolved, $"Espejos {d} {seed} (no puede empezar resuelto)");
                    mirrors.ApplySolution();
                    Assert.IsTrue(mirrors.IsSolved, $"Espejos {d} {seed}");

                    var mem = new MemoryPuzzle(d, seed);
                    for (int t = 0; t < 300 && mem.IsShowing; t++) mem.Tick(0.1f);
                    foreach (int i in mem.Sequence) mem.Press(i % mem.Columns, i / mem.Columns);
                    Assert.IsTrue(mem.IsSolved, $"Memoria {d} {seed}");

                    Assert.IsFalse(new SlidingPuzzle(d, seed).IsSolved, $"Deslizante {d} {seed}");
                    Assert.IsFalse(new RadioPuzzle(d, seed).IsSolved, $"Radio {d} {seed}");
                }
        }

        [Test]
        public void LaMismaSemillaDaElMismoPuzle()
        {
            // La pista del otro mundo y la consola crean el puzle por separado: tienen que coincidir.
            int seed = PuzzleFactory.SeedFor(12345, 4, 'c');
            var a = (CodeLockPuzzle)PuzzleFactory.Create(PuzzleKind.Candado, Difficulty.Normal, seed);
            var b = (CodeLockPuzzle)PuzzleFactory.Create(PuzzleKind.Candado, Difficulty.Normal, seed);
            CollectionAssert.AreEqual(a.Code, b.Code);
            Assert.AreEqual(a.ClueText, b.ClueText);
        }

        [Test]
        public void CadaTipoTieneVentanaEInstrucciones()
        {
            foreach (PuzzleKind kind in System.Enum.GetValues(typeof(PuzzleKind)))
                foreach (Difficulty d in All)
                {
                    PuzzleBase p = PuzzleFactory.Create(kind, d, 7);
                    Assert.IsNotNull(p, kind.ToString());
                    Assert.Greater(p.Columns * p.Rows, 0, kind.ToString());
                    Assert.IsFalse(string.IsNullOrEmpty(p.Instructions), kind.ToString());
                    Assert.IsFalse(string.IsNullOrEmpty(p.Hint()), kind.ToString());
                }
        }

        // Cada pista 'Q' de los mapas tiene su consola 'Z' (misma letra de cable) y ese puzle sabe dar pista.
        [Test]
        public void CadaPistaTieneSuConsola()
        {
            foreach (LevelDefinition level in LevelLibrary.Levels)
            {
                var model = new LevelModel(level);
                foreach (LevelModel.Helper clue in model.Clues)
                {
                    Assert.IsTrue(level.TryGetPuzzle(clue.Channel, out PuzzleSpot spot), $"{level.Name}: pista '{clue.Channel}' sin puzle");
                    Assert.IsNotNull(PuzzleFactory.Create(spot.Kind, Difficulty.Normal, 1).ClueText,
                        $"{level.Name}: el puzle {spot.Kind} no da pistas");
                }
            }
        }

        [Test]
        public void LaDificultadCambiaVidasYPistas()
        {
            Difficulty before = GameSettings.Difficulty;
            try
            {
                GameSettings.Difficulty = Difficulty.Facil;
                Assert.AreEqual(5, GameSettings.Lives);
                Assert.AreEqual(0f, GameSettings.HintDelay);
                GameSettings.Difficulty = Difficulty.Dificil;
                Assert.AreEqual(2, GameSettings.Lives);
                Assert.Less(GameSettings.HintDelay, 0f);   // en Difícil no hay pistas
            }
            finally { GameSettings.Difficulty = before; }
        }
    }
}
