using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using EntreDosMons.Dialogue;
using EntreDosMons.Levels;
using EntreDosMons.Mechanics;
using EntreDosMons.Puzzles;

namespace EntreDosMons.UI
{
    // ================================================================================================
    // Menús del juego, todos hechos por código (no hay que montar nada en la escena):
    //   Título → Continuar · Nueva partida (elige dificultad) · Capítulos · Opciones · Cuaderno · Créditos · Salir
    //   Pausa (Esc o P) → Continuar · Reiniciar nivel · Opciones · Cuaderno · Menú principal · Salir
    //   Final → escenas finales, estadísticas de la partida y créditos
    // Una sola máquina de estados (State) decide qué se ve. En los menús el juego está parado (timeScale = 0)
    // y todo usa tiempo real. Se maneja con teclado (flechas + Intro + Esc), mando o ratón.
    // ================================================================================================
    public class GameFlow : MonoBehaviour
    {
        public enum State { Title, Playing, Paused, Ending }

        public static GameFlow Instance { get; private set; }
        public State Current { get; private set; } = State.Title;

        // Lo llama el LevelBuilder en Start.
        public static GameFlow Ensure(LevelBuilder builder)
        {
            if (Instance == null) Instance = new GameObject("Menus").AddComponent<GameFlow>();
            Instance.builder = builder;
            Instance.ShowTitle();
            return Instance;
        }

        // ---------- Una opción de un menú ----------
        class Item
        {
            public string label;
            public Func<string> value;        // texto de la derecha (opciones): "< Normal >"
            public Action confirm;            // Intro o clic
            public Action<int> adjust;        // izquierda/derecha (opciones)
            public Func<bool> enabled;        // gris si no se puede
            public Func<string> help;         // texto de ayuda abajo cuando está seleccionada
            public Text text;
            public RectTransform rect;
        }

        LevelBuilder builder;
        RectTransform root, menuBox, titleBox;
        Image dim, fade;
        Text bigTitle, subtitle, heading, body, help, prompt;
        readonly List<Item> items = new List<Item>();
        int selected;
        Action onBack;
        int openedFrame;
        float saveTimer;
        bool busy;              // durante un fundido no se aceptan teclas
        string screenName = "";

        // ================================================================================================
        // Construcción
        // ================================================================================================
        void Awake()
        {
            Instance = this;
            SaveSystem.Load();
            GameAudio.volume = GameSettings.Volume;
            Build();
            LevelBuilder.GameFinished += OnGameFinished;
            LevelBuilder.LevelCompleted += ShowResults;
        }

        void OnDestroy()
        {
            LevelBuilder.GameFinished -= OnGameFinished;
            LevelBuilder.LevelCompleted -= ShowResults;
            if (Instance == this) { Instance = null; Time.timeScale = 1f; }
        }

        void Build()
        {
            UIKit.MakeCanvas(gameObject, 80);
            root = UIKit.Stretch("Pantalla", transform);
            dim = UIKit.Fill("Fondo oscuro", root, UIKit.WithAlpha(UIKit.Night, 0.72f));

            titleBox = UIKit.Rect("Titulo", root, UIKit.Top, new Vector2(0f, -38f), new Vector2(600f, 80f));
            bigTitle = UIKit.Text("Nombre", titleBox, "ENTRE DOS MONS", GameFonts.Pixel, 32, TextAnchor.MiddleCenter, UIKit.Gold,
                UIKit.Top, Vector2.zero, new Vector2(600f, 40f));
            subtitle = UIKit.Text("Subtitulo", titleBox, "Un puzle para dos mundos", GameFonts.Bold, 14, TextAnchor.MiddleCenter, UIKit.Mist,
                UIKit.Top, new Vector2(0f, -44f), new Vector2(600f, 18f));

            heading = UIKit.Text("Encabezado", root, "", GameFonts.Pixel, 16, TextAnchor.MiddleCenter, UIKit.Gold,
                UIKit.Top, new Vector2(0f, -30f), new Vector2(600f, 24f));
            body = UIKit.Text("Texto", root, "", GameFonts.Bold, 14, TextAnchor.UpperCenter, UIKit.Ink,
                UIKit.Top, new Vector2(0f, -62f), new Vector2(520f, 170f), true);

            menuBox = UIKit.Rect("Opciones", root, UIKit.Center, new Vector2(0f, -40f), new Vector2(360f, 200f));
            help = UIKit.Text("Ayuda", root, "", GameFonts.Body, 12, TextAnchor.MiddleCenter, UIKit.Mist,
                UIKit.Bottom, new Vector2(0f, 34f), new Vector2(560f, 30f), true);
            prompt = UIKit.Text("Teclas", root, "Flechas: elegir · Intro: aceptar · Esc: volver", GameFonts.Body, 10, TextAnchor.MiddleCenter,
                UIKit.Mist, UIKit.Bottom, new Vector2(0f, 10f), new Vector2(560f, 14f));

            fade = UIKit.Fill("Fundido", transform, UIKit.WithAlpha(UIKit.Night, 0f));
        }

