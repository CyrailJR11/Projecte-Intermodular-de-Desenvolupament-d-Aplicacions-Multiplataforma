using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using EntreDosMons.UI;

namespace EntreDosMons.Puzzles
{
    // La "pestaña" que se abre en pantalla al usar una consola de puzle (o al leer una pista o una página).
    // Mientras está abierta el juego se pausa (Time.timeScale = 0) y todo va con tiempo real.
    //   Teclado: flechas/WASD mueven el cursor · Intro/Espacio/E pulsan · en las ruedas arriba/abajo cambian el número
    //   Ratón: clic en una casilla (clic derecho o rueda del ratón = girar al revés) · H: pista · Esc: salir
    // Al salir sin resolverlo, el puzle se queda como estaba (se puede volver luego).
    public class PuzzleWindow : MonoBehaviour
    {
        static PuzzleWindow instance;
        public static bool IsOpen => instance != null && instance.open;
        // Fotograma en el que se cerró (para que el mismo Esc no abra también el menú de pausa).
        public static int ClosedFrame { get; private set; } = -1;

        class CellView
        {
            public RectTransform rect;
            public Image cursor, back;
            public Text label;
            public Image[] pipes;   // arriba, derecha, abajo, izquierda
            public Image hub;
        }

        RectTransform panel, grid;
        Text title, story, instructions, status, footer, hintText, body;
        readonly List<CellView> cells = new List<CellView>();
        readonly List<Image> markers = new List<Image>();
        PuzzleBase puzzle;
        Action onSolved, onClosed;
        bool open, textMode, solvedShown;
        int cx, cy, openedFrame;
        float openTime, solvedTimer;
        float previousTimeScale = 1f;

        // ---------- Abrir ----------
        public static void OpenPuzzle(string windowTitle, string windowStory, PuzzleBase logic, Action solved, Action closed = null)
        {
            PuzzleWindow w = Get();
            w.Show(windowTitle, windowStory, false);
            w.puzzle = logic;
            w.onSolved = solved;
            w.onClosed = closed;
            w.cx = 0;
            w.cy = 0;
            w.solvedShown = false;
            w.BuildGrid();
            w.Refresh();
        }

        // Pista del otro mundo o página del cuaderno: solo texto.
        public static void OpenText(string windowTitle, string text, Action closed = null)
        {
            PuzzleWindow w = Get();
            w.Show(windowTitle, "", true);
            w.puzzle = null;
            w.onSolved = null;
            w.onClosed = closed;
            w.body.text = text;
            w.ClearGrid();
            w.Refresh();
        }

        static PuzzleWindow Get()
        {
            if (instance == null)
            {
                var go = new GameObject("Ventana de puzle");
                instance = go.AddComponent<PuzzleWindow>();
                instance.Build();
            }
            return instance;
        }

        void Show(string windowTitle, string windowStory, bool asText)
        {
            if (!open) previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            open = true;
            textMode = asText;
            openedFrame = Time.frameCount;
            openTime = Time.unscaledTime;
            solvedTimer = 0f;
            Time.timeScale = 0f;
            panel.gameObject.SetActive(true);
            transform.GetChild(0).gameObject.SetActive(true);
            title.text = windowTitle.ToUpperInvariant();
            // Press Start 2P es ancha (1 letra = 1 em): los títulos largos bajan de tamaño para no salirse de la ventana.
            title.fontSize = title.text.Length <= 28 ? 16 : title.text.Length <= 38 ? 12 : 8;
            story.text = windowStory;
            body.gameObject.SetActive(asText);
            instructions.gameObject.SetActive(!asText);
            status.gameObject.SetActive(!asText);
            hintText.text = "";
            hintShown = false;
            GameAudio.Play("linterna", 0.5f);
        }

        public static void Close()
        {
            if (instance == null || !instance.open) return;
            instance.open = false;
            instance.panel.gameObject.SetActive(false);
            instance.transform.GetChild(0).gameObject.SetActive(false);
            Time.timeScale = instance.previousTimeScale;
            ClosedFrame = Time.frameCount;
            Action closed = instance.onClosed;
            instance.onClosed = null;
            closed?.Invoke();
        }

