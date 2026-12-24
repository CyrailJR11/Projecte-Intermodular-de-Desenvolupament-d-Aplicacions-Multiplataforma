using UnityEngine;

namespace EntreDosMons.Levels
{
    // Salida del nivel ('E' en el mapa). Cada mundo tiene la suya: Nil sale por la del bosque y Volt por la de la cueva.
    // El nivel solo se acaba cuando han llegado LOS DOS (se avanza juntos o no se avanza).
    // [POO · Herencia] Hereda de CharacterTrigger y solo dice qué pasa al llegar.
    public class LevelExit : CharacterTrigger
    {
        LevelBuilder builder;

        public void Init(LevelBuilder owner) => builder = owner;

        protected override void OnCharacterEnter(PlayerCharacter who)
        {
            if (builder != null) builder.ReportArrived(who);
        }
    }
}
