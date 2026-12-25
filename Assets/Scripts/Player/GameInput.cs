using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EntreDosMons
{
    // Teclas del juego. Funciona con el Input System nuevo y con el antiguo (igual que DialogueInput).
    // Las letras se pueden cambiar en Opciones > Controles (KeyBindings). Por defecto:
    //   Mover: A/D o flechas · Saltar: Espacio, W o flecha arriba · Cambiar personaje: Q
    //   Habilidad (F): Volt invierte la gravedad, Nil lanza el gancho · Imán de Volt: G
    //   Trepar cuerdas y escaleras: W/S o flechas · Linterna (Volt): L · Interactuar (válvulas, terminales, diálogos): E
    //   Reiniciar el nivel: R
    //   Mando: stick izquierdo, A/Cruz salta, Y/Triángulo cambia, RB/R1 habilidad, LB/L1 linterna, RT/R2 imán, X/Cuadrado interactúa.
    public static class GameInput
    {
        // ---------- Teclas configurables (Opciones > Controles) ----------
#if ENABLE_INPUT_SYSTEM
        static UnityEngine.InputSystem.Controls.KeyControl Control(GameAction a)
        {
            var kb = Keyboard.current;
            if (kb == null) return null;
            return System.Enum.TryParse(KeyBindings.Get(a), out Key k) && k != Key.None ? kb[k] : null;
        }
        static bool Held(GameAction a) { var c = Control(a); return c != null && c.isPressed; }
        static bool Down(GameAction a) { var c = Control(a); return c != null && c.wasPressedThisFrame; }
        static bool Up(GameAction a) { var c = Control(a); return c != null && c.wasReleasedThisFrame; }
#else
        static KeyCode Code(GameAction a) => System.Enum.TryParse(KeyBindings.Get(a), out KeyCode k) ? k : KeyCode.None;
        static bool Held(GameAction a) => Input.GetKey(Code(a));
        static bool Down(GameAction a) => Input.GetKeyDown(Code(a));
        static bool Up(GameAction a) => Input.GetKeyUp(Code(a));
#endif

        public static float Horizontal()
        {
            float x = 0f;
            if (Held(GameAction.Izquierda)) x -= 1f;
            if (Held(GameAction.Derecha)) x += 1f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed) x = -1f;
                if (kb.rightArrowKey.isPressed) x = 1f;
            }
            var gp = Gamepad.current;
            if (gp != null)
            {
                float stick = gp.leftStick.x.ReadValue();
                if (Mathf.Abs(stick) > 0.3f) x = Mathf.Sign(stick);
                if (gp.dpad.left.isPressed) x = -1f;
                if (gp.dpad.right.isPressed) x = 1f;
            }
#else
            if (Input.GetKey(KeyCode.LeftArrow)) x = -1f;
            if (Input.GetKey(KeyCode.RightArrow)) x = 1f;
#endif
            return x;
        }

        // Arriba/abajo para trepar (teclas configurables, flechas, stick o cruceta).
        public static float Vertical()
        {
            float y = 0f;
            if (Held(GameAction.Arriba)) y += 1f;
            if (Held(GameAction.Abajo)) y -= 1f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed) y = 1f;
                if (kb.downArrowKey.isPressed) y = -1f;
            }
            var gp = Gamepad.current;
            if (gp != null)
            {
                float stick = gp.leftStick.y.ReadValue();
                if (Mathf.Abs(stick) > 0.5f) y = Mathf.Sign(stick);
                if (gp.dpad.up.isPressed) y = 1f;
                if (gp.dpad.down.isPressed) y = -1f;
            }
#else
            if (Input.GetKey(KeyCode.UpArrow)) y = 1f;
            if (Input.GetKey(KeyCode.DownArrow)) y = -1f;
#endif
            return y;
        }

        // Saltar: la tecla de salto, la de "arriba" o la flecha arriba (como siempre).
        public static bool JumpPressed()
        {
            if (Down(GameAction.Saltar) || Down(GameAction.Arriba)) return true;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            return (kb != null && kb.upArrowKey.wasPressedThisFrame) || (gp != null && gp.buttonSouth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.UpArrow);
#endif
        }

        public static bool JumpReleased()
        {
            if (Up(GameAction.Saltar) || Up(GameAction.Arriba)) return true;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            return (kb != null && kb.upArrowKey.wasReleasedThisFrame) || (gp != null && gp.buttonSouth.wasReleasedThisFrame);
#else
            return Input.GetKeyUp(KeyCode.UpArrow);
#endif
        }

        // Solo el botón de salto (Espacio / A): sirve para soltarse de una cuerda sin confundirlo con "trepar" (W).
        public static bool JumpButtonPressed()
        {
            if (Down(GameAction.Saltar)) return true;
#if ENABLE_INPUT_SYSTEM
            var gp = Gamepad.current;
            return gp != null && gp.buttonSouth.wasPressedThisFrame;
#else
            return false;
#endif
        }

        public static bool SwitchPressed() => Down(GameAction.Cambiar) || Pad(PadButton.North);
        // F: invertir la gravedad (Volt) o lanzar el gancho (Nil).
        public static bool FlipGravityPressed() => Down(GameAction.Habilidad) || Pad(PadButton.RightShoulder);
        public static bool AbilityPressed() => FlipGravityPressed();
        public static bool FlashlightPressed() => Down(GameAction.Linterna) || Pad(PadButton.LeftShoulder);
        // G: imán de Volt (atrae o suelta cajas de metal).
        public static bool ToolPressed() => Down(GameAction.Herramienta) || Pad(PadButton.RightTrigger);
        // Reiniciar el nivel (R / Select): por si una caja se queda atascada donde no debe.
        public static bool RestartPressed() => Down(GameAction.Reiniciar) || Pad(PadButton.Select);

        // Usar / hablar: tecla configurable (E por defecto) o X/Cuadrado.
        public static bool InteractPressed() => Down(GameAction.Usar) || Pad(PadButton.West);

        enum PadButton { North, West, LeftShoulder, RightShoulder, RightTrigger, Select }

        static bool Pad(PadButton b)
        {
#if ENABLE_INPUT_SYSTEM
            var gp = Gamepad.current;
            if (gp == null) return false;
            switch (b)
            {
                case PadButton.North: return gp.buttonNorth.wasPressedThisFrame;
                case PadButton.West: return gp.buttonWest.wasPressedThisFrame;
                case PadButton.LeftShoulder: return gp.leftShoulder.wasPressedThisFrame;
                case PadButton.RightShoulder: return gp.rightShoulder.wasPressedThisFrame;
                case PadButton.RightTrigger: return gp.rightTrigger.wasPressedThisFrame;
                default: return gp.selectButton.wasPressedThisFrame;
            }
#else
            return false;
#endif
        }

        // Pantalla de Controles: devuelve el nombre de la tecla que se ha pulsado este fotograma (o null).
        public static string AnyKeyPressedName()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return null;
            foreach (var key in kb.allKeys)
                if (key != null && key.wasPressedThisFrame) return key.keyCode.ToString();
            return null;
#else
            foreach (KeyCode k in System.Enum.GetValues(typeof(KeyCode)))
                if (k < KeyCode.Mouse0 && Input.GetKeyDown(k)) return k.ToString();
            return null;
#endif
        }
    }
}