        // ---------- Construcción ----------
        void Build()
        {
            UIKit.MakeCanvas(gameObject, 60);
            Image dim = UIKit.Fill("Oscurecer", transform, UIKit.WithAlpha(UIKit.Night, 0.82f));
            dim.transform.SetAsFirstSibling();

            panel = UIKit.Panel("Ventana", transform, UIKit.Center, Vector2.zero, new Vector2(480f, 320f), UIKit.Sky, UIKit.Deep);
            title = UIKit.Text("Titulo", panel, "", GameFonts.Pixel, 16, TextAnchor.MiddleCenter, UIKit.Gold, UIKit.Top, new Vector2(0f, -18f), new Vector2(460f, 20f));
            // La historia puede ocupar dos líneas: tiene sitio de sobra antes de las instrucciones.
            story = UIKit.Text("Historia", panel, "", GameFonts.Body, 12, TextAnchor.MiddleCenter, UIKit.Mist, UIKit.Top, new Vector2(0f, -34f), new Vector2(450f, 30f), true);
            instructions = UIKit.Text("Instrucciones", panel, "", GameFonts.Bold, 12, TextAnchor.UpperCenter, UIKit.Ink, UIKit.Top, new Vector2(0f, -66f), new Vector2(450f, 30f), true);
            body = UIKit.Text("Texto", panel, "", GameFonts.Bold, 16, TextAnchor.MiddleCenter, UIKit.Ink, UIKit.Center, new Vector2(0f, 0f), new Vector2(420f, 180f), true);
            grid = UIKit.Rect("Casillas", panel, UIKit.Center, new Vector2(0f, -20f), new Vector2(300f, 150f));
            status = UIKit.Text("Estado", panel, "", GameFonts.Bold, 12, TextAnchor.MiddleCenter, UIKit.Gold, UIKit.Bottom, new Vector2(0f, 40f), new Vector2(450f, 16f));
            hintText = UIKit.Text("Pista", panel, "", GameFonts.Bold, 12, TextAnchor.MiddleCenter, UIKit.Green, UIKit.Bottom, new Vector2(0f, 24f), new Vector2(450f, 16f), true);
            footer = UIKit.Text("Teclas", panel, "", GameFonts.Body, 10, TextAnchor.MiddleCenter, UIKit.Mist, UIKit.Bottom, new Vector2(0f, 9f), new Vector2(460f, 12f));
            panel.gameObject.SetActive(false);
            dim.gameObject.SetActive(false);
        }

        void ClearGrid()
        {
            foreach (CellView c in cells) Destroy(c.rect.gameObject);
            cells.Clear();
            foreach (Image m in markers) Destroy(m.gameObject);
            markers.Clear();
        }

        void BuildGrid()
        {
            ClearGrid();
            int cols = puzzle.Columns, rows = puzzle.Rows;
            float size = Mathf.Floor(Mathf.Min(40f, 280f / cols, 140f / rows));
            float gap = 4f;
            float w = cols * size + (cols - 1) * gap, h = rows * size + (rows - 1) * gap;
            grid.sizeDelta = new Vector2(w, h);
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    var view = new CellView();
                    Vector2 pos = new Vector2(-w / 2f + size / 2f + x * (size + gap), h / 2f - size / 2f - y * (size + gap));
                    view.cursor = UIKit.Image("Casilla " + x + "," + y, grid, UIKit.Gold, UIKit.Center, pos, new Vector2(size + 4f, size + 4f));
                    view.rect = view.cursor.rectTransform;
                    view.back = UIKit.Image("Fondo", view.rect, UIKit.Slate, UIKit.Center, Vector2.zero, new Vector2(size, size));
                    float t = Mathf.Max(4f, Mathf.Round(size * 0.26f));
                    view.pipes = new Image[4];
                    Vector2[] dirs = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
                    for (int d = 0; d < 4; d++)
                    {
                        bool vertical = d % 2 == 0;
                        Vector2 sz = vertical ? new Vector2(t, size / 2f + t / 2f) : new Vector2(size / 2f + t / 2f, t);
                        view.pipes[d] = UIKit.Image("Tubo", view.rect, UIKit.Mist, UIKit.Center, dirs[d] * (size / 4f - t / 4f), sz);
                    }
                    view.hub = UIKit.Image("Centro", view.rect, UIKit.Mist, UIKit.Center, Vector2.zero, new Vector2(t, t));
                    int fontSize = size >= 32f ? 16 : 8;
                    view.label = UIKit.Text("Numero", view.rect, "", GameFonts.Pixel, fontSize, TextAnchor.MiddleCenter, UIKit.Ink, UIKit.Center, new Vector2(1f, 0f), new Vector2(size, size));
                    cells.Add(view);
                }

