using System.Collections.Generic;
using UnityEngine;
using EntreDosMons.Levels;
using EntreDosMons.Levels.Validation;
using EntreDosMons.Puzzles;
using EntreDosMons.UI;

namespace EntreDosMons.Mechanics
{
    // Página perdida del cuaderno de papá ('n'). Es opcional: no abre nada, pero cuenta la historia de la
    // estación y, si se encuentran TODAS, al final se ve una escena extra. Se guardan en la partida
    // y se pueden releer desde el menú (Cuaderno).
    public class NotebookPage : WorldInteractable
    {
        string pageId;
        float t;

        public void Setup(int level, int index) => pageId = NotebookPages.Id(level, index);

        void Update()
        {
            t += Time.deltaTime;
            if (transform.childCount > 0) transform.GetChild(0).localPosition = new Vector3(0f, Mathf.Sin(t * 2f) * 0.08f, 0f);
        }

        protected override string ActionText(PlayerCharacter who) => L.T("Recoger la página del cuaderno");

        protected override void Use(PlayerCharacter who)
        {
            SaveSystem.CollectPage(pageId);
            Achievements.OnPageFound();
            int found = SaveSystem.Data.pages.Count, total = NotebookPages.Total;
            GameAudio.Play("carga", 0.6f);
            PuzzleWindow.OpenText(L.F("Página del cuaderno ({0}/{1})", found, total), NotebookPages.Text(pageId));
            Destroy(gameObject);
        }
    }

    // Los textos del cuaderno. Una página por nivel (el número del nivel va en el identificador: "p05_0").
    public static class NotebookPages
    {
        static readonly Dictionary<int, string> texts = new Dictionary<int, string>
        {
            { 0, "«Día 1 en la estación. Desde el refugio se ve la cúpula del observatorio. Le he prometido a Nil que un día subiremos juntos.»" },
            { 1, "«El río nace dentro de la montaña. Si la estación se para, las bombas se paran, y el río se queda sin agua.»" },
            { 2, "«He plantado la semilla en el invernadero de la estación. Necesita una cosa que aquí abajo no tenemos: luz de verdad.»" },
            { 3, "«En la cresta el viento lo mueve todo. He dejado una caja junto al muro: Nil sabrá qué hacer con ella.»" },
            { 4, "«Los cristales guardan la luz de la linterna durante horas. Si los cargas en orden, abren las vagonetas de las minas.»" },
            { 5, "«La unidad VLT-05 me hace preguntas. Hoy me ha preguntado qué hay encima del techo. Le he dicho: el cielo, y no se acaba.»" },
            { 6, "«Arriba, en el Cim Glaçat, hace tanto frío que el agua se para. Volt camina por el techo para no tocar los pinchos de hielo.»" },
            { 7, "«Si la batería de Volt baja del 20 %, hay que buscar un cargador. Le he enseñado a no rendirse: a esperar, que se le da bien.»" },
            { 8, "«El Nucli funciona con dos llaves: una palanca fuera y un terminal dentro. A la vez. Nadie puede encenderlo solo.»" },
            { 9, "«La radio de la estación tiene la frecuencia del valle. Si alguna vez se enciende, quiero que lo primero que se oiga sea a Nil.»" },
            { 10, "«La cúpula se abre desde fuera, los espejos se mueven desde dentro. La diseñé así a propósito: para dos.»" },
            { 11, "«Si estás leyendo esto, has llegado a la Sala de Control. Nil, Volt: no hace falta que me esperéis. Abrid la cúpula.»" },
        };

        public static string Id(int level, int index) => $"p{level:00}_{index}";

        public static int LevelOf(string id) => id != null && id.Length >= 3 && int.TryParse(id.Substring(1, 2), out int l) ? l : -1;

        public static string Text(string id) =>
            L.T(texts.TryGetValue(LevelOf(id), out string t) ? t : L.T("«...» (la tinta se ha borrado con la humedad)"));

        static int total = -1;
        // Páginas que hay en todo el juego (se cuentan en los mapas).
        public static int Total
        {
            get
            {
                if (total >= 0) return total;
                total = 0;
                foreach (LevelDefinition level in LevelLibrary.Levels) total += new LevelModel(level).Pages.Count;
                return total;
            }
        }

        public static bool AllFound => Total > 0 && SaveSystem.Data.pages.Count >= Total;
    }
}
