using System;
using System.Collections.Generic;
using UnityEngine;

namespace EntreDosMons
{
    // Datos de la partida guardada. JsonUtility lo convierte en texto y se guarda en PlayerPrefs.
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public bool hasGame;            // hay una partida empezada (para "Continuar")
        public int seed;                // semilla de los puzles de esta partida (cada partida tiene códigos distintos)
        public int currentLevel;        // nivel por el que va
        public int unlockedLevel;       // último nivel al que se puede ir desde "Capítulos"
        public List<string> pages = new List<string>();   // páginas del cuaderno encontradas ("p02", "p03"...)
        public int deaths;
        public int puzzlesSolved;
        public float playSeconds;
        public int timesFinished;
        public bool secretEnding;       // ha visto el final con todas las páginas
        public List<LevelRecord> records = new List<LevelRecord>();   // mejor tiempo, muertes y medalla de cada nivel
        public List<string> achievements = new List<string>();        // logros conseguidos (ver Achievements.cs)
    }

    // Guardado automático: al empezar cada nivel, al coger una página y al terminar el juego.
    public static class SaveSystem
    {
        const string Key = "EntreDosMons.Partida";
        static SaveData data;

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static bool HasGame => Data.hasGame;

        public static void Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            data = null;
            if (!string.IsNullOrEmpty(json))
            {
                try { data = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("Entre Dos Mons: partida guardada dañada, se empieza de cero. " + e.Message); }
            }
            if (data == null) data = new SaveData();
            if (data.pages == null) data.pages = new List<string>();
            if (data.records == null) data.records = new List<LevelRecord>();
            if (data.achievements == null) data.achievements = new List<string>();
            Sanitize(data);
        }

        // [Seguridad] La partida es texto en el registro y alguien podría editarla a mano: se corrigen los valores
        // imposibles (niveles que no existen, números negativos...) para que el juego nunca se rompa al cargarla.
        public static void Sanitize(SaveData d)
        {
            int last = Levels.LevelLibrary.Levels.Length - 1;
            d.currentLevel = Mathf.Clamp(d.currentLevel, 0, last);
            d.unlockedLevel = Mathf.Clamp(d.unlockedLevel, d.currentLevel, last);
            d.deaths = Mathf.Max(0, d.deaths);
            d.puzzlesSolved = Mathf.Max(0, d.puzzlesSolved);
            d.timesFinished = Mathf.Max(0, d.timesFinished);
            if (float.IsNaN(d.playSeconds) || float.IsInfinity(d.playSeconds) || d.playSeconds < 0f) d.playSeconds = 0f;
            if (d.hasGame && d.seed == 0) d.seed = 1;
            d.pages.RemoveAll(string.IsNullOrEmpty);
            d.achievements.RemoveAll(string.IsNullOrEmpty);
            d.records.RemoveAll(r => r == null || r.level < 0 || r.level > last);
            foreach (LevelRecord r in d.records)
                if (!System.Enum.IsDefined(typeof(Medal), r.medal)) r.medal = Medal.Ninguna;
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        // Partida nueva: se borra el progreso (pero se recuerdan las veces que se ha terminado, las medallas y los logros).
        public static void NewGame()
        {
            SaveData old = Data;
            data = new SaveData
            {
                hasGame = true,
                seed = UnityEngine.Random.Range(1, int.MaxValue),
                timesFinished = old.timesFinished,
                records = old.records,
                achievements = old.achievements,
            };
            Save();
        }

        public static void ReachLevel(int level)
        {
            Data.hasGame = true;
            Data.currentLevel = level;
            if (level > Data.unlockedLevel) Data.unlockedLevel = level;
            Save();
        }

        public static bool HasPage(string id) => Data.pages.Contains(id);

        // Récord de un nivel (se crea vacío la primera vez).
        public static LevelRecord Record(int level)
        {
            foreach (LevelRecord r in Data.records) if (r.level == level) return r;
            var rec = new LevelRecord { level = level };
            Data.records.Add(rec);
            return rec;
        }

        public static bool CollectPage(string id)
        {
            if (HasPage(id)) return false;
            Data.pages.Add(id);
            Save();
            return true;
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            data = new SaveData();
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return (s / 3600) > 0 ? $"{s / 3600}h {s / 60 % 60:00}m" : $"{s / 60}m {s % 60:00}s";
        }
    }
}
