using System.Collections.Generic;
using UnityEngine;
using EntreDosMons.Levels;
using EntreDosMons.Puzzles;
using EntreDosMons.UI;

namespace EntreDosMons.Mechanics
{
    // Consola de puzle ('Z'): al usarla se abre una ventana en pantalla con un puzle (candado, tuberías, luces,
    // radio, memoria, deslizante o engranajes). Al resolverlo, su canal se enciende para siempre.
    // El puzle se crea con la semilla de la partida: cada partida tiene códigos distintos, pero la pista ('Q')
    // del otro mundo siempre coincide con su consola. Si sales sin terminar, el puzle se queda como estaba.
    public class PuzzleConsole : SignalSource, IInteractable
    {
        static readonly List<PuzzleConsole> all = new List<PuzzleConsole>();

        SpriteRenderer sprite;
        PuzzleSpot spot;
        int levelIndex;
        PuzzleBase puzzle;

        public Vector3 Position => transform.position;
        public PuzzleSpot Spot => spot;
        public PuzzleBase Puzzle => puzzle ?? (puzzle = PuzzleFactory.Create(spot.Kind, GameSettings.Difficulty,
            PuzzleFactory.SeedFor(SaveSystem.Data.seed, levelIndex, Channel)));

        public void Setup(PuzzleSpot puzzleSpot, int level)
        {
            spot = puzzleSpot;
            levelIndex = level;
            puzzle = null;
        }

        public static PuzzleConsole ForChannel(char channel)
        {
            foreach (PuzzleConsole c in all) if (c.Channel == channel) return c;
            return null;
        }

        void Awake()
        {
            sprite = GetComponentInChildren<SpriteRenderer>();
            OnActiveChanged(false);
        }

        public bool CanBeUsedBy(PlayerCharacter who) => !IsActive && WorldRules.InHomeWorld(who, Position);

        public string GetPrompt(PlayerCharacter who)
        {
            if (IsActive) return spot.Title + L.T(": resuelto");
            if (!WorldRules.InHomeWorld(who, Position)) return L.T("Esta consola está en el mundo de ") + WorldRules.OtherName(who);
            return L.T("E · ") + spot.Title;
        }

        public void Interact(PlayerCharacter who)
        {
            if (!CanBeUsedBy(who) || WorldRules.JustClosedWindow) return;
            string story = spot.Story;
            if (Puzzle.ClueText != null && ClueBoard.ForChannel(Channel) != null)
                story += (story.Length > 0 ? " " : "") + L.T("La pista la tiene ") + WorldRules.OtherName(who) + ".";
            PuzzleWindow.OpenPuzzle(spot.Title, story, Puzzle, Solved);
        }

        void Solved()
        {
            if (IsActive) return;
            SaveSystem.Data.puzzlesSolved++;
            SaveSystem.Save();
            Achievements.OnPuzzleSolved(spot.Kind);
            GameHUD.Say(L.T("¡Resuelto! ") + spot.Title + L.T(" ya funciona."), 3f);
            SetActive(true);
        }

        protected override void OnActiveChanged(bool on)
        {
            if (sprite != null) sprite.color = on ? Color.white : new Color(0.8f, 0.8f, 0.8f, 1f);
            var light = GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
            if (light != null) light.color = on ? UIKit.Green : UIKit.Orange;
        }

        void OnEnable() { WorldMap.Register(this); all.Add(this); }
        void OnDisable() { WorldMap.Unregister(this); all.Remove(this); }
    }
}