        // ================================================================================================
        // Pantallas
        // ================================================================================================
        void Open(string name, string headingText, string bodyText, bool showTitle, Action back)
        {
            screenName = name;
            root.gameObject.SetActive(true);
            titleBox.gameObject.SetActive(showTitle);
            heading.text = headingText;
            body.text = bodyText;
            body.fontSize = 14;   // las pantallas con mucho texto lo bajan después de Open (ver ShowHowTo)
            onBack = back;
            openedFrame = Time.frameCount;
            ClearItems();
            Time.timeScale = 0f;
        }

        void ClearItems()
        {
            foreach (Item i in items) Destroy(i.rect.gameObject);
            items.Clear();
            selected = 0;
        }

        Item Add(string label, Action confirm, Func<string> help = null, Func<bool> enabled = null)
        {
            var item = new Item { label = label, confirm = confirm, help = help, enabled = enabled };
            items.Add(item);
            return item;
        }

        Item AddOption(string label, Func<string> value, Action<int> adjust, Func<string> help = null)
        {
            var item = Add(label, () => adjust(1), help);
            item.value = value;
            item.adjust = adjust;
            return item;
        }

        // Coloca las opciones una debajo de otra, centradas en menuBox (a partir de y).
        void Layout(float top = 0f)
        {
            float step = items.Count > 9 ? 15f : 22f;   // los capítulos son muchos: más juntos
            float startY = top != 0f ? top : (items.Count - 1) * step / 2f;
            for (int i = 0; i < items.Count; i++)
            {
                Item it = items[i];
                it.rect = UIKit.Rect(it.label, menuBox, UIKit.Center, new Vector2(0f, startY - i * step), new Vector2(360f, 20f));
                it.text = UIKit.Text("Texto", it.rect, it.label, GameFonts.Pixel, 8, TextAnchor.MiddleCenter, UIKit.Ink,
                    UIKit.Center, Vector2.zero, new Vector2(360f, 20f));
            }
            selected = 0;
            while (selected < items.Count - 1 && !IsEnabled(items[selected])) selected++;
            Refresh();
        }

        static bool IsEnabled(Item i) => i.enabled == null || i.enabled();

        void Refresh()
        {
            for (int i = 0; i < items.Count; i++)
            {
                Item it = items[i];
                bool on = i == selected;
                bool en = IsEnabled(it);
                string value = it.value != null ? "  < " + it.value() + " >" : "";
                it.text.text = (on ? "> " : "") + it.label + value + (on ? " <" : "");
                it.text.color = !en ? UIKit.Steel : on ? UIKit.Gold : UIKit.Ink;
            }
            help.text = selected < items.Count && items[selected].help != null ? items[selected].help() : "";
        }

        // ---------- Título ----------
        public void ShowTitle()
        {
            Current = State.Title;
            Open("titulo", "", "", true, null);
            body.text = "";
            Add("Continuar", ContinueGame,
                () => SaveSystem.HasGame ? $"Seguir por: {LevelName(SaveSystem.Data.currentLevel)}" : "",
                () => SaveSystem.HasGame);
            Add("Nueva partida", ShowNewGame, () => "Empezar la historia desde el principio.");
            Add("Capítulos", ShowChapters, () => "Volver a jugar cualquier nivel al que ya hayas llegado.", () => SaveSystem.HasGame);
            Add("Logros", () => ShowAchievements(ShowTitle), () => $"Conseguidos: {Achievements.UnlockedCount}/{Achievements.All.Count}");
            Add("Opciones", () => ShowOptions(ShowTitle), () => "Dificultad, volumen, música y pantalla completa.");
            Add("Cuaderno de papá", () => ShowNotebook(ShowTitle, 0), () => $"Páginas encontradas: {SaveSystem.Data.pages.Count}/{NotebookPages.Total}");
            Add("Cómo se juega", () => ShowHowTo(ShowTitle), () => "Controles y objetos.");
            Add("Créditos", () => ShowCredits(ShowTitle), () => "Quién ha hecho el juego.");
            Add("Salir", Quit, () => "Cerrar el juego.");
            Layout();
        }

