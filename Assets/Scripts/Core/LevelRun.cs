using System;
using UnityEngine;

namespace EntreDosMons
{
    public enum Medal { Ninguna, Bronce, Plata, Oro }

    // Mejor resultado de un nivel (se guarda en la partida).
    [Serializable]
    public class LevelRecord
    {
        public int level;
        public float bestTime = -1f;
        public int bestDeaths = -1;
        public Medal medal;
    }

    // Resultado de la vez que se acaba de terminar un nivel (lo enseña la pantalla de resultados).
    public class LevelResult
    {
        public int Level;
        public float Time;
        public int Deaths;
        public int HintsUsed;
        public float ParTime;
        public Medal Medal;
        public bool NewBestTime;
        public bool NewMedal;
    }

    // Cronómetro y contador de muertes del nivel que se está jugando, y las medallas.
    //   Oro    → sin perder ninguna vida y en menos del tiempo objetivo.
    //   Plata  → como mucho 2 vidas perdidas y en menos de 1,6 veces el tiempo objetivo.
    //   Bronce → terminarlo.
    // El tiempo objetivo depende de lo largo que es el nivel y de cuántos puzles tiene.
    public static class LevelRun
    {
        public static int Level { get; private set; } = -1;
        public static float Time { get; private set; }
        public static int Deaths { get; private set; }
        public static int HintsUsed { get; private set; }
        public static bool Running { get; private set; }

        public static event Action Changed;

        // Huida contrarreloj (idea 5): el nivel tiene un tiempo límite. El reloj de la huida vuelve a empezar en cada
        // intento (al reiniciar), a diferencia del tiempo total del nivel, que sigue sumando para las medallas.
        public static float TimeLimit { get; private set; }
        public static float AttemptTime { get; private set; }
        public static bool HasTimeLimit => TimeLimit > 0f;
        public static float TimeLeft => HasTimeLimit ? Mathf.Max(0f, TimeLimit - AttemptTime) : -1f;
        public static event Action TimeUp;   // lo escucha el LevelBuilder: la estación se derrumba y se reinicia
        static bool timeUpSent;

        // Al construir un nivel. Si es el mismo nivel otra vez (reinicio o sin vidas), el reloj y las muertes siguen.
        public static void Begin(int level)
        {
            if (level != Level || !Running)
            {
                Level = level;
                Time = 0f;
                Deaths = 0;
                HintsUsed = 0;
            }
            Running = true;
            float limit = level >= 0 && level < Levels.LevelLibrary.Levels.Length ? Levels.LevelLibrary.Levels[level].TimeLimit : 0f;
            TimeLimit = limit > 0f ? Mathf.Round(limit * GameSettings.EscapeTimeMultiplier) : 0f;
            AttemptTime = 0f;
            timeUpSent = false;
            Changed?.Invoke();
        }

        public static void Tick(float dt)
        {
            if (!Running) return;
            Time += dt;
            AttemptTime += dt;
            if (HasTimeLimit && !timeUpSent && AttemptTime >= TimeLimit)
            {
                timeUpSent = true;
                TimeUp?.Invoke();
            }
        }

        public static void AddDeath() { if (Running) { Deaths++; Changed?.Invoke(); } }
        public static void AddHint() { if (Running) HintsUsed++; }

        public static float ParTime(int level)
        {
            if (level < 0 || level >= Levels.LevelLibrary.Levels.Length) return 300f;
            var def = Levels.LevelLibrary.Levels[level];
            int puzzles = def.Puzzles != null ? def.Puzzles.Length : 0;
            // ~1,6 s por columna (los dos personajes recorren el nivel) + 50 s por puzle, redondeado a 10 s.
            return Mathf.Round((def.Width * 1.6f + puzzles * 50f + 30f) / 10f) * 10f;
        }

        public static Medal MedalFor(float time, int deaths, float par)
        {
            if (deaths == 0 && time <= par) return Medal.Oro;
            if (deaths <= 2 && time <= par * 1.6f) return Medal.Plata;
            return Medal.Bronce;
        }

        // Al llegar los dos a la salida: calcula la medalla y guarda el récord.
        public static LevelResult Finish()
        {
            Running = false;
            var r = new LevelResult { Level = Level, Time = Time, Deaths = Deaths, HintsUsed = HintsUsed, ParTime = ParTime(Level) };
            r.Medal = MedalFor(r.Time, r.Deaths, r.ParTime);
            if (GameSettings.Assist && r.Medal == Medal.Oro) r.Medal = Medal.Plata;   // modo asistido: como mucho plata
            if (Level < 0) return r;   // nivel del editor: no se guardan récords ni logros

            LevelRecord rec = SaveSystem.Record(Level);
            if (rec.bestTime < 0f || r.Time < rec.bestTime) { r.NewBestTime = rec.bestTime >= 0f; rec.bestTime = r.Time; }
            if (rec.bestDeaths < 0 || r.Deaths < rec.bestDeaths) rec.bestDeaths = r.Deaths;
            if (r.Medal > rec.medal) { r.NewMedal = true; rec.medal = r.Medal; }
            SaveSystem.Save();
            Achievements.OnLevelFinished(r);
            return r;
        }

        public static string MedalName(Medal m) =>
            m == Medal.Oro ? L.T("ORO") : m == Medal.Plata ? L.T("PLATA") : m == Medal.Bronce ? L.T("BRONCE") : "—";

        public static string MedalColor(Medal m) =>
            m == Medal.Oro ? "#FFD34E" : m == Medal.Plata ? "#D7E0E6" : m == Medal.Bronce ? "#E08A4A" : "#4B6374";
    }
}
