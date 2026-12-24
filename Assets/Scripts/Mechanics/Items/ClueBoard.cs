using System.Collections.Generic;
using UnityEngine;
using EntreDosMons.Puzzles;
using EntreDosMons.UI;

namespace EntreDosMons.Mechanics
{
    // Pista ('Q'): una pizarra, una nota o una pantalla en un mundo con la solución (o casi) del puzle
    // que está en el OTRO mundo. Lleva la misma letra de cable que su consola 'Z'. Quien la lee se la tiene
    // que contar al otro (por el walkie): por eso hay que jugar juntos.
    public class ClueBoard : WorldInteractable
    {
        static readonly List<ClueBoard> all = new List<ClueBoard>();

        public char Channel { get; private set; }
        public bool WasRead { get; private set; }
        public void Connect(char channel) => Channel = channel;

        public static ClueBoard ForChannel(char channel)
        {
            foreach (ClueBoard c in all) if (c.Channel == channel) return c;
            return null;
        }

        protected override string ActionText(PlayerCharacter who) => WasRead ? "Volver a leer la pista" : "Leer la pista";

        protected override void Use(PlayerCharacter who)
        {
            PuzzleConsole console = PuzzleConsole.ForChannel(Channel);
            string text = console != null ? console.Puzzle.ClueText : null;
            if (string.IsNullOrEmpty(text)) text = "La tinta está corrida... no se lee nada.";
            string title = console != null ? "Pista · " + console.Spot.Title : "Pista";
            text += "\n\n<size=12><color=#A8BDC7>Cuéntaselo a " + WorldRules.OtherName(who) + ": la consola está en su mundo.</color></size>";
            WasRead = true;
            GameAudio.Play("linterna", 0.6f);
            PuzzleWindow.OpenText(title, text);
        }

        protected override void OnEnable() { base.OnEnable(); all.Add(this); }
        protected override void OnDisable() { base.OnDisable(); all.Remove(this); }
    }
}