            // Tuberías y espejos: flechas de entrada y salida (cualquier puzle con IEntryExit).
            if (puzzle is IEntryExit ends)
            {
                float yIn = h / 2f - size / 2f - ends.EntryRow * (size + gap);
                float yOut = h / 2f - size / 2f - ends.ExitRow * (size + gap);
                markers.Add(UIKit.Image("Entrada", grid, UIKit.Sky, UIKit.Center, new Vector2(-w / 2f - 10f, yIn), new Vector2(14f, size * 0.26f)));
                markers.Add(UIKit.Image("Salida", grid, UIKit.Green, UIKit.Center, new Vector2(w / 2f + 10f, yOut), new Vector2(14f, size * 0.26f)));
            }
        }

        // ---------- Cada fotograma (tiempo real) ----------
        void Update()
        {
            if (!open) return;
            if (puzzle != null) puzzle.Tick(Time.unscaledDeltaTime);
            if (Time.frameCount != openedFrame) HandleInput();
            if (!open) return;

            if (puzzle != null && puzzle.IsSolved)
            {
                if (!solvedShown)
                {
                    solvedShown = true;
                    GameAudio.Play("carga");
                    onSolved?.Invoke();
                }
                solvedTimer += Time.unscaledDeltaTime;
                if (solvedTimer > 1.2f) { Close(); return; }
            }
            Refresh();
        }

        void HandleInput()
        {
            if (textMode)
            {
                if (MenuInput.Back() || MenuInput.Confirm() || MenuInput.LeftClick()) Close();
                return;
            }
            if (MenuInput.Back()) { Close(); return; }
            if (puzzle.IsSolved) return;

            bool dials = puzzle.UsesDials;
            int cols = puzzle.Columns, rows = puzzle.Rows;
            if (MenuInput.Left()) Move(-1, 0);
            if (MenuInput.Right()) Move(1, 0);
            if (dials && rows == 1)
            {
                if (MenuInput.Up()) Adjust(cx, cy, 1);
                if (MenuInput.Down()) Adjust(cx, cy, -1);
            }
            else
            {
                if (MenuInput.Up()) Move(0, -1);
                if (MenuInput.Down()) Move(0, 1);
            }
            if (MenuInput.Confirm()) Press(cx, cy);
            if (MenuInput.Hint()) ShowHint();

            // Ratón: el cursor sigue al ratón y el clic pulsa.
            bool moved = MenuInput.PointerMoved();
            for (int i = 0; i < cells.Count; i++)
            {
                if (!UIKit.PointerOver(cells[i].rect)) continue;
                int x = i % cols, y = i / cols;
                if (moved) { cx = x; cy = y; }
                if (MenuInput.LeftClick()) { cx = x; cy = y; if (dials) Adjust(x, y, 1, true); else Press(x, y); }
                else if (MenuInput.RightClick() && dials) { cx = x; cy = y; Adjust(x, y, -1); }
                float wheel = MenuInput.Scroll();
                if (dials && Mathf.Abs(wheel) > 0.01f) { cx = x; cy = y; Adjust(x, y, wheel > 0f ? 1 : -1); }
            }
        }

        void Move(int dx, int dy)
        {
            cx = Mathf.Clamp(cx + dx, 0, puzzle.Columns - 1);
            cy = Mathf.Clamp(cy + dy, 0, puzzle.Rows - 1);
        }

