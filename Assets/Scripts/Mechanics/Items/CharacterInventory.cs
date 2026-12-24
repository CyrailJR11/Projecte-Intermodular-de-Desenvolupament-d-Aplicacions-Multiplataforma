using System;
using System.Collections.Generic;
using UnityEngine;
using EntreDosMons.Levels;

namespace EntreDosMons.Mechanics
{
    // Lo que lleva encima cada personaje: llaves oxidadas ('K') y fusibles ('F').
    // Se añade solo al personaje la primera vez que coge algo (For). Al cambiar de nivel se vacía,
    // porque los personajes se crean de nuevo.
    public class CharacterInventory : MonoBehaviour
    {
        readonly List<char> items = new List<char>();

        public IReadOnlyList<char> Items => items;
        public static event Action Changed;

        public static CharacterInventory For(PlayerCharacter who)
        {
            if (who == null) return null;
            var inv = who.GetComponent<CharacterInventory>();
            return inv != null ? inv : who.gameObject.AddComponent<CharacterInventory>();
        }

        public bool Has(char kind) => items.Contains(kind);
        public bool IsEmpty => items.Count == 0;

        public void Add(char kind)
        {
            items.Add(kind);
            Changed?.Invoke();
        }

        public bool Remove(char kind)
        {
            bool removed = items.Remove(kind);
            if (removed) Changed?.Invoke();
            return removed;
        }

        // Saca el primer objeto (para mandarlo por el tubo neumático).
        public char TakeFirst()
        {
            if (items.Count == 0) return '\0';
            char c = items[0];
            items.RemoveAt(0);
            Changed?.Invoke();
            return c;
        }

        void OnDestroy() => Changed?.Invoke();

        // Texto para el HUD: "Llave oxidada, Fusible".
        public string Describe()
        {
            if (items.Count == 0) return "";
            var names = new List<string>();
            foreach (char c in items) names.Add(ItemNames.Name(c));
            return string.Join(", ", names);
        }
    }

    public static class ItemNames
    {
        public static string Name(char kind) =>
            kind == LevelLegend.KeyItem ? L.T("Llave oxidada") : kind == LevelLegend.FuseItem ? L.T("Fusible") : L.T("Objeto");

        public static string WithArticle(char kind) =>
            kind == LevelLegend.KeyItem ? L.T("la llave oxidada") : kind == LevelLegend.FuseItem ? L.T("el fusible") : L.T("el objeto");
    }
}