        void ShowNewGame()
        {
            Open("dificultad", "NUEVA PARTIDA", "Elige la dificultad. Se puede cambiar luego en Opciones.", false, ShowTitle);
            foreach (Difficulty d in new[] { Difficulty.Facil, Difficulty.Normal, Difficulty.Dificil })
            {
                Difficulty diff = d;
                Add(GameSettings.Name(diff), () => ConfirmNewGame(diff), () => GameSettings.Description(diff));
            }
            Add("Volver", ShowTitle);
            Layout();
            selected = 1;   // Normal
            Refresh();
        }

        // Si ya hay una partida empezada, se pregunta antes de borrarla (se perderían el nivel y las páginas).
        void ConfirmNewGame(Difficulty d)
        {
            if (!SaveSystem.HasGame) { StartNewGame(d); return; }
            ShowConfirm("Ya tienes una partida empezada. Si empiezas otra, se pierden el nivel al que habías llegado y las páginas del cuaderno (las medallas y los logros se quedan).",
                () => StartNewGame(d), ShowNewGame);
        }

        void StartNewGame(Difficulty d)
        {
            GameSettings.Difficulty = d;
            SaveSystem.NewGame();
            if (DialogueManager.Instance != null) DialogueManager.Instance.ResetAll();
            Play(0);
        }

        void ContinueGame()
        {
            if (!SaveSystem.HasGame) return;
            Play(Mathf.Clamp(SaveSystem.Data.currentLevel, 0, LevelLibrary.Levels.Length - 1));
        }

        void ShowChapters()
        {
            Open("capitulos", "CAPÍTULOS", "", false, ShowTitle);
            int unlocked = SaveSystem.Data.unlockedLevel;
            for (int i = 0; i < LevelLibrary.Levels.Length; i++)
            {
                int level = i;
                bool open = level <= unlocked;
                LevelRecord rec = SaveSystem.Record(level);
                string medal = rec.medal != Medal.Ninguna ? $"  <color={LevelRun.MedalColor(rec.medal)}>[{LevelRun.MedalName(rec.medal)}]</color>" : "";
                Add(open ? Short(LevelLibrary.Levels[level].Name) + medal : "· · ·", () => { if (open) Play(level); },
                    () => !open ? "Todavía no has llegado aquí." : LevelLibrary.Levels[level].Name +
                        (rec.bestTime >= 0f ? $" · Medalla: {LevelRun.MedalName(rec.medal)} · Mejor tiempo: {SaveSystem.FormatTime(rec.bestTime)}"
                                            : $" · Tiempo para el oro: {SaveSystem.FormatTime(LevelRun.ParTime(level))}"), () => open);
            }
            Add("Volver", ShowTitle);
            Layout(120f);
        }

