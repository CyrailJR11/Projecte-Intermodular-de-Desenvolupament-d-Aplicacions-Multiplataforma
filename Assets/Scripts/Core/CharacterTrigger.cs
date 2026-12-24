using UnityEngine;

namespace EntreDosMons
{
    // [POO · Abstracción + Herencia] Base de todo lo que "pasa algo cuando un personaje lo toca":
    // hoguera, salida, cargador de Volt y pinchos. Aquí está lo común (ser trigger y encontrar al
    // personaje que ha entrado) y cada subclase solo dice QUÉ hace.
    // [POO · Polimorfismo] Unity llama a OnTriggerEnter2D de esta clase base, y esta llama al
    // OnCharacterEnter de la subclase que toque: Checkpoint guarda el punto, LevelExit avisa al nivel...
    [RequireComponent(typeof(Collider2D))]
    public abstract class CharacterTrigger : MonoBehaviour
    {
        protected virtual void Awake() => GetComponent<Collider2D>().isTrigger = true;

        void OnTriggerEnter2D(Collider2D other)
        {
            var who = other.GetComponentInParent<PlayerCharacter>();
            if (who != null) OnCharacterEnter(who);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            var who = other.GetComponentInParent<PlayerCharacter>();
            if (who != null) OnCharacterStay(who);
        }

        // Obligatorio: cada subclase decide qué pasa al entrar.
        protected abstract void OnCharacterEnter(PlayerCharacter who);

        // Opcional: por defecto no hace nada mientras el personaje sigue dentro.
        protected virtual void OnCharacterStay(PlayerCharacter who) { }
    }
}
