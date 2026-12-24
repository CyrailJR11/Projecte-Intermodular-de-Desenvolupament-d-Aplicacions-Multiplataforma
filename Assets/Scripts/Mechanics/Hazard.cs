using UnityEngine;

namespace EntreDosMons.Mechanics
{
    // Pinchos ('^' en el mapa): quien los toque pierde una vida y vuelve al último punto de control.
    // [POO · Herencia] Hereda de CharacterTrigger (entrar y seguir dentro hacen daño).
    // [POO · Interfaz] No pregunta "¿es Nil o Volt?": daña a cualquier personaje que sea IDamageable.
    public class Hazard : CharacterTrigger
    {
        [SerializeField] DamageType type = DamageType.Pinchos;

        protected override void OnCharacterEnter(PlayerCharacter who) => Hit(who);
        protected override void OnCharacterStay(PlayerCharacter who) => Hit(who);

        void Hit(PlayerCharacter who) => who.GetComponent<IDamageable>()?.Damage(type);
    }
}
