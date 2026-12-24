using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EntreDosMons.Dialogue
{
    // Lectura de teclas del sistema de diálogo. Funciona con el Input System nuevo y con el antiguo.
    public static class DialogueInput
    {
        // Interactuar con objetos (cuaderno, terminal, Avi Roc...): E o botón X/Cuadrado.
        // La tecla se puede cambiar en Opciones > Controles (por defecto E).
        public static bool InteractPressed() => EntreDosMons.GameInput.InteractPressed();

        // Pasar de línea en las cinemáticas: E, Enter, Espacio, clic o botón A/Cruz.
        public static bool AdvancePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            var mouse = Mouse.current;
            return InteractPressed() || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (gp != null && gp.buttonSouth.wasPressedThisFrame);
#else
            return InteractPressed() || Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
#endif
        }
    }
}
