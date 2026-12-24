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
        GameAction? waitingKey;   // pantalla de Controles: acción esperando una tecla nueva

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
            bigTitle = UIKit.Text("Nombre", titleBox, L.T("ENTRE DOS MONS"), GameFonts.Pixel, 32, TextAnchor.MiddleCenter, UIKit.Gold,
                UIKit.Top, Vector2.zero, new Vector2(600f, 40f));
            subtitle = UIKit.Text("Subtitulo", titleBox, L.T("Un puzle para dos mundos"), GameFonts.Bold, 14, TextAnchor.MiddleCenter, UIKit.Mist,
                UIKit.Top, new Vector2(0f, -44f), new Vector2(600f, 18f));

            heading = UIKit.Text("Encabezado", root, "", GameFonts.Pixel, 16, TextAnchor.MiddleCenter, UIKit.Gold,
                UIKit.Top, new Vector2(0f, -30f), new Vector2(600f, 24f));
            body = UIKit.Text("Texto", root, "", GameFonts.Bold, 14, TextAnchor.UpperCenter, UIKit.Ink,
                UIKit.Top, new Vector2(0f, -62f), new Vector2(520f, 170f), true);

            menuBox = UIKit.Rect("Opciones", root, UIKit.Center, new Vector2(0f, -40f), new Vector2(360f, 200f));
            help = UIKit.Text("Ayuda", root, "", GameFonts.Body, 12, TextAnchor.MiddleCenter, UIKit.Mist,
                UIKit.Bottom, new Vector2(0f, 34f), new Vector2(560f, 30f), true);
            prompt = UIKit.Text("Teclas", root, L.T("Flechas: elegir · Intro: aceptar · Esc: volver"), GameFonts.Body, 10, TextAnchor.MiddleCenter,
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
            subtitle.text = L.T("Un puzle para dos mundos");
            prompt.text = L.T("Flechas: elegir · Intro: aceptar · Esc: volver");
            waitingKey = null;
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
            Add(L.T("Continuar"), ContinueGame,
                () => SaveSystem.HasGame ? L.F("Seguir por: {0}", LevelName(SaveSystem.Data.currentLevel)) : "",
                () => SaveSystem.HasGame);
            Add(L.T("Nueva partida"), ShowNewGame, () => L.T("Empezar la historia desde el principio."));
            Add(L.T("Capítulos"), ShowChapters, () => L.T("Volver a jugar cualquier nivel al que ya hayas llegado."), () => SaveSystem.HasGame);
            Add(L.T("Editor de niveles"), ShowEditor, () => L.T("Construye tus propios niveles, compruébalos con el simulador y juégalos."));
            Add(L.T("Logros"), () => ShowAchievements(ShowTitle), () => L.F("Conseguidos: {0}/{1}", Achievements.UnlockedCount, Achievements.All.Count));
            Add(L.T("Opciones"), () => ShowOptions(ShowTitle), () => L.T("Idioma, dificultad, volumen, controles y accesibilidad."));
            Add(L.T("Cuaderno de papá"), () => ShowNotebook(ShowTitle, 0), () => L.F("Páginas encontradas: {0}/{1}", SaveSystem.Data.pages.Count, NotebookPages.Total));
            Add(L.T("Cómo se juega"), () => ShowHowTo(ShowTitle), () => L.T("Controles y objetos."));
            Add(L.T("Créditos"), () => ShowCredits(ShowTitle), () => L.T("Quién ha hecho el juego."));
            if (!IsWeb) Add(L.T("Salir"), Quit, () => L.T("Cerrar el juego."));   // en el navegador no se puede cerrar
            Layout();
        }

        void ShowNewGame()
        {
            Open("dificultad", L.T("NUEVA PARTIDA"), L.T("Elige la dificultad. Se puede cambiar luego en Opciones."), false, ShowTitle);
            foreach (Difficulty d in new[] { Difficulty.Facil, Difficulty.Normal, Difficulty.Dificil })
            {
                Difficulty diff = d;
                Add(GameSettings.Name(diff), () => ConfirmNewGame(diff), () => GameSettings.Description(diff));
            }
            Add(L.T("Volver"), ShowTitle);
            Layout();
            selected = 1;   // Normal
            Refresh();
        }

        // Si ya hay una partida empezada, se pregunta antes de borrarla (se perderían el nivel y las páginas).
        void ConfirmNewGame(Difficulty d)
        {
            if (!SaveSystem.HasGame) { StartNewGame(d); return; }
            ShowConfirm(L.T("Ya tienes una partida empezada. Si empiezas otra, se pierden el nivel al que habías llegado y las páginas del cuaderno (las medallas y los logros se quedan)."),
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
            Open("capitulos", L.T("CAPÍTULOS"), "", false, ShowTitle);
            int unlocked = SaveSystem.Data.unlockedLevel;
            for (int i = 0; i < LevelLibrary.Levels.Length; i++)
            {
                int level = i;
                bool open = level <= unlocked;
                LevelRecord rec = SaveSystem.Record(level);
                string medal = rec.medal != Medal.Ninguna ? "  <color=" + LevelRun.MedalColor(rec.medal) + ">[" + LevelRun.MedalName(rec.medal) + "]</color>" : "";
                Add(open ? Short(LevelName(level)) + medal : "· · ·", () => { if (open) Play(level); },
                    () => !open ? L.T("Todavía no has llegado aquí.") : LevelName(level) +
                        (rec.bestTime >= 0f ? L.F(" · Medalla: {0} · Mejor tiempo: {1}", LevelRun.MedalName(rec.medal), SaveSystem.FormatTime(rec.bestTime))
                                            : L.F(" · Tiempo para el oro: {0}", SaveSystem.FormatTime(LevelRun.ParTime(level)))), () => open);
            }
            Add(L.T("Volver"), ShowTitle);
            Layout(120f);
        }

        // ---------- Opciones ----------
        void ShowOptions(Action back) => ShowOptions(back, 0);

        void ShowOptions(Action back, int keepSelected)
        {
            Open("opciones", L.T("OPCIONES"), "", false, back);
            // Idioma (idea 1): castellano, català o English. Se cambia al momento, también los diálogos.
            AddOption(L.T("Idioma"), () => L.Name(GameSettings.Language), dir =>
            {
                GameSettings.Language = (Language)(((int)GameSettings.Language + dir + 3) % 3);
                ShowOptions(back, 0);   // se vuelve a montar la pantalla con los textos en el idioma nuevo
            }, () => L.T("Castellano, català o English. Cambia los menús, los avisos y los diálogos."));
            AddOption(L.T("Dificultad"), () => GameSettings.Name(GameSettings.Difficulty), dir =>
            {
                int d = ((int)GameSettings.Difficulty + dir + 3) % 3;
                GameSettings.Difficulty = (Difficulty)d;
            }, () => GameSettings.Description(GameSettings.Difficulty) + " " + L.T("(Las vidas cambian al empezar el siguiente nivel.)"));
            AddOption(L.T("Volumen"), () => Mathf.RoundToInt(GameSettings.Volume * 10f) * 10 + " %", dir =>
            {
                GameSettings.Volume = Mathf.Clamp01(Mathf.Round(GameSettings.Volume * 10f + dir) / 10f);
                GameAudio.Play("palanca", 0.6f);
            }, () => L.T("Izquierda y derecha para cambiarlo."));
            AddOption(L.T("Música"), () => Mathf.RoundToInt(GameSettings.MusicVolume * 10f) * 10 + " %", dir =>
                GameSettings.MusicVolume = Mathf.Clamp01(Mathf.Round(GameSettings.MusicVolume * 10f + dir) / 10f),
                () => L.T("Cada mundo tiene su música: una para el bosque de Nil y otra para la estación de Volt."));
            AddOption(L.T("Pantalla completa"), () => YesNo(GameSettings.Fullscreen), dir => GameSettings.Fullscreen = !GameSettings.Fullscreen);
            Add(L.T("Controles"), () => ShowControls(() => ShowOptions(back, 5), 0), () => L.T("Cambiar las teclas de cada acción."));
            // Accesibilidad (idea 6)
            AddOption(L.T("Modo daltónico"), () => YesNo(GameSettings.Colorblind), dir => GameSettings.Colorblind = !GameSettings.Colorblind,
                () => L.T("Colores que se distinguen con cualquier daltonismo y una letra en cada cable."));
            AddOption(L.T("Modo asistido"), () => YesNo(GameSettings.Assist), dir => GameSettings.Assist = !GameSettings.Assist,
                () => L.T("Las trampas y los enemigos no quitan vidas. Para disfrutar de los puzles sin prisas (no da oro)."));
            AddOption(L.T("Temblor de cámara"), () => YesNo(GameSettings.ScreenShake), dir => GameSettings.ScreenShake = !GameSettings.ScreenShake,
                () => L.T("La pantalla tiembla con las prensas y los golpes. Quítalo si te marea."));
            if (Current == State.Title)
                Add(L.T("Borrar partida guardada"), () => ShowConfirm(L.T("¿Seguro que quieres borrar la partida? Se pierde el progreso y las páginas."),
                    () => { SaveSystem.Delete(); ShowTitle(); }, () => ShowOptions(back)),
                    () => L.T("Empieza de cero."), () => SaveSystem.HasGame);
            Add(L.T("Volver"), back);
            Layout();
            if (keepSelected > 0 && keepSelected < items.Count) { selected = keepSelected; Refresh(); }
        }

        static string YesNo(bool v) => v ? L.T("Sí") : L.T("No");

        // ---------- Controles (idea 6: cambiar las teclas) ----------
        void ShowControls(Action back, int keepSelected)
        {
            Open("controles", L.T("CONTROLES"), "", false, back);
            foreach (GameAction a in KeyBindings.All)
            {
                GameAction action = a;
                var item = Add(KeyBindings.ActionName(action), () =>
                {
                    waitingKey = action;
                    help.text = L.F("Pulsa la tecla nueva para «{0}» (Esc para cancelar).", KeyBindings.ActionName(action));
                }, () => L.T("Intro: cambiar la tecla. Las flechas y el mando funcionan siempre."));
                item.value = () => waitingKey == action ? "..." : KeyBindings.Label(action);
            }
            Add(L.T("Teclas por defecto"), () => { KeyBindings.ResetAll(); ShowControls(back, KeyBindings.All.Length); },
                () => L.T("Vuelve a A, D, W, S, Espacio, E, Q, F, L, G y R."));
            Add(L.T("Volver"), back);
            Layout(110f);
            if (keepSelected > 0 && keepSelected < items.Count) { selected = keepSelected; Refresh(); }
        }

        // Mientras se espera una tecla nueva, la primera que se pulse se asigna (Esc cancela).
        void HandleKeyCapture()
        {
            string key = GameInput.AnyKeyPressedName();
            if (key == null) return;
            GameAction action = waitingKey.Value;
            waitingKey = null;
            if (key == "Escape") { Refresh(); return; }
            if (!KeyBindings.Set(action, key))
            {
                Refresh();
                help.text = L.F("La tecla {0} la usan los menús. Elige otra.", KeyBindings.KeyLabel(key));
                GameAudio.Play("error", 0.6f);
                return;
            }
            GameAudio.Play("carga", 0.5f);
            Refresh();
        }

        void ShowConfirm(string question, Action yes, Action no)
        {
            Open("confirmar", L.T("¿SEGURO?"), question, false, no);
            Add(L.T("No"), no);
            Add(L.T("Sí"), yes);
            Layout();
        }

        // ---------- Cuaderno ----------
        void ShowNotebook(Action back, int page)
        {
            List<string> pages = new List<string>(SaveSystem.Data.pages);
            pages.Sort(string.CompareOrdinal);
            string text;
            if (pages.Count == 0) text = L.T("Todavía no has encontrado ninguna página.\n\nEstán escondidas en cada nivel, casi siempre en sitios difíciles. Búscalas con Nil y con Volt.");
            else
            {
                page = Mathf.Clamp(page, 0, pages.Count - 1);
                int level = NotebookPages.LevelOf(pages[page]);
                text = "<color=#A8BDC7>" + L.F("Página {0} de {1}", page + 1, pages.Count) + " · " + LevelName(level) + "</color>\n\n" + NotebookPages.Text(pages[page]);
            }
            Open("cuaderno", L.T("CUADERNO DE PAPÁ") + "  " + SaveSystem.Data.pages.Count + "/" + NotebookPages.Total, text, false, back);
            int current = page;
            if (pages.Count > 1)
            {
                Add(L.T("Página siguiente"), () => ShowNotebook(back, (current + 1) % pages.Count));
                Add(L.T("Página anterior"), () => ShowNotebook(back, (current - 1 + pages.Count) % pages.Count));
            }
            Add(L.T("Volver"), back);
            Layout(-50f);
        }

        static string K(GameAction act) => "<b>" + KeyBindings.Label(act) + "</b>";

        void ShowHowTo(Action back)
        {
            Open("como", L.T("CÓMO SE JUEGA"),
                L.F("{0}: cambiar entre Nil y Volt · {1}/{2} o flechas: moverse · {3}: saltar · {4}: usar\n",
                    K(GameAction.Cambiar), K(GameAction.Izquierda), K(GameAction.Derecha), K(GameAction.Saltar), K(GameAction.Usar)) +
                L.F("{0}: gravedad de Volt / gancho de Nil · {1}: linterna · {2}: imán · {3}: reiniciar · <b>Esc</b>: pausa\n\n",
                    K(GameAction.Habilidad), K(GameAction.Linterna), K(GameAction.Herramienta), K(GameAction.Reiniciar)) +
                L.T("Nil vive en el bosque y Volt en la estación. Ninguno puede entrar en el mundo del otro: se ayudan.\n") +
                L.T("<color=#FFD34E>Consola</color>: abre un puzle en pantalla. Si es difícil, la pista está en el otro mundo.\n") +
                L.T("<color=#FFD34E>Llave</color> abre cerraduras · <color=#62B56B>Fusible</color> enciende cuadros eléctricos (si están en el otro mundo, usa el tubo).\n") +
                L.T("<color=#4B89A6>Tubo neumático</color>: manda un objeto al otro mundo · <color=#F5F0D8>Páginas</color>: la historia de papá.\n") +
                L.T("<color=#EE6C2F>Trampas que matan</color>: sierras, láseres, prensas, llamaradas, estalactitas y puentes que se caen. Mira su ritmo.\n") +
                L.T("<color=#EE6C2F>Escarabajos</color>: sáltales encima · <color=#EE6C2F>Drones</color>: esquívalos · <color=#62B56B>Muelles</color>: lanzan muy alto.\n") +
                L.T("<color=#C9A227>Anillas</color>: el gancho de Nil se engancha · <color=#8FA3B0>Cajas de metal</color>: el imán de Volt las mueve.\n") +
                L.T("Arriba ves el tiempo y las vidas perdidas: <color=#FFD34E>oro</color> = sin perder vidas y a tiempo · <color=#D7E0E6>plata</color> · <color=#E08A4A>bronce</color>."),
                false, back);
            body.fontSize = 10;   // es el texto más largo: así no pisa el botón "Volver"
            Add(L.T("Volver"), back);
            Layout(-85f);
        }

        void ShowCredits(Action back)
        {
            Open("creditos", L.T("CRÉDITOS"),
                L.T("<color=#FFD34E>ENTRE DOS MONS</color>\n\n") +
                L.T("Diseño, programación y arte\n<b>Carlos Rodriguez</b> · <b>Pablo Abad Ortega</b>\n\n") +
                L.T("PC Pixel Studio\nProyecto Intermodular · Desarrollo de Aplicaciones Multiplataforma\nLa Salle Girona · 2026-2027\n\n") +
                L.T("Tipografías: Press Start 2P (CodeMan38) y Atkinson Hyperlegible (Braille Institute)\nHecho con Unity"),
                false, back);
            Add(L.T("Volver"), back);
            Layout(-80f);
        }

        // ---------- Pausa ----------
        void ShowPause()
        {
            Current = State.Paused;
            string levelName = builder != null ? L.T(builder.Current.Name) : "";
            Open("pausa", L.T("PAUSA"), levelName, false, Resume);
            body.text = builder != null ? levelName + "\n<size=12><color=#A8BDC7>" + L.F("Dificultad: {0} · Este nivel: {1}, {2} vidas perdidas (oro: menos de {3} sin perder ninguna)",
                GameSettings.Name(GameSettings.Difficulty), SaveSystem.FormatTime(LevelRun.Time), LevelRun.Deaths, SaveSystem.FormatTime(LevelRun.ParTime(LevelRun.Level)))
                + (GameSettings.Assist ? " · " + L.T("Modo asistido") : "") + "</color></size>" : "";
            Add(L.T("Continuar"), Resume);
            Add(L.T("Reiniciar nivel"), () => { Resume(); builder.RestartLevel(); }, () => L.T("El nivel vuelve a empezar (los puzles resueltos también)."));
            Add(L.T("Opciones"), () => ShowOptions(ShowPause));
            Add(L.T("Cuaderno de papá"), () => ShowNotebook(ShowPause, 0));
            Add(L.T("Cómo se juega"), () => ShowHowTo(ShowPause));
            if (builder != null && builder.IsCustom) Add(L.T("Volver al editor"), BackToEditor);
            else Add(L.T("Menú principal"), () => { SaveSystem.Save(); ShowTitle(); }, () => L.T("Se guarda el nivel en el que estás."));
            if (!IsWeb) Add(L.T("Salir del juego"), Quit);
            Layout();
        }

        void Resume()
        {
            Current = State.Playing;
            root.gameObject.SetActive(false);
            Time.timeScale = 1f;
        }

        void Play(int level) => StartCoroutine(EnterLevel(level));

        // Fundido a negro → viñeta de historia si empieza capítulo (idea 3) → cartel con el nombre → nivel.
        // ---------- Editor de niveles (idea 7) ----------
        void ShowEditor()
        {
            Current = State.Title;
            root.gameObject.SetActive(false);
            LevelEditor.Open(CloseEditor, PlayCustom);
        }

        void CloseEditor()
        {
            // Detrás del menú vuelve a estar el nivel de la partida, no el del editor.
            if (builder != null && builder.IsCustom) builder.Build(Mathf.Clamp(SaveSystem.Data.currentLevel, 0, LevelLibrary.Levels.Length - 1));
            ShowTitle();
        }

        void PlayCustom(LevelDefinition def) => StartCoroutine(EnterCustomLevel(def));

        IEnumerator EnterCustomLevel(LevelDefinition def)
        {
            busy = true;
            yield return FadeTo(1f);
            root.gameObject.SetActive(false);
            LevelBuilder.CustomLevel = def;
            yield return StoryPanels.TitleCard(L.T(def.Name));
            Time.timeScale = 1f;
            builder.Build(LevelBuilder.CustomIndex);
            Current = State.Playing;
            busy = false;
            yield return FadeTo(0f);
        }

        void BackToEditor()
        {
            Time.timeScale = 0f;
            ShowEditor();
        }

        IEnumerator EnterLevel(int level)
        {
            busy = true;
            yield return FadeTo(1f);
            root.gameObject.SetActive(false);
            if (StoryPanels.StartsChapter(level)) yield return StoryPanels.Show(level);
            yield return StoryPanels.TitleCard(LevelName(level));
            Time.timeScale = 1f;
            SaveSystem.ReachLevel(level);
            builder.Build(level);
            Current = State.Playing;
            busy = false;
            yield return FadeTo(0f);
        }

        // ---------- Resultados del nivel (idea 1: tiempo, muertes y medallas) ----------
        void ShowResults(LevelResult r)
        {
            Current = State.Paused;
            GameAudio.Play("carga");
            if (r.Level < 0)
            {
                Open("resultados", L.T("¡TU NIVEL FUNCIONA!"),
                    LevelName(r.Level) + "\n\n" + L.T("Tiempo:") + " <color=#FFD34E>" + SaveSystem.FormatTime(r.Time) + "</color>  ·  " +
                    L.T("Vidas perdidas:") + " <color=#FFD34E>" + r.Deaths + "</color>\n\n<color=#A8BDC7>" +
                    L.T("Nil y Volt han llegado a la salida. ¡Pásale el archivo a un amigo!") + "</color>", false, null);
                Add(L.T("Volver al editor"), BackToEditor);
                Add(L.T("Repetir"), () => PlayCustom(LevelBuilder.CustomLevel));
                Add(L.T("Menú principal"), CloseEditor);
                Layout(-40f);
                return;
            }
            string medalColor = LevelRun.MedalColor(r.Medal);
            string next = r.Medal == Medal.Oro ? L.T("<color=#62B56B>¡Perfecto!</color>")
                : GameSettings.Assist ? "<color=#A8BDC7>" + L.T("En modo asistido no hay medalla de oro.") + "</color>"
                : r.Deaths > 0 ? "<color=#A8BDC7>" + L.F("Para el oro: sin perder ninguna vida y en menos de {0}.", SaveSystem.FormatTime(r.ParTime)) + "</color>"
                : "<color=#A8BDC7>" + L.F("Para el oro: termínalo en menos de {0}.", SaveSystem.FormatTime(r.ParTime)) + "</color>";
            Open("resultados", L.T("¡NIVEL SUPERADO!"),
                LevelName(r.Level) + "\n\n" +
                L.T("Medalla:") + " <color=" + medalColor + ">" + LevelRun.MedalName(r.Medal) + "</color>" + (r.NewMedal && r.Medal > Medal.Bronce ? "  <color=#FFD34E>" + L.T("¡NUEVA!") + "</color>" : "") + "\n" +
                L.T("Tiempo:") + " <color=#FFD34E>" + SaveSystem.FormatTime(r.Time) + "</color>" + (r.NewBestTime ? "  <color=#FFD34E>" + L.T("¡Récord!") + "</color>" : "") +
                "  ·  " + L.T("Objetivo:") + " " + SaveSystem.FormatTime(r.ParTime) + "\n" +
                L.T("Vidas perdidas:") + " <color=#FFD34E>" + r.Deaths + "</color>  ·  " + L.T("Pistas:") + " <color=#FFD34E>" + r.HintsUsed + "</color>\n\n" + next,
                false, null);
            bool last = r.Level + 1 >= LevelLibrary.Levels.Length;
            Add(last ? L.T("Ver el final") : L.T("Siguiente nivel"), () =>
            {
                if (last)
                    StartCoroutine(FadeThen(() =>
                    {
                        Time.timeScale = 1f;
                        Current = State.Playing;
                        root.gameObject.SetActive(false);
                        builder.NextLevel();   // no hay más niveles: el final
                    }));
                else Play(r.Level + 1);
            });
            Add(L.T("Repetir este nivel"), () => { SaveSystem.ReachLevel(r.Level + (last ? 0 : 1)); Play(r.Level); },
                () => L.T("Vuelve a intentarlo para mejorar la medalla."));
            Add(L.T("Menú principal"), () => { SaveSystem.ReachLevel(Mathf.Min(r.Level + 1, LevelLibrary.Levels.Length - 1)); ShowTitle(); },
                () => L.T("Se guarda: seguirás por el siguiente nivel."));
            Layout(-40f);   // así "Menú principal" no pisa la línea de teclas
        }

        // ---------- Logros (idea 5) ----------
        void ShowAchievements(Action back)
        {
            Open("logros", L.T("LOGROS"), "", false, back);
            var sb = new System.Text.StringBuilder();
            foreach (Achievement a in Achievements.All)
            {
                bool got = a.Unlocked;
                string desc = got || !a.Secret ? a.Description : L.T("Logro secreto.");
                sb.Append(got ? L.T("<color=#FFD34E>[X] ") + a.Title + "</color>" : "<color=#4B6374>[  ] " + a.Title + "</color>");
                sb.Append("  <color=#A8BDC7>" + desc + "</color>\n");
            }
            body.text = sb.ToString();
            body.fontSize = 11;
            Add(L.T("Volver"), back, () => L.F("Conseguidos: {0} de {1}.", Achievements.UnlockedCount, Achievements.All.Count));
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
                    new KeyValuePair<string, string>("fin_04_encuentro", L.T("El eje central del observatorio")),
                    new KeyValuePair<string, string>("fin_05_floracion", L.T("La planta")),
                    new KeyValuePair<string, string>("fin_06_valle", L.T("El valle")),
                };
                if (secret)
                {
                    scenes.Add(new KeyValuePair<string, string>("epi_01_cuaderno", L.T("Epílogo · El cuaderno")));
                    scenes.Add(new KeyValuePair<string, string>("epi_02_volt_flor", L.T("Epílogo · La flor")));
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
            Open("final", L.T("FIN"),
                L.T("Nil y Volt han abierto la cúpula. La luz ha vuelto al valle.\n\n") +
                L.T("Dificultad:") + " <color=#FFD34E>" + GameSettings.Name(GameSettings.Difficulty) + "</color>\n" +
                L.T("Tiempo de juego:") + " <color=#FFD34E>" + SaveSystem.FormatTime(d.playSeconds) + "</color>\n" +
                L.T("Puzles resueltos:") + " <color=#FFD34E>" + d.puzzlesSolved + "</color> · " + L.T("Vidas perdidas:") + " <color=#FFD34E>" + d.deaths + "</color>\n" +
                L.T("Páginas del cuaderno:") + " <color=#FFD34E>" + d.pages.Count + "/" + NotebookPages.Total + "</color>\n\n" +
                (secret ? L.T("<color=#62B56B>¡Has encontrado todas las páginas y has visto el epílogo!</color>")
                        : L.T("<color=#A8BDC7>Encuentra todas las páginas del cuaderno para ver el epílogo secreto.</color>")),
                false, ShowTitle);
            Add(L.T("Ver créditos"), () => ShowCredits(() => ShowEndScreen(secret)));
            Add(L.T("Menú principal"), ShowTitle);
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
            if (waitingKey.HasValue) { HandleKeyCapture(); return; }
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
            level >= 0 && level < LevelLibrary.Levels.Length ? L.T(LevelLibrary.Levels[level].Name)
            : level == LevelBuilder.CustomIndex && LevelBuilder.CustomLevel != null ? LevelBuilder.CustomLevel.Name : "?";

        static string Short(string name)
        {
            int dot = name.IndexOf('·');
            string s = dot >= 0 ? name.Substring(dot + 1).Trim() : name;
            return s.Length > 30 ? s.Substring(0, 29) + "…" : s;
        }

        static bool IsWeb => Application.platform == RuntimePlatform.WebGLPlayer;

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
