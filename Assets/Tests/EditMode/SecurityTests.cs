using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using EntreDosMons.Levels;
using EntreDosMons.Levels.Validation;

namespace EntreDosMons.Tests
{
    // Pruebas de seguridad y robustez: una partida guardada editada a mano (o dañada) no puede romper el juego,
    // y todos los mapas solo usan símbolos que el juego conoce.
    public class SecurityTests
    {
        [Test]
        public void PartidaManipuladaSeCorrige()
        {
            int last = LevelLibrary.Levels.Length - 1;
            var d = new SaveData
            {
                hasGame = true, seed = 0, currentLevel = 999, unlockedLevel = -5,
                deaths = -3, puzzlesSolved = -1, timesFinished = -2, playSeconds = float.NaN,
                pages = new List<string> { "p02", "", null },
                achievements = new List<string> { null, "primer_nivel" },
                records = new List<LevelRecord> { null, new LevelRecord { level = 500 }, new LevelRecord { level = 1, medal = (Medal)77 } },
            };
            SaveSystem.Sanitize(d);
            Assert.AreEqual(last, d.currentLevel);
            Assert.AreEqual(last, d.unlockedLevel);
            Assert.AreEqual(0, d.deaths);
            Assert.AreEqual(0, d.puzzlesSolved);
            Assert.AreEqual(0, d.timesFinished);
            Assert.AreEqual(0f, d.playSeconds);
            Assert.AreNotEqual(0, d.seed);
            CollectionAssert.AreEqual(new[] { "p02" }, d.pages);
            CollectionAssert.AreEqual(new[] { "primer_nivel" }, d.achievements);
            Assert.AreEqual(1, d.records.Count);
            Assert.AreEqual(Medal.Ninguna, d.records[0].medal);
        }

        [Test]
        public void PartidaDañadaNoRompeLaCarga()
        {
            var d = JsonUtility.FromJson<SaveData>("{\"currentLevel\":-40,\"unlockedLevel\":2}");
            SaveSystem.Sanitize(d);
            Assert.AreEqual(0, d.currentLevel);
            Assert.AreEqual(2, d.unlockedLevel);
        }

        [Test]
        public void LosMapasSoloUsanSimbolosConocidos()
        {
            foreach (LevelDefinition level in LevelLibrary.Levels)
            {
                var report = LevelValidator.Validate(level, false);
                foreach (string e in report.Errors)
                    StringAssert.DoesNotContain("desconocido", e, level.Name + ": " + e);
            }
        }
    }
}
