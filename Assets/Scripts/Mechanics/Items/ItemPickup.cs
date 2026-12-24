using UnityEngine;
using EntreDosMons.UI;

namespace EntreDosMons.Mechanics
{
    // Llave oxidada ('K') o fusible ('F') en el suelo. Se coge con E y va al inventario del personaje.
    // La llave abre las cerraduras viejas del bosque ('Y'); el fusible enciende los cuadros eléctricos ('U').
    // Si está en el mundo equivocado, hay que mandarlo por un tubo neumático ('J').
    public class ItemPickup : WorldInteractable
    {
        [SerializeField] char kind = 'K';
        float bobTime;
        Transform art;

        public char Kind => kind;
        public void SetKind(char k) => kind = k;

        void Awake()
        {
            art = transform.childCount > 0 ? transform.GetChild(0) : null;
            bobTime = Random.value * 6f;
        }

        void Update()
        {
            if (art == null) return;
            bobTime += Time.deltaTime;
            art.localPosition = new Vector3(0f, Mathf.Sin(bobTime * 2.5f) * 0.06f, 0f);   // flota un poco: se ve que se puede coger
        }

        protected override string ActionText(PlayerCharacter who) => L.T("Coger ") + ItemNames.WithArticle(kind);

        protected override void Use(PlayerCharacter who)
        {
            CharacterInventory.For(who).Add(kind);
            GameAudio.Play("palanca", 0.6f);
            GameHUD.Say(L.F("{0} coge {1}.", who.DisplayName, ItemNames.WithArticle(kind)), 2f);
            Destroy(gameObject);
        }
    }
}
