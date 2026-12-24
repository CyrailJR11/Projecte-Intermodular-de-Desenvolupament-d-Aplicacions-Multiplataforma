using System;
using System.Collections.Generic;
using UnityEngine;

namespace EntreDosMons
{
    public enum Language { Castellano, Catala, English }

    // ================================================================================================
    // Idiomas (idea 1): castellano, catalán e inglés.
    //   · El texto original del juego está en castellano y es la "llave" de cada frase: L.T("Opciones").
    //   · Las traducciones están en Resources/Lang/textos.json (una fila por frase: es, ca, en).
    //   · Los diálogos también: cada línea de dialogos_es.json es la llave de su traducción.
    //   · Tools/idiomas.py busca todas las frases del juego, avisa de las que faltan y genera textos.json.
    //   · Si a una frase le falta la traducción, se enseña en castellano (nunca sale vacía).
    // Para frases con números se usa L.F("Páginas: {0}/{1}", a, b): el orden de {0} y {1} puede cambiar
    // en cada idioma.
    // ================================================================================================
    public static class L
    {
        [Serializable] class Row { public string es, ca, en; }
        [Serializable] class Table { public List<Row> rows = new List<Row>(); }

        static Dictionary<string, Row> rows;
        public static event Action Changed;

        public static Language Current => GameSettings.Language;

        // Lo llama GameSettings al cambiar el idioma en Opciones.
        public static void NotifyChanged() => Changed?.Invoke();

        public static string T(string es)
        {
            if (string.IsNullOrEmpty(es) || Current == Language.Castellano) return es;
            Load();
            if (!rows.TryGetValue(es, out Row r)) return es;
            string t = Current == Language.Catala ? r.ca : r.en;
            return string.IsNullOrEmpty(t) ? es : t;
        }

        public static string F(string esFormat, params object[] args)
        {
            try { return string.Format(T(esFormat), args); }
            catch (FormatException) { return string.Format(esFormat, args); }   // traducción mal escrita: mejor en castellano
        }

        // Sufijo de los archivos por idioma: "es", "ca" o "en".
        public static string Code(Language l) => l == Language.Catala ? "ca" : l == Language.English ? "en" : "es";

        public static string Name(Language l) => l == Language.Catala ? "Català" : l == Language.English ? "English" : "Castellano";

        // Para los tests y para comprobar qué falta.
        public static bool Has(string es) { Load(); return rows.ContainsKey(es); }
        public static int Count { get { Load(); return rows.Count; } }

        static void Load()
        {
            if (rows != null) return;
            rows = new Dictionary<string, Row>();
            var asset = Resources.Load<TextAsset>("Lang/textos");
            if (asset == null) { Debug.LogWarning("[Idiomas] No encuentro Resources/Lang/textos.json: todo saldrá en castellano."); return; }
            Table table = JsonUtility.FromJson<Table>(asset.text);
            if (table?.rows == null) return;
            foreach (Row r in table.rows)
                if (r != null && !string.IsNullOrEmpty(r.es)) rows[r.es] = r;
        }
    }
}