        // ---------- Opciones ----------
        void ShowOptions(Action back)
        {
            Open("opciones", "OPCIONES", "", false, back);
            AddOption("Dificultad", () => GameSettings.Name(GameSettings.Difficulty), dir =>
            {
                int d = ((int)GameSettings.Difficulty + dir + 3) % 3;
                GameSettings.Difficulty = (Difficulty)d;
            }, () => GameSettings.Description(GameSettings.Difficulty) + " (Las vidas cambian al empezar el siguiente nivel.)");
            AddOption("Volumen", () => Mathf.RoundToInt(GameSettings.Volume * 10f) * 10 + " %", dir =>
            {
                GameSettings.Volume = Mathf.Clamp01(Mathf.Round(GameSettings.Volume * 10f + dir) / 10f);
                GameAudio.Play("palanca", 0.6f);
            }, () => "Izquierda y derecha para cambiarlo.");
            AddOption("Música", () => Mathf.RoundToInt(GameSettings.MusicVolume * 10f) * 10 + " %", dir =>
                GameSettings.MusicVolume = Mathf.Clamp01(Mathf.Round(GameSettings.MusicVolume * 10f + dir) / 10f),
                () => "Cada mundo tiene su música: una para el bosque de Nil y otra para la estación de Volt.");
            AddOption("Pantalla completa", () => GameSettings.Fullscreen ? "Sí" : "No", dir => GameSettings.Fullscreen = !GameSettings.Fullscreen);
            if (Current == State.Title)
                Add("Borrar partida guardada", () => ShowConfirm("¿Seguro que quieres borrar la partida? Se pierde el progreso y las páginas.",
                    () => { SaveSystem.Delete(); ShowTitle(); }, () => ShowOptions(back)),
                    () => "Empieza de cero.", () => SaveSystem.HasGame);
            Add("Volver", back);
            Layout();
        }

        void ShowConfirm(string question, Action yes, Action no)
        {
            Open("confirmar", "¿SEGURO?", question, false, no);
            Add("No", no);
            Add("Sí", yes);
            Layout();
        }

        // ---------- Cuaderno ----------
        void ShowNotebook(Action back, int page)
        {
            List<string> pages = new List<string>(SaveSystem.Data.pages);
            pages.Sort(string.CompareOrdinal);
            string text;
            if (pages.Count == 0) text = "Todavía no has encontrado ninguna página.\n\nEstán escondidas en cada nivel, casi siempre en sitios difíciles. Búscalas con Nil y con Volt.";
            else
            {
                page = Mathf.Clamp(page, 0, pages.Count - 1);
                int level = NotebookPages.LevelOf(pages[page]);
                text = $"<color=#A8BDC7>Página {page + 1} de {pages.Count} · {LevelName(level)}</color>\n\n{NotebookPages.Text(pages[page])}";
            }
            Open("cuaderno", $"CUADERNO DE PAPÁ  {SaveSystem.Data.pages.Count}/{NotebookPages.Total}", text, false, back);
            int current = page;
            if (pages.Count > 1)
            {
                Add("Página siguiente", () => ShowNotebook(back, (current + 1) % pages.Count));
                Add("Página anterior", () => ShowNotebook(back, (current - 1 + pages.Count) % pages.Count));
            }
            Add("Volver", back);
            Layout(-50f);
        }

        void ShowHowTo(Action back)
        {
            Open("como", "CÓMO SE JUEGA",
                "<b>Tab</b>: cambiar entre Nil y Volt · <b>Flechas/WASD</b>: moverse · <b>Espacio</b>: saltar · <b>E</b>: usar\n" +
                "<b>F</b>: linterna de Volt · <b>Q</b>: botas magnéticas (andar por el techo) · <b>R</b>: reiniciar nivel · <b>Esc</b>: pausa\n\n" +
                "Nil vive en el bosque y Volt en la estación. Ninguno puede entrar en el mundo del otro: se ayudan.\n" +
                "<color=#FFD34E>Consola</color>: abre un puzle en pantalla. Si es difícil, la pista está en el otro mundo.\n" +
                "<color=#FFD34E>Llave</color> abre cerraduras · <color=#62B56B>Fusible</color> enciende cuadros eléctricos (si están en el otro mundo, usa el tubo).\n" +
                "<color=#4B89A6>Tubo neumático</color>: manda un objeto al otro mundo · <color=#F5F0D8>Páginas</color>: la historia de papá.\n" +
                "<color=#EE6C2F>Trampas que matan</color>: sierras, láseres, prensas, llamaradas, estalactitas y puentes que se caen. Mira su ritmo.\n" +
                "<color=#EE6C2F>Escarabajos</color>: sáltales encima · <color=#EE6C2F>Drones</color>: esquívalos · <color=#62B56B>Muelles</color>: lanzan muy alto.\n" +
                "Arriba ves el tiempo y las vidas perdidas: <color=#FFD34E>oro</color> = sin perder vidas y a tiempo · <color=#D7E0E6>plata</color> · <color=#E08A4A>bronce</color>.",
                false, back);
            body.fontSize = 11;   // es el texto más largo: así no pisa el botón "Volver"
            Add("Volver", back);
            Layout(-85f);
        }