        void Press(int x, int y)
        {
            if (!puzzle.AcceptsInput) return;
            puzzle.Press(x, y);
            GameAudio.Play("palanca", 0.35f);
        }

        // En el candado, un clic en "OK" prueba el código en lugar de girar.
        void Adjust(int x, int y, int delta, bool click = false)
        {
            if (!puzzle.AcceptsInput) return;
            if (click && puzzle is CodeLockPuzzle && x == puzzle.Columns - 1) puzzle.Press(x, y);
            else puzzle.Adjust(x, y, delta);
            GameAudio.Play("palanca", 0.3f);
        }

        float HintWait
        {
            get
            {
                float delay = GameSettings.HintDelay;
                if (delay < 0f) return -1f;
                return Mathf.Max(0f, delay - (Time.unscaledTime - openTime));
            }
        }

        void ShowHint()
        {
            float wait = HintWait;
            if (wait < 0f) { hintText.text = L.T("En Difícil no hay pistas. ¡Tú puedes!"); return; }
            if (wait > 0f) { hintText.text = L.T("La pista estará lista en ") + Mathf.CeilToInt(wait) + L.T(" s."); return; }
            if (!hintShown) { hintShown = true; LevelRun.AddHint(); }   // cuenta para el logro "Sin pistas"
            hintText.text = puzzle.Hint();
        }

        bool hintShown;

        // ---------- Dibujar ----------
        void Refresh()
        {
            if (textMode)
            {
                footer.text = L.T("Intro, E o Esc: cerrar");
                return;
            }
            instructions.text = puzzle.Instructions;
            status.text = puzzle.Status;
            bool dials = puzzle.UsesDials && puzzle.Rows == 1;
            float wait = HintWait;
            string hint = wait < 0f ? "" : wait > 0f ? L.T("  ·  Pista en ") + Mathf.CeilToInt(wait) + L.T(" s") : L.T("  ·  H: pista");
            footer.text = (dials ? L.T("Izq./der.: elegir  ·  Arriba/abajo: girar  ·  Intro: pulsar") : L.T("Flechas: moverse  ·  Intro o clic: pulsar"))
                + hint + L.T("  ·  Esc: salir");

            int cols = puzzle.Columns;
            for (int i = 0; i < cells.Count; i++)
            {
                int x = i % cols, y = i / cols;
                PuzzleCell c = puzzle.Cell(x, y);
                CellView v = cells[i];
                bool selected = x == cx && y == cy && !puzzle.IsSolved;
                v.cursor.color = selected ? UIKit.Gold : UIKit.WithAlpha(UIKit.Night, 0f);
                v.back.color = c.Hidden ? UIKit.WithAlpha(UIKit.Night, 0.6f) : ToneColor(c.Tone);
                v.label.text = c.Text ?? "";
                v.label.color = c.Tone == CellTone.Encendido || c.Tone == CellTone.Boton ? UIKit.Night : UIKit.Ink;
                bool hasPipes = c.Pipes != 0;
                Color pipe = c.Flow ? (c.Laser ? UIKit.Gold : UIKit.Sky) : UIKit.Mist;
                for (int d = 0; d < 4; d++)
                {
                    v.pipes[d].enabled = (c.Pipes & (1 << d)) != 0;
                    v.pipes[d].color = pipe;
                }
                v.hub.enabled = hasPipes;
                v.hub.color = pipe;
                if (hasPipes && !c.Laser) v.back.color = UIKit.Night;
            }
        }

        static Color ToneColor(CellTone tone)
        {
            switch (tone)
            {
                case CellTone.Encendido: return UIKit.Gold;
                case CellTone.Acento: return UIKit.Steel;
                case CellTone.Correcto: return UIKit.Green;
                case CellTone.Error: return UIKit.Orange;
                case CellTone.Boton: return UIKit.Sky;
                case CellTone.Vacio: return UIKit.Night;
                default: return UIKit.Slate;
            }
        }

        void OnDestroy()
        {
            if (instance == this && open) Time.timeScale = previousTimeScale;
            if (instance == this) instance = null;
        }
    }
}
