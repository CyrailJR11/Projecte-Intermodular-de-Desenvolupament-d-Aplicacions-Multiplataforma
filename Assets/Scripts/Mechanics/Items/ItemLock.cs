using UnityEngine;
using EntreDosMons.Levels;
using EntreDosMons.UI;

namespace EntreDosMons.Mechanics
{
    // Cerradura vieja ('Y', se abre con una llave) o cuadro eléctrico ('U', con un fusible). Puede estar en cualquiera de los dos mundos.
    // Al usar el objeto se gasta y el canal se queda encendido para siempre.
    public class ItemLock : SignalSource, IInteractable
    {
        [SerializeField] char kind = 'Y';
        SpriteRenderer sprite;

        public char Kind => kind;
        public void SetKind(char k) => kind = k;
        char Needed => LevelLegend.ItemFor(kind);
        bool IsKeyLock => kind == LevelLegend.KeyLock;

        public Vector3 Position => transform.position;

        void Awake()
        {
            sprite = GetComponentInChildren<SpriteRenderer>();
            OnActiveChanged(false);
        }

        public bool CanBeUsedBy(PlayerCharacter who) =>
            !IsActive && WorldRules.InHomeWorld(who, Position) && CharacterInventory.For(who).Has(Needed);

        public string GetPrompt(PlayerCharacter who)
        {
            if (IsActive) return IsKeyLock ? L.T("Cerradura abierta") : L.T("Cuadro eléctrico encendido");
            if (!WorldRules.InHomeWorld(who, Position)) return L.T("Esto está en el mundo de ") + WorldRules.OtherName(who);
            if (!CharacterInventory.For(who).Has(Needed))
                return IsKeyLock ? L.T("Cerrada. Hace falta una llave oxidada") : L.T("Sin corriente. Falta un fusible");
            return IsKeyLock ? L.T("E · Abrir con la llave") : L.T("E · Poner el fusible");
        }

        public void Interact(PlayerCharacter who)
        {
            if (!CanBeUsedBy(who) || WorldRules.JustClosedWindow) return;
            CharacterInventory.For(who).Remove(Needed);
            GameHUD.Say(IsKeyLock ? L.T("La llave gira con un chirrido... ¡clac!") : L.T("El cuadro vuelve a zumbar."), 2.5f);
            SetActive(true);
        }

        protected override void OnActiveChanged(bool on)
        {
            if (Application.isPlaying && Time.timeSinceLevelLoad > 0.1f) GameAudio.Play(IsKeyLock ? "palanca" : "carga");
            if (sprite != null) sprite.color = on ? Color.white : new Color(0.7f, 0.7f, 0.7f, 1f);
        }

        void OnEnable() => WorldMap.Register(this);
        void OnDisable() => WorldMap.Unregister(this);
    }
}
