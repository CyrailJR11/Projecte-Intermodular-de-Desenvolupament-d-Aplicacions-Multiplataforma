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
        const string KeyLanguage = "EntreDosMons.Idioma";
        const string KeyColorblind = "EntreDosMons.Daltonico";
        const string KeyAssist = "EntreDosMons.Asistido";
        const string KeyShake = "EntreDosMons.Temblor";

        static bool loaded;
        static Difficulty difficulty = Difficulty.Normal;
        static float volume = 0.7f;
        static float music = 0.5f;
        static Language language = Language.Castellano;
        static bool colorblind, assist, shake = true;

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

        // Idioma de los textos y los diálogos (idea 1).
        public static Language Language
        {
            get { Load(); return language; }
            set { Load(); language = value; Save(); L.NotifyChanged(); }
        }

        // ---------- Accesibilidad (idea 6) ----------
        // Modo para daltónicos: los colores de los canales y de las trampas cambian a una paleta que se
        // distingue bien con cualquier tipo de daltonismo, y cada canal lleva además su letra.
        public static bool Colorblind
        {
            get { Load(); return colorblind; }
            set { Load(); colorblind = value; Save(); }
        }

        // Modo asistido: las trampas y los enemigos no quitan vidas (siguen empujando y asustando).
        // Es para quien quiere disfrutar de los puzles sin la parte de habilidad. No da medallas de oro.
        public static bool Assist
        {
            get { Load(); return assist; }
            set { Load(); assist = value; Save(); }
        }

        // Temblor de cámara (se puede quitar: a algunas personas les marea).
        public static bool ScreenShake
        {
            get { Load(); return shake; }
            set { Load(); shake = value; Save(); }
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
        // Huida contrarreloj: más o menos tiempo según la dificultad, y la mitad más con el modo asistido.
        public static float EscapeTimeMultiplier => Pick(1.25f, 1f, 0.85f) * (Assist ? 1.5f : 1f);

        public static string Name(Difficulty d) => L.T(d == Difficulty.Facil ? "Fácil" : d == Difficulty.Normal ? "Normal" : "Difícil");

        public static string Description(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Facil: return L.T("5 vidas. La batería de Volt y el aire de Nil duran más. Puzles pequeños y pistas cuando quieras (tecla H).");
                case Difficulty.Normal: return L.T("3 vidas. Puzles medianos. Si te atascas, la pista (tecla H) aparece a los 45 segundos.");
                default: return L.T("2 vidas. La batería y el aire duran menos. Puzles grandes, pistas escritas con trampa y sin ayudas.");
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
            language = (Language)Mathf.Clamp(PlayerPrefs.GetInt(KeyLanguage, (int)DefaultLanguage()), 0, 2);
            colorblind = PlayerPrefs.GetInt(KeyColorblind, 0) == 1;
            assist = PlayerPrefs.GetInt(KeyAssist, 0) == 1;
            shake = PlayerPrefs.GetInt(KeyShake, 1) == 1;
            GameAudio.volume = volume;
        }

        // La primera vez se elige el idioma del ordenador (si es catalán o inglés).
        static Language DefaultLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Catalan: return Language.Catala;
                case SystemLanguage.English: return Language.English;
                default: return Language.Castellano;
            }
        }

        static void Save()
        {
            PlayerPrefs.SetInt(KeyDifficulty, (int)difficulty);
            PlayerPrefs.SetFloat(KeyVolume, volume);
            PlayerPrefs.SetFloat(KeyMusic, music);
            PlayerPrefs.SetInt(KeyLanguage, (int)language);
            PlayerPrefs.SetInt(KeyColorblind, colorblind ? 1 : 0);
            PlayerPrefs.SetInt(KeyAssist, assist ? 1 : 0);
            PlayerPrefs.SetInt(KeyShake, shake ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
