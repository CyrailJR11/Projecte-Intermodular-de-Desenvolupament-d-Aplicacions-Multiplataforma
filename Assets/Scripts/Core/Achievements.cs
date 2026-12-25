using System;
using System.Collections.Generic;
using UnityEngine;
using EntreDosMons.Mechanics;

namespace EntreDosMons
{
    // Logros. Se ganan una vez por partida guardada y se ven en el menú principal (Logros).
    // Cuando se gana uno, sale un aviso arriba de la pantalla (GameHUD).
    //
    // [POO · Abstracción + Polimorfismo] Cada logro es un Achievement con su propia condición (un método
    // que recibe lo que acaba de pasar). La lista los recorre todos igual, sin saber cuál es cuál.
    public class Achievement
    {
        public readonly string Id;
        readonly string title, description;
        // Se traducen al leerlos (el texto en castellano es la clave de la tabla de idiomas).
        public string Title => L.T(title);
        public string Description => L.T(description);
        public readonly bool Secret;   // no se dice cómo conseguirlo hasta tenerlo
        readonly Func<GameEvent, bool> condition;

        public Achievement(string id, string title, string description, Func<GameEvent, bool> condition, bool secret = false)
        {
            Id = id; this.title = title; this.description = description; this.condition = condition; Secret = secret;
        }

        public bool IsMet(GameEvent e) => condition(e);
        public bool Unlocked => SaveSystem.Data.achievements.Contains(Id);
    }

    // Lo que acaba de pasar (para comprobar los logros).
    public class GameEvent
    {
        public LevelResult Level;            // se acaba de terminar un nivel
        public PuzzleKindEvent Puzzle;       // se acaba de resolver un puzle
        public bool PageFound;
        public bool GameFinished;
    }

    public class PuzzleKindEvent
    {
        public Levels.PuzzleKind Kind;
        public bool UsedHint;
    }

    public static class Achievements
    {
        public static event Action<Achievement> Unlocked;

        static SaveData D => SaveSystem.Data;

        public static readonly List<Achievement> All = new List<Achievement>
        {
            new Achievement("primer_paso", "Primer paso", "Termina el prólogo.",
                e => e.Level != null && e.Level.Level == 0),
            new Achievement("sin_pistas", "Sin pistas", "Termina un nivel con puzles sin pedir ninguna pista.",
                e => e.Level != null && e.Level.HintsUsed == 0 && HasPuzzles(e.Level.Level)),
            new Achievement("intacto", "Ni un rasguño", "Termina un nivel sin perder ninguna vida.",
                e => e.Level != null && e.Level.Deaths == 0),
            new Achievement("medalla_oro", "Medalla de oro", "Consigue una medalla de oro.",
                e => e.Level != null && e.Level.Medal == Medal.Oro),
            new Achievement("contrarreloj", "Contrarreloj", "Termina un nivel en menos de la mitad del tiempo objetivo.",
                e => e.Level != null && e.Level.Time <= e.Level.ParTime * 0.5f),
            new Achievement("diez_puzles", "Cabeza de inventor", "Resuelve 10 puzles.",
                e => D.puzzlesSolved >= 10),
            new Achievement("laser", "Rayo de luz", "Resuelve un puzle de espejos y láser.",
                e => e.Puzzle != null && e.Puzzle.Kind == Levels.PuzzleKind.Espejos),
            new Achievement("primera_pagina", "La letra de papá", "Encuentra una página del cuaderno.",
                e => D.pages.Count >= 1),
            new Achievement("todas_paginas", "Todas las páginas", "Encuentra las 10 páginas del cuaderno.",
                e => D.pages.Count >= NotebookPages.Total),
            new Achievement("todo_oro", "Todo de oro", "Consigue la medalla de oro en todos los niveles.",
                e => AllGold()),
            new Achievement("fin", "Entre dos mundos", "Termina el juego.",
                e => e.GameFinished),
            new Achievement("fin_dificil", "Sin miedo", "Termina el juego en Difícil.",
                e => e.GameFinished && GameSettings.Difficulty == Difficulty.Dificil, true),
        };

        public static int UnlockedCount
        {
            get { int n = 0; foreach (var a in All) if (a.Unlocked) n++; return n; }
        }

        public static void OnLevelFinished(LevelResult r) => Check(new GameEvent { Level = r });
        public static void OnPuzzleSolved(Levels.PuzzleKind kind) => Check(new GameEvent { Puzzle = new PuzzleKindEvent { Kind = kind } });
        public static void OnPageFound() => Check(new GameEvent { PageFound = true });
        public static void OnGameFinished() => Check(new GameEvent { GameFinished = true });

        static void Check(GameEvent e)
        {
            bool changed = false;
            foreach (Achievement a in All)
            {
                if (a.Unlocked || !a.IsMet(e)) continue;
                D.achievements.Add(a.Id);
                changed = true;
                Unlocked?.Invoke(a);
            }
            if (changed) SaveSystem.Save();
        }

        static bool HasPuzzles(int level) =>
            level >= 0 && level < Levels.LevelLibrary.Levels.Length && Levels.LevelLibrary.Levels[level].Puzzles.Length > 0;

        static bool AllGold()
        {
            for (int i = 0; i < Levels.LevelLibrary.Levels.Length; i++)
                if (SaveSystem.Record(i).medal != Medal.Oro) return false;
            return true;
        }
    }
}
