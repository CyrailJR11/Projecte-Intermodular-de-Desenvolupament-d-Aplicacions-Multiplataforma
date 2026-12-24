using System;
using System.Collections.Generic;
using UnityEngine;
using EntreDosMons.UI;

namespace EntreDosMons.Mechanics
{
    // Tubo neumático ('J'): hay dos con la misma letra de cable, uno en cada mundo.
    // Lo que metes en uno sale por el otro: así Nil le pasa una llave a Volt o Volt un fusible a Nil.
    public class PneumaticTube : WorldInteractable
    {
        static readonly List<PneumaticTube> all = new List<PneumaticTube>();

        // El LevelBuilder dice cómo crear el objeto que sale por el otro lado (con su prefab).
        public static Func<char, Vector3, GameObject> SpawnItem;

        public char Channel { get; private set; }
        public void Connect(char channel) => Channel = channel;

        PneumaticTube Partner
        {
            get
            {
                foreach (PneumaticTube t in all)
                    if (t != this && t.Channel == Channel && Channel != '\0') return t;
                return null;
            }
        }

        public override bool CanBeUsedBy(PlayerCharacter who) =>
            base.CanBeUsedBy(who) && Partner != null && !CharacterInventory.For(who).IsEmpty;

        protected override string ActionText(PlayerCharacter who) =>
            L.T("Mandar ") + ItemNames.WithArticle(CharacterInventory.For(who).Items[0]) + L.T(" a ") + WorldRules.OtherName(who);

        protected override string DeniedText(PlayerCharacter who)
        {
            if (!base.CanBeUsedBy(who)) return base.DeniedText(who);
            return L.T("Tubo neumático: mete aquí un objeto para el otro mundo");
        }

        protected override void Use(PlayerCharacter who)
        {
            PneumaticTube partner = Partner;
            char item = CharacterInventory.For(who).TakeFirst();
            if (item == '\0' || partner == null) return;
            GameAudio.Play("salto", 0.8f);
            SpawnItem?.Invoke(item, partner.FreeSpot());
            GameHUD.Say(L.F("¡Fiuuu! {0} sale por el tubo de {1}.", Capital(ItemNames.WithArticle(item)), WorldRules.OtherName(who)), 3f);
        }

        // Al lado del tubo (a la derecha, o a la izquierda si hay pared), para no taparlo.
        Vector3 FreeSpot()
        {
            int ground = LayerMask.GetMask("Suelo");
            foreach (float side in new[] { 0.9f, -0.9f })
            {
                Vector3 p = transform.position + new Vector3(side, 0f, 0f);
                if (ground == 0 || Physics2D.OverlapPoint(p, ground) == null) return p;
            }
            return transform.position + new Vector3(0f, 0.6f, 0f);
        }

        static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        protected override void OnEnable() { base.OnEnable(); all.Add(this); }
        protected override void OnDisable() { base.OnDisable(); all.Remove(this); }
    }
}
