using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EntreDosMons
{
    // Teclas de los menús y de las ventanas de puzle (con el Input System nuevo y con el antiguo).
    //   Moverse: flechas, WASD o cruceta · Aceptar: Intro, Espacio o E (A/Cruz) · Volver: Esc o Retroceso (B/Círculo)
    //   Pausa: Esc o Start · Pista en los puzles: H (Y/Triángulo) · Ratón: clic izquierdo (y derecho en las ruedas)
    public static class MenuInput
    {
        public static bool Up() => Key(KeyA.Up);
        public static bool Down() => Key(KeyA.Down);
        public static bool Left() => Key(KeyA.Left);
        public static bool Right() => Key(KeyA.Right);
        public static bool Confirm() => Key(KeyA.Confirm);
        public static bool Back() => Key(KeyA.Back);
        public static bool Pause() => Key(KeyA.Pause);
        public static bool Hint() => Key(KeyA.Hint);

        enum KeyA { Up, Down, Left, Right, Confirm, Back, Pause, Hint }

        static bool Key(KeyA k)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            switch (k)
            {
                case KeyA.Up: return (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)) || (gp != null && gp.dpad.up.wasPressedThisFrame);
                case KeyA.Down: return (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)) || (gp != null && gp.dpad.down.wasPressedThisFrame);
                case KeyA.Left: return (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)) || (gp != null && gp.dpad.left.wasPressedThisFrame);
                case KeyA.Right: return (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)) || (gp != null && gp.dpad.right.wasPressedThisFrame);
                case KeyA.Confirm: return (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) || (gp != null && gp.buttonSouth.wasPressedThisFrame);
                case KeyA.Back: return (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame)) || (gp != null && gp.buttonEast.wasPressedThisFrame);
                case KeyA.Pause: return (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)) || (gp != null && gp.startButton.wasPressedThisFrame);
                default: return (kb != null && kb.hKey.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame);
            }
#else
            switch (k)
            {
                case KeyA.Up: return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
                case KeyA.Down: return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
                case KeyA.Left: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
                case KeyA.Right: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
                case KeyA.Confirm: return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E);
                case KeyA.Back: return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
                case KeyA.Pause: return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
                default: return Input.GetKeyDown(KeyCode.H);
            }
#endif
        }

        // ---------- Ratón ----------
        public static Vector2 PointerPosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

        public static bool LeftClick()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        public static bool RightClick()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(1);
#endif
        }

        public static float Scroll()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
            return Input.mouseScrollDelta.y;
#endif
        }

        // El ratón se ha movido este fotograma (para que el menú siga al ratón solo si se usa).
        static Vector2 lastPointer;
        public static bool PointerMoved()
        {
            Vector2 p = PointerPosition();
            bool moved = (p - lastPointer).sqrMagnitude > 4f;
            lastPointer = p;
            return moved;
        }
    }
}
