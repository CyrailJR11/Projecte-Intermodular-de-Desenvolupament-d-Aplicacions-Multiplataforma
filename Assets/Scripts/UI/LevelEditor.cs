using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using EntreDosMons.Levels;
using EntreDosMons.Levels.Validation;
using Text = UnityEngine.UI.Text;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EntreDosMons.UI
{
    // Editor de niveles dentro del juego (idea 7). Se abre desde el menú principal > Editor de niveles.
    //
    //   Ratón: clic izquierdo pinta, clic derecho borra, rueda cambia de herramienta.
    //   Teclado: flechas mueven el cursor, Espacio pinta, Supr borra, Tab cambia de herramienta,
    //            C cambia el canal (el color del cable: palanca/terminal/placa/cristal → compuerta del mismo color),
    //            Z cambia de mundo, + / - más ancho o más estrecho, V comprueba, P prueba el nivel,
    //            1 2 3 eligen la ranura, G guarda, L carga, N empieza uno nuevo, Esc vuelve al menú (guardando).
    //
    // El nivel se comprueba con el MISMO simulador que los niveles del juego (LevelValidator) y se juega con el
    // mismo LevelBuilder. Los niveles se guardan en archivos de texto en la carpeta de datos del juego.
    // [POO · Encapsulamiento] Toda la lógica del mapa está en CustomLevel; esta clase solo dibuja y lee teclas.
    public class LevelEditor : MonoBehaviour
    {
        public static LevelEditor Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.gameObject.activeSelf;

        const float GridMaxWidth = 612f, GridMaxHeight = 206f;
        static readonly Color32[] ChannelColors =
        {
            new Color32(0xE6, 0x9F, 0x00, 0xFF), new Color32(0x56, 0xB4, 0xE9, 0xFF), new Color32(0x00, 0x9E, 0x73, 0xFF),
            new Color32(0xF0, 0xE4, 0x42, 0xFF), new Color32(0xCC, 0x79, 0xA7, 0xFF), new Color32(0xD5, 0x5E, 0x00, 0xFF),
        };

        CustomLevel level;
        int slot = 1;
        int tool = 1;            // índice en CustomLevel.Tools
        char channel = 'a';
        int cx = 4, cy = CustomLevel.Ground;   // cursor
        Action onClose;
        Action<LevelDefinition> onPlay;

        RawImage grid;
        Texture2D texture;
        RectTransform cursor;
        Text title, toolText, cellText, status, keys;
        float cell = 9f;
        bool dirty = true;

        // ---------- Abrir / cerrar ----------
        public static void Open(Action close, Action<LevelDefinition> play)
        {
            if (Instance == null)
            {
                var go = new GameObject("Editor de niveles");
                Instance = go.AddComponent<LevelEditor>();
                Instance.BuildUI();
                Instance.level = Instance.LoadSlot(1, out _) ?? new CustomLevel { Name = "Mi nivel 1" };
            }
            Instance.onClose = close;
            Instance.onPlay = play;
            Instance.gameObject.SetActive(true);
            Instance.dirty = true;
            Instance.Say(L.T("Pinta con el ratón. Tab cambia de herramienta. P para probar el nivel."));
        }

        public static void Hide()
        {
            if (Instance != null) Instance.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (texture != null) Destroy(texture);
        }

        // ---------- Interfaz ----------
        void BuildUI()
        {
            UIKit.MakeCanvas(gameObject, 85);
            RectTransform root = UIKit.Stretch("Pantalla", transform);
            UIKit.Fill("Fondo", root, UIKit.Night);
            title = UIKit.Text("Titulo", root, "", GameFonts.Pixel, 12, TextAnchor.MiddleCenter, UIKit.Gold,
                UIKit.Top, new Vector2(0f, -14f), new Vector2(620f, 18f));
            toolText = UIKit.Text("Herramienta", root, "", GameFonts.Bold, 12, TextAnchor.MiddleLeft, UIKit.Ink,
                UIKit.Top, new Vector2(0f, -34f), new Vector2(612f, 16f));
            cellText = UIKit.Text("Casilla", root, "", GameFonts.Body, 10, TextAnchor.MiddleRight, UIKit.Mist,
                UIKit.Top, new Vector2(0f, -34f), new Vector2(612f, 16f));

            RectTransform frame = UIKit.Rect("Mapa", root, UIKit.Center, new Vector2(0f, 14f), new Vector2(GridMaxWidth, GridMaxHeight));
            var go = new GameObject("Cuadricula", typeof(RectTransform));
            go.transform.SetParent(frame, false);
            grid = go.AddComponent<RawImage>();
            grid.raycastTarget = false;
            cursor = UIKit.Image("Cursor", grid.transform, UIKit.WithAlpha(Color.white, 0.55f), UIKit.Center, Vector2.zero, Vector2.one * 9f).rectTransform;

            status = UIKit.Text("Estado", root, "", GameFonts.Bold, 11, TextAnchor.UpperCenter, UIKit.Ink,
                UIKit.Bottom, new Vector2(0f, 50f), new Vector2(612f, 36f), true);
            keys = UIKit.Text("Teclas", root, "", GameFonts.Body, 9, TextAnchor.MiddleCenter, UIKit.Mist,
                UIKit.Bottom, new Vector2(0f, 14f), new Vector2(620f, 26f), true);
        }

        void Say(string text) => status.text = text;

        // ---------- Cada fotograma ----------
        void Update()
        {
            if (level == null) return;
            HandleInput();
            if (dirty) Redraw();
            PlaceCursor();
        }

        void HandleInput()
        {
            // Herramienta, canal, mundo
            if (Pressed(EK.Tab) || Scroll() < 0f) SelectTool(tool + (Held(EK.Shift) ? -1 : 1));
            if (Scroll() > 0f) SelectTool(tool - 1);
            if (Pressed(EK.Channel)) { channel = channel >= 'f' ? 'a' : (char)(channel + 1); dirty = true; }
            if (Pressed(EK.Zone)) { level.Zone++; dirty = true; Say(L.F("Mundo: {0}", CustomLevel.Zones[level.Zone])); }
            if (Pressed(EK.Wider)) { level.Resize(level.Width + 4); dirty = true; }
            if (Pressed(EK.Narrower)) { level.Resize(level.Width - 4); cx = Mathf.Min(cx, level.Width - 1); dirty = true; }

            // Cursor con el teclado
            if (Pressed(EK.Left)) cx = Mathf.Max(0, cx - 1);
            if (Pressed(EK.Right)) cx = Mathf.Min(level.Width - 1, cx + 1);
            if (Pressed(EK.Up)) cy = Mathf.Max(0, cy - 1);
            if (Pressed(EK.Down)) cy = Mathf.Min(CustomLevel.Rows - 1, cy + 1);
            if (Pressed(EK.Paint)) PaintAt(cx, cy);
            if (Pressed(EK.Erase)) { level.Erase(cx, cy); dirty = true; }

            // Ratón: el cursor sigue al ratón cuando está encima del mapa
            if (PointerCell(out int mx, out int my))
            {
                cx = mx; cy = my;
                if (MouseHeld(0)) PaintAt(mx, my, quiet: true);
                else if (MouseHeld(1)) { if (level.At(mx, my) != CustomLevel.BaseAt(my)) { level.Erase(mx, my); dirty = true; } }
            }

            // Archivo y pruebas
            if (Pressed(EK.Slot1)) ChangeSlot(1);
            if (Pressed(EK.Slot2)) ChangeSlot(2);
            if (Pressed(EK.Slot3)) ChangeSlot(3);
            if (Pressed(EK.Save)) Save();
            if (Pressed(EK.Load)) Load();
            if (Pressed(EK.New)) { level = new CustomLevel { Name = L.F("Mi nivel {0}", slot) }; dirty = true; Say(L.T("Nivel nuevo. ¡A construir!")); }
            if (Pressed(EK.Validate)) Validate(out _);
            if (Pressed(EK.Play)) Play();
            if (Pressed(EK.Back)) { Save(quiet: true); Hide(); onClose?.Invoke(); }
        }

        void SelectTool(int index)
        {
            int n = CustomLevel.Tools.Length;
            tool = ((index % n) + n) % n;
            dirty = true;
        }

        void PaintAt(int x, int y, bool quiet = false)
        {
            char t = CustomLevel.Tools[tool].Key;
            if (level.At(x, y) == t && (!CustomLevel.IsWired(t) || level.WireAt(x, y) == channel)) return;
            if (level.Paint(x, y, t, channel, out string why)) { dirty = true; return; }
            if (!quiet || why != null) Say("<color=#EE6C2F>" + L.T(why) + "</color>");
        }

        // ---------- Comprobar y probar ----------
        // Usa el simulador de los niveles del juego. Se puede probar aunque tenga avisos: es tu nivel.
        bool Validate(out LevelDefinition def)
        {
            def = level.ToDefinition();
            ValidationReport r = LevelValidator.Validate(def, checkNecessity: false);
            bool playable = r.Model != null && r.Model.Errors.Count == 0;
            bool solved = r.Result != null && r.Result.Solved;
            string first = r.Errors.Count > 0 ? r.Errors[0] : r.Warnings.Count > 0 ? r.Warnings[0] : "";
            if (solved && r.Errors.Count == 0)
                Say("<color=#62B56B>" + L.F("¡Se puede terminar! El simulador lo resuelve en {0} pasos.", r.Result.Solution.Count) + "</color>"
                    + (first.Length > 0 ? "\n" + L.T("Aviso:") + " " + first : ""));
            else if (solved)
                Say("<color=#FFD34E>" + L.T("Se puede terminar, pero:") + "</color> " + first);
            else if (playable)
                Say("<color=#EE6C2F>" + L.T("El simulador no encuentra cómo terminarlo.") + "</color> " + first);
            else
                Say("<color=#EE6C2F>" + L.T("El nivel tiene errores:") + "</color> " + first);
            GameAudio.Play(solved ? "carga" : "error");
            return playable;
        }

        void Play()
        {
            if (!Validate(out LevelDefinition def)) return;
            Save(quiet: true);
            Hide();
            onPlay?.Invoke(def);
        }

        // ---------- Guardar y cargar ----------
        static string Folder => Path.Combine(Application.persistentDataPath, "niveles");
        static string PathOf(int s) => Path.Combine(Folder, "nivel_" + Mathf.Clamp(s, 1, 3) + ".txt");   // el nombre nunca viene del jugador

        void ChangeSlot(int s)
        {
            Save(quiet: true);
            slot = s;
            level = LoadSlot(s, out string err) ?? new CustomLevel { Name = L.F("Mi nivel {0}", s) };
            dirty = true;
            Say(L.F("Ranura {0}", s) + (err != null ? " · " + L.T(err) : ""));
        }

        // En la versión web no hay carpetas de verdad: los niveles se guardan en PlayerPrefs (como la partida).
        static bool UsePrefs => Application.platform == RuntimePlatform.WebGLPlayer;
        static string PrefsKey(int s) => "edm_nivel_" + Mathf.Clamp(s, 1, 3);

        void Save(bool quiet = false)
        {
            try
            {
                if (UsePrefs) { PlayerPrefs.SetString(PrefsKey(slot), level.ToText()); PlayerPrefs.Save(); }
                else
                {
                    Directory.CreateDirectory(Folder);
                    File.WriteAllText(PathOf(slot), level.ToText());
                }
                if (!quiet) { Say("<color=#62B56B>" + L.F("Guardado en la ranura {0}.", slot) + "</color>"); GameAudio.Play("carga"); }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Editor de niveles: no se pudo guardar: " + e.Message);
                if (!quiet) Say("<color=#EE6C2F>" + L.T("No se ha podido guardar.") + "</color>");
            }
        }

        void Load()
        {
            CustomLevel l = LoadSlot(slot, out string err);
            if (l != null) { level = l; dirty = true; Say(L.F("Cargado de la ranura {0}.", slot)); }
            else Say("<color=#EE6C2F>" + L.T(err ?? "No hay nada guardado en esta ranura.") + "</color>");
        }

        CustomLevel LoadSlot(int s, out string error)
        {
            error = null;
            string path = PathOf(s);
            try
            {
                if (UsePrefs)
                {
                    string saved = PlayerPrefs.GetString(PrefsKey(s), "");
                    if (saved.Length == 0) { error = "No hay nada guardado en esta ranura."; return null; }
                    return CustomLevel.TryParse(saved, out CustomLevel p, out error) ? p : null;
                }
                if (!File.Exists(path)) { error = "No hay nada guardado en esta ranura."; return null; }
                if (new FileInfo(path).Length > CustomLevel.MaxFileChars * 2) { error = "El archivo es demasiado grande."; return null; }
                return CustomLevel.TryParse(File.ReadAllText(path), out CustomLevel l, out error) ? l : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Editor de niveles: no se pudo leer: " + e.Message);
                error = "No se ha podido leer el archivo.";
                return null;
            }
        }

        // ---------- Dibujo ----------
        void Redraw()
        {
            dirty = false;
            int w = level.Width, h = CustomLevel.Rows;
            if (texture == null || texture.width != w)
            {
                if (texture != null) Destroy(texture);
                texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                grid.texture = texture;
            }
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[(h - 1 - y) * w + x] = ColorOf(level.At(x, y), level.WireAt(x, y), x, y);
            texture.SetPixels32(pixels);
            texture.Apply();

            cell = Mathf.Floor(Mathf.Min(GridMaxWidth / w, GridMaxHeight / h) * 2f) / 2f;
            grid.rectTransform.sizeDelta = new Vector2(w * cell, h * cell);
            cursor.sizeDelta = Vector2.one * cell;

            var t = CustomLevel.Tools[tool];
            string chan = CustomLevel.IsWired(t.Key)
                ? "   " + L.T("Canal:") + " <color=#" + ColorUtility.ToHtmlStringRGB(ChannelColors[channel - 'a']) + ">" + char.ToUpper(channel) + "</color> (C)"
                : "";
            toolText.text = L.T("Herramienta:") + " <color=#FFD34E>" + L.T(t.Value) + "</color> (Tab)" + chan;
            title.text = L.T("EDITOR DE NIVELES") + "  ·  " + level.Name + "  ·  " + L.F("Ranura {0}", slot);
            keys.text = L.T("Clic: pintar · Clic derecho: borrar · Rueda/Tab: herramienta · C: canal · Z: mundo · +/-: ancho") + "\n"
                + L.T("V: comprobar · P: probar · 1 2 3: ranura · G: guardar · L: cargar · N: nuevo · Esc: salir");
        }

        void PlaceCursor()
        {
            int w = level.Width, h = CustomLevel.Rows;
            cursor.anchoredPosition = new Vector2((cx + 0.5f - w / 2f) * cell, (h / 2f - cy - 0.5f) * cell);
            char c = level.At(cx, cy);
            char wire = level.WireAt(cx, cy);
            string what = c == '.' ? L.T("vacío") : L.T(NameOf(c));
            cellText.text = L.F("Columna {0}, fila {1}: {2}", cx + 1, cy + 1, what) + (CustomLevel.IsChannel(wire) ? " · " + L.T("canal") + " " + char.ToUpper(wire) : "");
        }

        static string NameOf(char c)
        {
            string n = CustomLevel.ToolName(c);
            return n == "?" ? c.ToString() : n;
        }

        bool PointerCell(out int x, out int y)
        {
            x = y = 0;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(grid.rectTransform, MenuInput.PointerPosition(), null, out Vector2 local)) return false;
            Vector2 size = grid.rectTransform.sizeDelta;
            float fx = (local.x + size.x / 2f) / cell, fy = (size.y / 2f - local.y) / cell;
            if (fx < 0f || fy < 0f) return false;
            x = (int)fx; y = (int)fy;
            if (!level.Inside(x, y)) return false;
            bool changed = PointerChangedCell(x, y);
            return changed || MouseHeld(0) || MouseHeld(1);
        }

        // El cursor del teclado no salta al ratón si el ratón está quieto.
        int lastMouseX = -1, lastMouseY = -1;
        bool PointerChangedCell(int x, int y)
        {
            bool changed = x != lastMouseX || y != lastMouseY;
            lastMouseX = x; lastMouseY = y;
            return changed;
        }

        Color32 ColorOf(char c, char wire, int x, int y)
        {
            if (CustomLevel.IsChannel(wire))
            {
                Color32 k = ChannelColors[wire - 'a'];
                return c == LevelLegend.Door ? new Color32((byte)(k.r * 0.6f), (byte)(k.g * 0.6f), (byte)(k.b * 0.6f), 255) : k;
            }
            switch (c)
            {
                case '.': return y < 12 ? new Color32(0x2B, 0x52, 0x6E, 255) : new Color32(0x14, 0x22, 0x2C, 255);
                case '#': return new Color32(0x6B, 0x47, 0x2D, 255);
                case '=': return new Color32(0x4E, 0x9A, 0x48, 255);
                case 'R': return new Color32(0x4B, 0x52, 0x5A, 255);
                case 'r': return new Color32(0x6E, 0x76, 0x80, 255);
                case 'B': return new Color32(0x8A, 0x7A, 0x60, 255);
                case '-': return new Color32(0xB0, 0x82, 0x4E, 255);
                case 'e': return new Color32(0xC8, 0x9A, 0x5A, 255);
                case '^': return new Color32(0xD8, 0xDE, 0xE4, 255);
                case 'X': return new Color32(0xA0, 0x6A, 0x32, 255);
                case 'A': return new Color32(0x9A, 0xA8, 0xB4, 255);
                case 'O': return new Color32(0xFF, 0xD3, 0x4E, 255);
                case 'C': return new Color32(0xFF, 0x8A, 0x2A, 255);
                case 'c': return new Color32(0x5A, 0xE0, 0xF0, 255);
                case 'q': return new Color32(0x7C, 0xE0, 0x5A, 255);
                case 'u': return new Color32(0x8E, 0x62, 0x3A, 255);
                case 'i': return new Color32(0xB4, 0xC0, 0xCC, 255);
                case 'x': case 'l': case 'j': case 'y': return new Color32(0xE0, 0x3A, 0x30, 255);
                case 'N': return new Color32(0x62, 0xB5, 0x6B, 255);
                case 'V': return new Color32(0x56, 0xB4, 0xE9, 255);
                case 'E': return new Color32(0xFF, 0xFF, 0xFF, 255);
                default: return new Color32(0xFF, 0x00, 0xFF, 255);
            }
        }

        // ---------- Teclas (Input System nuevo y antiguo) ----------
        enum EK { Tab, Shift, Channel, Zone, Wider, Narrower, Left, Right, Up, Down, Paint, Erase, Slot1, Slot2, Slot3, Save, Load, New, Validate, Play, Back }

#if ENABLE_INPUT_SYSTEM
        static Key KeyOf(EK k)
        {
            switch (k)
            {
                case EK.Tab: return Key.Tab;
                case EK.Shift: return Key.LeftShift;
                case EK.Channel: return Key.C;
                case EK.Zone: return Key.Z;
                case EK.Wider: return Key.Equals;
                case EK.Narrower: return Key.Minus;
                case EK.Left: return Key.LeftArrow;
                case EK.Right: return Key.RightArrow;
                case EK.Up: return Key.UpArrow;
                case EK.Down: return Key.DownArrow;
                case EK.Paint: return Key.Space;
                case EK.Erase: return Key.Backspace;
                case EK.Slot1: return Key.Digit1;
                case EK.Slot2: return Key.Digit2;
                case EK.Slot3: return Key.Digit3;
                case EK.Save: return Key.G;
                case EK.Load: return Key.L;
                case EK.New: return Key.N;
                case EK.Validate: return Key.V;
                case EK.Play: return Key.P;
                default: return Key.Escape;
            }
        }

        static bool Pressed(EK k) => Keyboard.current != null && Keyboard.current[KeyOf(k)].wasPressedThisFrame;
        static bool Held(EK k) => Keyboard.current != null && Keyboard.current[KeyOf(k)].isPressed;
        static bool MouseHeld(int b) => Mouse.current != null && (b == 0 ? Mouse.current.leftButton : Mouse.current.rightButton).isPressed;
#else
        static KeyCode KeyOf(EK k)
        {
            switch (k)
            {
                case EK.Tab: return KeyCode.Tab;
                case EK.Shift: return KeyCode.LeftShift;
                case EK.Channel: return KeyCode.C;
                case EK.Zone: return KeyCode.Z;
                case EK.Wider: return KeyCode.Equals;
                case EK.Narrower: return KeyCode.Minus;
                case EK.Left: return KeyCode.LeftArrow;
                case EK.Right: return KeyCode.RightArrow;
                case EK.Up: return KeyCode.UpArrow;
                case EK.Down: return KeyCode.DownArrow;
                case EK.Paint: return KeyCode.Space;
                case EK.Erase: return KeyCode.Backspace;
                case EK.Slot1: return KeyCode.Alpha1;
                case EK.Slot2: return KeyCode.Alpha2;
                case EK.Slot3: return KeyCode.Alpha3;
                case EK.Save: return KeyCode.G;
                case EK.Load: return KeyCode.L;
                case EK.New: return KeyCode.N;
                case EK.Validate: return KeyCode.V;
                case EK.Play: return KeyCode.P;
                default: return KeyCode.Escape;
            }
        }

        static bool Pressed(EK k) => Input.GetKeyDown(KeyOf(k));
        static bool Held(EK k) => Input.GetKey(KeyOf(k));
        static bool MouseHeld(int b) => Input.GetMouseButton(b);
#endif
        static float Scroll() => MenuInput.Scroll();
    }
}