        void ShowCredits(Action back)
        {
            Open("creditos", "CRÉDITOS",
                "<color=#FFD34E>ENTRE DOS MONS</color>\n\n" +
                "Diseño, programación y arte\n<b>Carlos Rodriguez</b> · <b>Pablo Abad Ortega</b>\n\n" +
                "PC Pixel Studio\nProyecto Intermodular · Desarrollo de Aplicaciones Multiplataforma\nLa Salle Girona · 2026-2027\n\n" +
                "Tipografías: Press Start 2P (CodeMan38) y Atkinson Hyperlegible (Braille Institute)\nHecho con Unity",
                false, back);
            Add("Volver", back);
            Layout(-80f);
        }

        // ---------- Pausa ----------
        void ShowPause()
        {
            Current = State.Paused;
            Open("pausa", "PAUSA", builder != null ? builder.Current.Name : "", false, Resume);
            body.text = builder != null ? builder.Current.Name + $"\n<size=12><color=#A8BDC7>Dificultad: {GameSettings.Name(GameSettings.Difficulty)} · Este nivel: {SaveSystem.FormatTime(LevelRun.Time)}, {LevelRun.Deaths} vidas perdidas (oro: menos de {SaveSystem.FormatTime(LevelRun.ParTime(LevelRun.Level))} sin perder ninguna)</color></size>" : "";
            Add("Continuar", Resume);
            Add("Reiniciar nivel", () => { Resume(); builder.RestartLevel(); }, () => "El nivel vuelve a empezar (los puzles resueltos también).");
            Add("Opciones", () => ShowOptions(ShowPause));
            Add("Cuaderno de papá", () => ShowNotebook(ShowPause, 0));
            Add("Cómo se juega", () => ShowHowTo(ShowPause));
            Add("Menú principal", () => { SaveSystem.Save(); ShowTitle(); }, () => "Se guarda el nivel en el que estás.");
            Add("Salir del juego", Quit);
            Layout();
        }

        void Resume()
        {
            Current = State.Playing;
            root.gameObject.SetActive(false);
            Time.timeScale = 1f;
        }

        void Play(int level)
        {
            StartCoroutine(FadeThen(() =>
            {
                Time.timeScale = 1f;
                SaveSystem.ReachLevel(level);
                builder.Build(level);
                Current = State.Playing;
                root.gameObject.SetActive(false);
            }));
        }

        // ---------- Resultados del nivel (idea 1: tiempo, muertes y medallas) ----------
        void ShowResults(LevelResult r)
        {
            Current = State.Paused;
            GameAudio.Play("carga");
            string medalColor = LevelRun.MedalColor(r.Medal);
            string next = r.Medal == Medal.Oro ? "<color=#62B56B>¡Perfecto!</color>"
                : r.Deaths > 0 ? "<color=#A8BDC7>Para el oro: sin perder ninguna vida y en menos de " + SaveSystem.FormatTime(r.ParTime) + ".</color>"
                : "<color=#A8BDC7>Para el oro: termínalo en menos de " + SaveSystem.FormatTime(r.ParTime) + ".</color>";
            Open("resultados", "¡NIVEL SUPERADO!",
                LevelName(r.Level) + "\n\n" +
                $"Medalla: <color={medalColor}>{LevelRun.MedalName(r.Medal)}</color>" + (r.NewMedal && r.Medal > Medal.Bronce ? "  <color=#FFD34E>¡NUEVA!</color>" : "") + "\n" +
                $"Tiempo: <color=#FFD34E>{SaveSystem.FormatTime(r.Time)}</color>" + (r.NewBestTime ? "  <color=#FFD34E>¡Récord!</color>" : "") +
                $"  ·  Objetivo: {SaveSystem.FormatTime(r.ParTime)}\n" +
                $"Vidas perdidas: <color=#FFD34E>{r.Deaths}</color>  ·  Pistas: <color=#FFD34E>{r.HintsUsed}</color>\n\n" + next,
                false, null);
            bool last = r.Level + 1 >= LevelLibrary.Levels.Length;
            Add(last ? "Ver el final" : "Siguiente nivel", () =>
            {
                StartCoroutine(FadeThen(() =>
                {
                    Time.timeScale = 1f;
                    Current = State.Playing;
                    root.gameObject.SetActive(false);
                    builder.NextLevel();
                }));
            });
            Add("Repetir este nivel", () => { SaveSystem.ReachLevel(r.Level + (last ? 0 : 1)); Play(r.Level); },
                () => "Vuelve a intentarlo para mejorar la medalla.");
            Add("Menú principal", () => { SaveSystem.ReachLevel(Mathf.Min(r.Level + 1, LevelLibrary.Levels.Length - 1)); ShowTitle(); },
                () => "Se guarda: seguirás por el siguiente nivel.");
            Layout(-40f);   // así "Menú principal" no pisa la línea de teclas
        }

