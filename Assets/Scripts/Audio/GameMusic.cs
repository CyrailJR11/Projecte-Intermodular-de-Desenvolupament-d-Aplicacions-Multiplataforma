using System.Collections.Generic;
using UnityEngine;
using EntreDosMons.Levels;

namespace EntreDosMons
{
    // Música de fondo. Cada mundo tiene dos canciones: la del bosque (Nil) y la de la estación (Volt).
    // Al cambiar de personaje, o al pasar de un mundo a otro, la música cambia con un fundido suave.
    // Las canciones están en Assets/Resources/Audio (musica_bosque, musica_cumbre, musica_estacion, musica_nucleo)
    // y se pueden volver a generar con Tools/musica_chiptune.py, o cambiar por otras con el mismo nombre.
    public class GameMusic : MonoBehaviour
    {
        const float FadeTime = 1.2f;

        AudioSource a, b;              // dos fuentes: una suena y la otra entra con el fundido
        AudioSource playing;
        string currentClip;
        CharacterSwitcher switcher;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        // Para silenciarla en los menús de pausa, el final, etc.
        public static float Duck = 1f;

        void Awake()
        {
            a = NewSource();
            b = NewSource();
            playing = a;
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        void Update()
        {
            if (switcher == null) switcher = FindAnyObjectByType<CharacterSwitcher>();
            PlayerCharacter who = switcher != null ? switcher.Current : null;
            WorldTheme theme = WorldThemes.Current;
            bool inCave = who != null && WorldMap.HasTwoWorlds && WorldMap.WorldAt(who.transform.position.y) == World.Cueva;
            string wanted = theme == null ? null : inCave ? theme.CaveMusic : theme.ExteriorMusic;
            if (wanted != currentClip) Switch(wanted);

            float target = GameSettings.MusicVolume * Duck;
            AudioSource other = playing == a ? b : a;
            float step = Time.unscaledDeltaTime / FadeTime;
            playing.volume = Mathf.MoveTowards(playing.volume, target, step);
            other.volume = Mathf.MoveTowards(other.volume, 0f, step);
            if (other.volume <= 0f && other.isPlaying) other.Stop();
        }

        void Switch(string clipName)
        {
            currentClip = clipName;
            AudioClip clip = Load(clipName);
            AudioSource next = playing == a ? b : a;
            if (clip == null) { playing = next; return; }   // si falta el archivo, la música se apaga poco a poco
            next.clip = clip;
            next.volume = 0f;
            next.Play();
            playing = next;
        }

        AudioClip Load(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return null;
            if (!cache.TryGetValue(clipName, out AudioClip clip))
                cache[clipName] = clip = Resources.Load<AudioClip>("Audio/" + clipName);
            return clip;
        }
    }
}
