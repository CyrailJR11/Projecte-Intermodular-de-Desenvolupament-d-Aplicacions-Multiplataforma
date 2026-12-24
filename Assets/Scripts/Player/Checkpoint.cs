using UnityEngine;

namespace EntreDosMons
{
    // Punto de control (hoguera 'C'): el personaje que lo toque reaparecerá aquí si se cae.
    // [POO · Herencia] Lo de ser trigger y encontrar al personaje lo hace CharacterTrigger.
    public class Checkpoint : CharacterTrigger
    {
        protected override void OnCharacterEnter(PlayerCharacter who) => who.SetCheckpoint(transform.position);
    }
}