        // ---------- Logros (idea 5) ----------
        void ShowAchievements(Action back)
        {
            Open("logros", "LOGROS", "", false, back);
            var sb = new System.Text.StringBuilder();
            foreach (Achievement a in Achievements.All)
            {
                bool got = a.Unlocked;
                string desc = got || !a.Secret ? a.Description : "Logro secreto.";
                sb.Append(got ? "<color=#FFD34E>[X] " + a.Title + "</color>" : "<color=#4B6374>[  ] " + a.Title + "</color>");
                sb.Append("  <color=#A8BDC7>" + desc + "</color>\n");
            }
            body.text = sb.ToString();
            body.fontSize = 11;
            Add("Volver", back, () => $"Conseguidos: {Achievements.UnlockedCount} de {Achievements.All.Count}.");
            Layout(-75f);    // entre la lista y el texto de ayuda
        }

        // ---------- Final ----------
        void OnGameFinished() => StartCoroutine(Ending());

        IEnumerator Ending()
        {
            Current = State.Ending;
            busy = true;
            SaveSystem.Data.timesFinished++;
            Achievements.OnGameFinished();
            bool secret = NotebookPages.AllFound;
            if (secret) SaveSystem.Data.secretEnding = true;
            SaveSystem.Save();

            yield return FadeTo(1f);
            var backdrop = new GameObject("Final");
            UIKit.MakeCanvas(backdrop, 15);   // por debajo del panel de diálogos (20)
            UIKit.Fill("Cielo", backdrop.transform, UIKit.Night);
            Text caption = UIKit.Text("Escena", backdrop.transform, "", GameFonts.Pixel, 16, TextAnchor.MiddleCenter, UIKit.Gold,
                UIKit.Center, new Vector2(0f, 60f), new Vector2(600f, 60f), true);
            yield return FadeTo(0f);

            DialogueManager dm = DialogueManager.Instance;
            if (dm != null)
            {
                dm.SetFlag("cupula_abierta");
                dm.SetFlag("espejos_alineados");
                var scenes = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("fin_04_encuentro", "El eje central del observatorio"),
                    new KeyValuePair<string, string>("fin_05_floracion", "La planta"),
                    new KeyValuePair<string, string>("fin_06_valle", "El valle"),
                };
                if (secret)
                {
                    scenes.Add(new KeyValuePair<string, string>("epi_01_cuaderno", "Epílogo · El cuaderno"));
                    scenes.Add(new KeyValuePair<string, string>("epi_02_volt_flor", "Epílogo · La flor"));
                }
                foreach (var scene in scenes)
                {
                    caption.text = scene.Value.ToUpperInvariant();
                    if (!dm.Play(scene.Key)) continue;
                    yield return null;
                    while (dm.IsPlaying) yield return null;
                    yield return new WaitForSecondsRealtime(0.5f);
                }
            }
            yield return FadeTo(1f);
            Destroy(backdrop);
            busy = false;
            ShowEndScreen(secret);
            yield return FadeTo(0f);
        }

