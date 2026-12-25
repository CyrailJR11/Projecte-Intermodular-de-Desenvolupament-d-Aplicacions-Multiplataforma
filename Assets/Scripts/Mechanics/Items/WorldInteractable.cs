using UnityEngine;
using EntreDosMons.Puzzles;

namespace EntreDosMons.Mechanics
{
    // Reglas comunes de los objetos nuevos (objetos del suelo, tubos, pistas, consolas, páginas):
    //   · Cada personaje solo usa lo que hay en SU mundo (Nil el bosque, Volt la estación).
    //   · No se pueden usar en el mismo fotograma en que se ha cerrado una ventana (si no, la E que cierra
    //     la ventana la volvería a abrir).
    public static class WorldRules
    {
        public static bool InHomeWorld(PlayerCharacter who, Vector3 position)
        {
            if (who == null) return false;
            if (!WorldMap.HasTwoWorlds) return true;
            return WorldMap.WorldAt(position.y) == who.HomeWorld;
        }

        public static bool JustClosedWindow => Time.frameCount == PuzzleWindow.ClosedFrame || PuzzleWindow.IsOpen;

        public static string OtherName(PlayerCharacter who) => who != null && who.HomeWorld == World.Cueva ? "Nil" : "Volt";
    }

    // [POO · Herencia] Base de los objetos que se usan con E pero NO encienden un canal.
    public abstract class WorldInteractable : MonoBehaviour, IInteractable
    {
        public Vector3 Position => transform.position;

        public virtual bool CanBeUsedBy(PlayerCharacter who) => WorldRules.InHomeWorld(who, Position);

        public string GetPrompt(PlayerCharacter who) =>
            CanBeUsedBy(who) ? L.T("E · ") + ActionText(who) : DeniedText(who);

        public void Interact(PlayerCharacter who)
        {
            if (!CanBeUsedBy(who) || WorldRules.JustClosedWindow) return;
            Use(who);
        }

        protected abstract string ActionText(PlayerCharacter who);
        protected virtual string DeniedText(PlayerCharacter who) => L.T("Esto está en el mundo de ") + WorldRules.OtherName(who);
        protected abstract void Use(PlayerCharacter who);

        protected virtual void OnEnable() => WorldMap.Register(this);
        protected virtual void OnDisable() => WorldMap.Unregister(this);
    }
}
