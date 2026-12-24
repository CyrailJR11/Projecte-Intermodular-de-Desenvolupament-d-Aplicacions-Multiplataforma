using System;
using System.Collections.Generic;
using UnityEngine;

namespace EntreDosMons
{
    // Acciones del juego que se pueden cambiar de tecla (accesibilidad, idea 6).
    public enum GameAction
    {
        Izquierda, Derecha, Arriba, Abajo, Saltar, Usar, Cambiar, Habilidad, Linterna, Herramienta, Reiniciar
    }

    // Teclas configurables. Cada acción guarda el NOMBRE de su tecla en PlayerPrefs ("A", "Space", "F"...).
    // Ese nombre es el mismo en el Input System nuevo (enum Key) y en el antiguo (enum KeyCode) para letras,
    // números del teclado numérico, flechas, Espacio, Tab, Shift, Ctrl y Alt, así que vale para los dos.
    // Las flechas y el mando siguen funcionando siempre aunque se cambien las letras.
    public static class KeyBindings
    {
        const string Prefix = "EntreDosMons.Tecla.";

        public static readonly GameAction[] All = (GameAction[])Enum.GetValues(typeof(GameAction));

        static readonly Dictionary<GameAction, string> defaults = new Dictionary<GameAction, string>
        {
            { GameAction.Izquierda, "A" }, { GameAction.Derecha, "D" }, { GameAction.Arriba, "W" }, { GameAction.Abajo, "S" },
            { GameAction.Saltar, "Space" }, { GameAction.Usar, "E" }, { GameAction.Cambiar, "Q" }, { GameAction.Habilidad, "F" },
            { GameAction.Linterna, "L" }, { GameAction.Herramienta, "G" }, { GameAction.Reiniciar, "R" },
        };

        // Teclas que no se pueden asignar: las usan los menús (pausa, aceptar, volver, pista).
        static readonly HashSet<string> reserved = new HashSet<string> { "Escape", "Enter", "Return", "Backspace", "P", "H" };

        static Dictionary<GameAction, string> current;

        public static event Action Changed;

        static void Load()
        {
            if (current != null) return;
            current = new Dictionary<GameAction, string>();
            foreach (GameAction a in All)
            {
                string saved = PlayerPrefs.GetString(Prefix + a, defaults[a]);
                current[a] = IsValidName(saved) ? saved : defaults[a];
            }
        }

        public static string Get(GameAction a) { Load(); return current[a]; }
        public static string Default(GameAction a) => defaults[a];

        // Asigna una tecla. Si otra acción ya la tenía, se intercambian (así nunca quedan dos acciones en la misma tecla).
        public static bool Set(GameAction a, string keyName)
        {
            Load();
            if (!IsValidName(keyName) || IsReserved(keyName)) return false;
            foreach (GameAction other in All)
                if (other != a && current[other] == keyName) { current[other] = current[a]; PlayerPrefs.SetString(Prefix + other, current[other]); }
            current[a] = keyName;
            PlayerPrefs.SetString(Prefix + a, keyName);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        public static void ResetAll()
        {
            Load();
            foreach (GameAction a in All) { current[a] = defaults[a]; PlayerPrefs.DeleteKey(Prefix + a); }
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static bool IsReserved(string keyName) => reserved.Contains(keyName);

        // Un nombre es válido si existe en el sistema de entrada que usa el proyecto (y no es vacío ni raro).
        public static bool IsValidName(string keyName)
        {
            if (string.IsNullOrEmpty(keyName) || keyName.Length > 20) return false;
            foreach (char c in keyName) if (!char.IsLetterOrDigit(c)) return false;
#if ENABLE_INPUT_SYSTEM
            return Enum.TryParse(keyName, false, out UnityEngine.InputSystem.Key k) && k != UnityEngine.InputSystem.Key.None;
#else
            return Enum.TryParse(keyName, false, out KeyCode k) && k != KeyCode.None;
#endif
        }

        // Nombre que se enseña en pantalla ("Espacio" en vez de "Space").
        public static string Label(GameAction a) => KeyLabel(Get(a));

        public static string KeyLabel(string keyName)
        {
            switch (keyName)
            {
                case "Space": return L.T("Espacio");
                case "LeftShift": return L.T("Mayús izq.");
                case "RightShift": return L.T("Mayús der.");
                case "LeftCtrl": case "LeftControl": return L.T("Ctrl izq.");
                case "RightCtrl": case "RightControl": return L.T("Ctrl der.");
                case "LeftAlt": return "Alt";
                case "Tab": return "Tab";
                case "UpArrow": return "↑";
                case "DownArrow": return "↓";
                case "LeftArrow": return "←";
                case "RightArrow": return "→";
            }
            if (keyName.StartsWith("Digit")) return keyName.Substring(5);
            if (keyName.StartsWith("Alpha")) return keyName.Substring(5);
            if (keyName.StartsWith("Numpad") || keyName.StartsWith("Keypad")) return "Num " + keyName.Substring(6);
            return keyName;
        }

        public static string ActionName(GameAction a)
        {
            switch (a)
            {
                case GameAction.Izquierda: return L.T("Izquierda");
                case GameAction.Derecha: return L.T("Derecha");
                case GameAction.Arriba: return L.T("Arriba / trepar");
                case GameAction.Abajo: return L.T("Abajo / bajar");
                case GameAction.Saltar: return L.T("Saltar");
                case GameAction.Usar: return L.T("Usar / hablar");
                case GameAction.Cambiar: return L.T("Cambiar de personaje");
                case GameAction.Habilidad: return L.T("Gravedad (Volt) / gancho (Nil)");
                case GameAction.Linterna: return L.T("Linterna (Volt)");
                case GameAction.Herramienta: return L.T("Imán (Volt)");
                default: return L.T("Reiniciar el nivel");
            }
        }
    }
}