        void ShowEndScreen(bool secret)
        {
            SaveData d = SaveSystem.Data;
            Open("final", "FIN",
                "Nil y Volt han abierto la cúpula. La luz ha vuelto al valle.\n\n" +
                $"Dificultad: <color=#FFD34E>{GameSettings.Name(GameSettings.Difficulty)}</color>\n" +
                $"Tiempo de juego: <color=#FFD34E>{SaveSystem.FormatTime(d.playSeconds)}</color>\n" +
                $"Puzles resueltos: <color=#FFD34E>{d.puzzlesSolved}</color> · Vidas perdidas: <color=#FFD34E>{d.deaths}</color>\n" +
                $"Páginas del cuaderno: <color=#FFD34E>{d.pages.Count}/{NotebookPages.Total}</color>\n\n" +
                (secret ? "<color=#62B56B>¡Has encontrado todas las páginas y has visto el epílogo!</color>"
                        : "<color=#A8BDC7>Encuentra todas las páginas del cuaderno para ver el epílogo secreto.</color>"),
                false, ShowTitle);
            Add("Ver créditos", () => ShowCredits(() => ShowEndScreen(secret)));
            Add("Menú principal", ShowTitle);
            Layout(-60f);
        }

        // ================================================================================================
        // Cada fotograma
        // ================================================================================================
        void Update()
        {
            if (Current == State.Playing)
            {
                if (Time.timeScale > 0f)
                {
                    SaveSystem.Data.playSeconds += Time.unscaledDeltaTime;
                    saveTimer += Time.unscaledDeltaTime;
                    if (saveTimer > 15f) { saveTimer = 0f; SaveSystem.Save(); }
                }
                bool canPause = !PuzzleWindow.IsOpen && Time.frameCount != PuzzleWindow.ClosedFrame && Time.timeScale > 0f;
                if (canPause && MenuInput.Pause()) { ShowPause(); GameAudio.Play("palanca", 0.5f); }
                return;
            }

            if (!root.gameObject.activeSelf || busy || Time.frameCount == openedFrame) return;
            if (Current == State.Title || Current == State.Paused || Current == State.Ending) HandleMenuInput();
        }

        void HandleMenuInput()
        {
            if (items.Count == 0) return;
            if (MenuInput.Up()) Move(-1);
            if (MenuInput.Down()) Move(1);
            Item it = items[selected];
            if (it.adjust != null && MenuInput.Left()) { it.adjust(-1); Refresh(); }
            if (it.adjust != null && MenuInput.Right()) { it.adjust(1); Refresh(); }

            bool moved = MenuInput.PointerMoved();
            for (int i = 0; i < items.Count; i++)
            {
                if (!UIKit.PointerOver(items[i].rect)) continue;
                if (moved && i != selected && IsEnabled(items[i])) { selected = i; Refresh(); }
                if (MenuInput.LeftClick() && IsEnabled(items[i])) { selected = i; Confirm(); return; }
                if (MenuInput.RightClick() && items[i].adjust != null) { items[i].adjust(-1); Refresh(); }
            }

            if (MenuInput.Confirm()) { Confirm(); return; }
            if (MenuInput.Back() && onBack != null) { GameAudio.Play("palanca", 0.4f); onBack(); }
        }

        void Move(int dir)
        {
            for (int n = 0; n < items.Count; n++)
            {
                selected = (selected + dir + items.Count) % items.Count;
                if (IsEnabled(items[selected])) break;
            }
            GameAudio.Play("palanca", 0.3f);
            Refresh();
        }

        void Confirm()
        {
            Item it = items[selected];
            if (!IsEnabled(it) || it.confirm == null) return;
            GameAudio.Play("carga", 0.5f);
            it.confirm();
            if (items.Contains(it)) Refresh();
        }

        // ---------- Fundidos (0,3 s) ----------
        IEnumerator FadeThen(Action action)
        {
            busy = true;
            yield return FadeTo(1f);
            action();
            yield return FadeTo(0f);
            busy = false;
        }

        IEnumerator FadeTo(float target)
        {
            float start = fade.color.a, t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                fade.color = UIKit.WithAlpha(UIKit.Night, Mathf.Lerp(start, target, t / 0.3f));
                yield return null;
            }
            fade.color = UIKit.WithAlpha(UIKit.Night, target);
        }

        // ---------- Utilidades ----------
        static string LevelName(int level) =>
            level >= 0 && level < LevelLibrary.Levels.Length ? LevelLibrary.Levels[level].Name : "?";

        static string Short(string name)
        {
            int dot = name.IndexOf('·');
            string s = dot >= 0 ? name.Substring(dot + 1).Trim() : name;
            return s.Length > 30 ? s.Substring(0, 29) + "…" : s;
        }

        static void Quit()
        {
            SaveSystem.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
