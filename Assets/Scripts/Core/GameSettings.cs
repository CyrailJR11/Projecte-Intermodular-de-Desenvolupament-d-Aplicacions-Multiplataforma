using System;
using UnityEngine;

namespace EntreDosMons
{
    // Opciones del jugador: dificultad, volumen y pantalla completa. Se guardan en PlayerPrefs (el "registro" de
    // Unity en el ordenador) y se recuerdan entre partidas. Las leen las vidas, la batería, el aire y los puzles.
    public static class GameSettings
    {
        const string KeyDifficulty = "EntreDosMons.Dificultad";
        const string KeyVolume = "EntreDosMons.Volumen";
        const string KeyFullscreen = "EntreDosMons.PantallaCompleta";
        const string KeyMusic = "EntreDosMons.Musica";

        static bool loaded;
        static Difficulty difficulty = Difficulty.Normal;
        static float volume = 0.7f;
        static float music = 0.5f;

        public static event Action Changed;

        public static Difficulty Difficulty
        {
            get { Load(); return difficulty; }
            set { Load(); difficulty = value; Save(); }
        }

        public static float Volume
        {
            get { Load(); return volume; }
            set { Load(); volume = Mathf.Clamp01(value); GameAudio.volume = volume; Save(); }
        }

        // Volumen de la música (aparte de los efectos).
        public static float MusicVolume
        {
            get { Load(); return music; }
            set { Load(); music = Mathf.Clamp01(value); Save(); }
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set { Screen.fullScreen = value; PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        // ---------- Lo que cambia con la dificultad ----------
        public static int Lives => Pick(5, 3, 2);
        public static float BatteryDrainMultiplier => Pick(0.5f, 1f, 1.5f);   // linterna y agua gastan más o menos
        public static float BreathMultiplier => Pick(1.5f, 1f, 0.75f);        // segundos que Nil aguanta bajo el agua
        // Segundos hasta que se puede pedir una pista en un puzle (-1 = nunca).
        public static float HintDelay => Pick(0f, 45f, -1f);

        public static string Name(Difficulty d) => d == Difficulty.Facil ? "Fácil" : d == Difficulty.Normal ? "Normal" : "Difícil";

        public static string Description(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Facil: return "5 vidas. La batería de Volt y el aire de Nil duran más. Puzles pequeños y pistas cuando quieras (tecla H).";
                case Difficulty.Normal: return "3 vidas. Puzles medianos. Si te atascas, la pista (tecla H) aparece a los 45 segundos.";
                default: return "2 vidas. La batería y el aire duran menos. Puzles grandes, pistas escritas con trampa y sin ayudas.";
            }
        }

        static T Pick<T>(T easy, T normal, T hard)
        {
            Difficulty d = Difficulty;
            return d == Difficulty.Facil ? easy : d == Difficulty.Normal ? normal : hard;
        }

        // ---------- Guardar y cargar ----------
        static float Safe01(float v, float fallback) => float.IsNaN(v) || v < 0f || v > 1f ? fallback : v;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            difficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(KeyDifficulty, (int)Difficulty.Normal), 0, 2);
            volume = Safe01(PlayerPrefs.GetFloat(KeyVolume, 0.7f), 0.7f);   // [Seguridad] valores fuera de 0..1 → por defecto
            music = Safe01(PlayerPrefs.GetFloat(KeyMusic, 0.5f), 0.5f);
            GameAudio.volume = volume;
        }

        static void Save()
        {
            PlayerPrefs.SetInt(KeyDifficulty, (int)difficulty);
            PlayerPrefs.SetFloat(KeyVolume, volume);
            PlayerPrefs.SetFloat(KeyMusic, music);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
