using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using EntreDosMons.Dialogue;
using EntreDosMons.Levels.Validation;
using EntreDosMons.Mechanics;
using EntreDosMons.Puzzles;
using EntreDosMons.UI;

namespace EntreDosMons.Levels
{
    // Construye el nivel por código a partir de los mapas de texto de LevelLibrary (nunca se pinta a mano):
    //   1) Terreno y decoración → tiles en los Tilemaps.
    //   2) Recorrido → zonas de agua, cuerdas, escaleras, pinchos y plataformas de madera.
    //   3) Objetos con función → se INSTANCIAN SUS PREFABS (Assets/Resources/Prefabs): Nil, Volt, cajas, válvulas,
    //      terminales, placas, cristales, compuertas, montacargas, cargadores, hogueras y salidas.
    //   4) La capa de cables conecta fuentes y receptores (SignalNetwork).
    // También pone paredes invisibles en los bordes, limita la cámara y, al darle a Play, crea el HUD y los diálogos.
    public class LevelBuilder : MonoBehaviour
    {
        [Header("Tilemaps del Grid")]
        [SerializeField] Tilemap ground;
        [SerializeField] Tilemap decoration;
        [SerializeField] Tilemap background;
        [Tooltip("Plataformas de madera de un solo sentido. Si está vacío se crea solo, al lado de Suelo.")]
        [SerializeField] Tilemap oneWay;

        [Header("Tiles (los rellena el menú Entre Dos Mons > 3)")]
        [SerializeField] TileBase[] tiles;

        [Header("Escena")]
        [SerializeField] CameraFollow2D cameraFollow;

        [Header("Nivel")]
        [Tooltip("Número del nivel con el que empieza la partida (0 = Prólogo).")]
        [SerializeField] int startLevel;
        [SerializeField] bool createLights = true;
        [Tooltip("Enseña el menú principal al darle a Play (desmárcalo para probar un nivel directamente).")]
        [SerializeField] bool showMenus = true;

        public int CurrentLevel { get; private set; }
        public LevelDefinition Current => IsCustom ? CustomLevel : LevelLibrary.Levels[CurrentLevel];

        // Editor de niveles (idea 7): un nivel hecho por el jugador se construye con el índice especial CustomIndex.
        public const int CustomIndex = -1;
        public static LevelDefinition CustomLevel { get; set; }
        public bool IsCustom => CurrentLevel == CustomIndex && CustomLevel != null;
        public IReadOnlyList<PlayerCharacter> Characters => characters;

        // Para el menú del editor y los tests.
        public void Configure(Tilemap groundMap, Tilemap decorationMap, Tilemap backgroundMap, TileBase[] tileList, CameraFollow2D follow)
        {
            ground = groundMap;
            decoration = decorationMap;
            background = backgroundMap;
            tiles = tileList;
            cameraFollow = follow;
        }

        readonly Dictionary<string, TileBase> tilesByName = new Dictionary<string, TileBase>();
        readonly List<PlayerCharacter> characters = new List<PlayerCharacter>();
        readonly HashSet<PlayerCharacter> arrived = new HashSet<PlayerCharacter>();
        Transform generated;
        LevelModel model;
        bool changingLevel;
        int pageIndex;

        // Se avisa al terminar el último nivel (lo escucha GameFlow para enseñar el final).
        public static event System.Action GameFinished;

        void OnEnable() => LevelRun.TimeUp += OnTimeUp;
        void OnDisable() => LevelRun.TimeUp -= OnTimeUp;

        // Huida contrarreloj: se acabó el tiempo → todo se derrumba, cuenta como una vida perdida y se repite el nivel.
        void OnTimeUp()
        {
            if (!Application.isPlaying || changingLevel) return;
            LevelRun.AddDeath();
            GameAudio.Play("derrumbe");
            Effects.Shake(0.35f, 1.2f);
            GameHUD.Say(L.T("¡Se acabó el tiempo! La estación se ha derrumbado. Otra vez..."), 3f);
            StartCoroutine(RestartAfter(1.4f));
        }

        System.Collections.IEnumerator RestartAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            RestartLevel();
        }

        float rumbleTimer;

        // Durante la huida la estación tiembla cada vez más a menudo a medida que se acaba el tiempo.
        void UpdateEscapeRumble()
        {
            if (!LevelRun.HasTimeLimit || !LevelRun.Running || Time.timeScale <= 0f) return;
            rumbleTimer -= Time.deltaTime;
            if (rumbleTimer > 0f) return;
            float left = LevelRun.TimeLeft / Mathf.Max(1f, LevelRun.TimeLimit);   // 1 → 0
            rumbleTimer = Mathf.Lerp(1.5f, 9f, left) * Random.Range(0.7f, 1.3f);
            Effects.Shake(Mathf.Lerp(0.18f, 0.05f, left), 0.6f);
            if (left < 0.25f) GameAudio.Play("temblor");
        }

        void Start()
        {
            SetupGameplay();
            Build(startLevel);
            if (showMenus) GameFlow.Ensure(this);
        }

        void Update()
        {
            // El reloj del nivel corre mientras se juega (también con una ventana de puzle abierta: pensar cuenta),
            // pero no en los menús de pausa ni en la pantalla de resultados.
            if (Application.isPlaying && (GameFlow.Instance == null || GameFlow.Instance.Current == GameFlow.State.Playing))
            {
                LevelRun.Tick(Time.unscaledDeltaTime);
                UpdateEscapeRumble();
            }

            if (GameInput.RestartPressed() && !DialogueManager.IsCinematicPlaying && !PuzzleWindow.IsOpen && Time.timeScale > 0f)
            {
                GameHUD.Say(L.T("Reiniciando el nivel..."), 1f);
                RestartLevel();
            }
        }

        public void NextLevel()
        {
            if (IsCustom) return;   // los niveles del editor no tienen "siguiente"
            if (CurrentLevel + 1 < LevelLibrary.Levels.Length)
            {
                SaveSystem.ReachLevel(CurrentLevel + 1);
                Build(CurrentLevel + 1);
            }
            else if (GameFinished != null) GameFinished.Invoke();   // el final (GameFlow)
            else GameHUD.Say(L.T("¡Fin! Nil y Volt lo han conseguido juntos."), 5f);
        }

        // Al quedarse sin vidas o al pulsar R: el mismo nivel desde el principio.
        public void RestartLevel() => Build(CurrentLevel);

        // Lo llama cada salida. El nivel acaba cuando han llegado los dos personajes.
        public void ReportArrived(PlayerCharacter who)
        {
            if (changingLevel || !arrived.Add(who)) return;
            GameAudio.Play("carga");
            foreach (PlayerCharacter p in characters)
            {
                if (p == null || arrived.Contains(p)) continue;
                GameHUD.Say(L.F("{0} ha llegado. Falta {1}.", who.DisplayName, p.DisplayName), 2.5f);
                var switcher = FindAnyObjectByType<CharacterSwitcher>();
                if (switcher != null && who.IsControlled) switcher.Select(p);   // seguimos con el que falta
                return;
            }
            changingLevel = true;
            LevelResult result = LevelRun.Finish();
            if (LevelCompleted != null) LevelCompleted.Invoke(result);   // GameFlow enseña los resultados y luego llama a NextLevel
            else NextLevel();
        }

        // Al terminar un nivel (los dos han llegado): tiempo, muertes y medalla.
        public static event System.Action<LevelResult> LevelCompleted;

        // Clic derecho en el componente > "Construir nivel" para verlo sin darle a Play.
        [ContextMenu("Construir nivel")]
        void BuildInEditor() => Build(startLevel);

        // ---------- HUD, diálogos, luz y cambio de personaje (solo en Play) ----------

        void SetupGameplay()
        {
            if (FindAnyObjectByType<GameHUD>() == null) new GameObject("HUD").AddComponent<GameHUD>();
            if (GetComponent<LevelLighting>() == null) gameObject.AddComponent<LevelLighting>();
            if (FindAnyObjectByType<GameMusic>() == null) new GameObject("Musica").AddComponent<GameMusic>();
            if (FindAnyObjectByType<CharacterSwitcher>() == null) new GameObject("Cambio de personaje").AddComponent<CharacterSwitcher>();

            // Diálogos: gestor + panel creado por código (si no habéis montado un DialogueUI con TextMeshPro).
            if (FindAnyObjectByType<DialogueManager>() == null) new GameObject("Dialogos").AddComponent<DialogueManager>();
            if (FindAnyObjectByType<DialogueUI>() == null && FindAnyObjectByType<DialoguePanel>() == null)
                new GameObject("Panel de dialogos").AddComponent<DialoguePanel>();
        }

        // ---------- Construcción ----------

        public void Build(int index)
        {
            CurrentLevel = index == CustomIndex && CustomLevel != null ? CustomIndex : Mathf.Clamp(index, 0, LevelLibrary.Levels.Length - 1);
            LevelDefinition level = Current;
            model = new LevelModel(level);
            foreach (string error in model.Errors) Debug.LogError($"Entre Dos Mons ({level.Name}): {error}");

            IndexTiles();
            EnsureOneWayTilemap();
            Clear();
            SignalNetwork.Reset(level.Channels);
            WorldMap.Clear();
            WorldMap.CaveTopY = model.CaveTop >= 0 ? level.Height - model.CaveTop : float.NegativeInfinity;
            ChannelLamp.LampSprite = SpriteOf("senyal_canal");
            characters.Clear();
            arrived.Clear();
            changingLevel = false;
            pageIndex = 0;
            PneumaticTube.SpawnItem = (item, position) =>
                Spawn(item == LevelLegend.FuseItem ? PrefabIds.Fuse : PrefabIds.Key, position);

            PlaceTilesAndObjects(level);
            CreateSignalObjects();
            CreateWater(level);
            CreateClimbables(level);
            // El mundo del nivel (cielo, horizonte, colores, partículas, luz y música): ver WorldThemes.cs.
            WorldThemeView.Apply(WorldThemes.Use(level.Zone), generated, level.Width, level.Height, model.CaveTop,
                ground, decoration, background, oneWay);
            CreateBorders(level.Width, level.Height);
            FitCamera(level.Width, level.Height);
            if (Application.isPlaying)
            {
                LevelRun.Begin(CurrentLevel);   // cronómetro y muertes del nivel (medallas)
                StartCharacters();
                GameHUD.Say(L.T(level.Name), 3.5f);
            }
            Debug.Log($"Entre Dos Mons: nivel {CurrentLevel} construido ({level.Name}, {level.Width}×{level.Height}).");
        }

        Vector3Int CellOf(int x, int row) => new Vector3Int(x, Current.Height - 1 - row, 0);   // la fila 0 del texto es la de arriba
        Vector3 CenterOf(int x, int row) => ground.GetCellCenterWorld(CellOf(x, row));

        void PlaceTilesAndObjects(LevelDefinition level)
        {
            for (int row = 0; row < level.Height; row++)
            {
                string line = level.Map[row];
                for (int x = 0; x < line.Length; x++)
                {
                    char c = line[x];
                    if (c == LevelLegend.Empty || c == LevelLegend.LiftPath) continue;
                    Vector3Int cell = CellOf(x, row);
                    Vector3 center = CenterOf(x, row);

                    if (c == LevelLegend.OneWay)
                        oneWay.SetTile(cell, Find("ext_plataforma_fusta_" + EdgePiece(line, x)));
                    else if (LevelLegend.EdgeTiles.TryGetValue(c, out string prefix))
                        ground.SetTile(cell, Find(prefix + EdgePiece(line, x)));
                    else if (LevelLegend.Tiles.TryGetValue(c, out var entry))
                    {
                        Layer(entry.layer).SetTile(cell, Find(entry.tile));
                        CreateDecorLight(c, center);
                    }
                    else PlaceObject(level, c, x, row, cell, center);
                }
            }
        }

        // [Prefabs] Cada carácter con función instancia su prefab.
        void PlaceObject(LevelDefinition level, char c, int x, int row, Vector3Int cell, Vector3 center)
        {
            switch (c)
            {
                case LevelLegend.NilSpawn: characters.Add(Spawn(PrefabIds.Nil, center).GetComponent<PlayerCharacter>()); break;
                case LevelLegend.VoltSpawn: characters.Add(Spawn(PrefabIds.Volt, center).GetComponent<PlayerCharacter>()); break;
                case LevelLegend.Box: Spawn(PrefabIds.Box, center); break;
                case LevelLegend.MetalBox: Spawn(PrefabIds.MetalBox, center); break;
                case LevelLegend.HookRing: CreateHookRing(center); break;
                case LevelLegend.Charger: Spawn(PrefabIds.Charger, center); break;
                case LevelLegend.Checkpoint: Spawn(PrefabIds.Checkpoint, center); break;
                case LevelLegend.Exit: Spawn(PrefabIds.Exit, center).GetComponent<LevelExit>().Init(this); break;
                case LevelLegend.SwingAnchor:
                    Spawn(PrefabIds.Swing, center + new Vector3(0f, 0.4f, 0f));
                    decoration.SetTile(cell, Find("ext_corda_ancoratge"));
                    break;
                case LevelLegend.Spikes: CreateSpikes(level, x, row, cell, center); break;
                case LevelLegend.MovingTrack:
                case LevelLegend.Crumbling:
                case LevelLegend.Stalactite:
                    CreateDynamic(level, c, x, row, center); break;
                case LevelLegend.SawTrack:
                case LevelLegend.Laser:
                case LevelLegend.Crusher:
                case LevelLegend.FireJet:
                case LevelLegend.EnemyPath:
                case LevelLegend.Spring:
                    CreateTrap(level, c, x, row, center); break;
                case LevelLegend.KeyItem: Spawn(PrefabIds.Key, center); break;
                case LevelLegend.FuseItem: Spawn(PrefabIds.Fuse, center); break;
                case LevelLegend.Clue: Spawn(PrefabIds.Clue, center).GetComponent<ClueBoard>().Connect(level.WireAt(x, row)); break;
                case LevelLegend.Tube: Spawn(PrefabIds.Tube, center).GetComponent<PneumaticTube>().Connect(level.WireAt(x, row)); break;
                case LevelLegend.Page:
                {
                    // Las páginas ya encontradas en esta partida no vuelven a salir.
                    int index = pageIndex++;
                    if (Application.isPlaying && SaveSystem.HasPage(NotebookPages.Id(CurrentLevel, index))) break;
                    Spawn(PrefabIds.Page, center).GetComponent<NotebookPage>().Setup(CurrentLevel, index);
                    break;
                }
                case LevelLegend.PuzzleConsole:
                case LevelLegend.KeyLock:
                case LevelLegend.FuseBox:
                case LevelLegend.Door:
                case LevelLegend.Lift:
                case LevelLegend.Lever:
                case LevelLegend.Terminal:
                case LevelLegend.Plate:
                case LevelLegend.Crystal:
                    break;   // los crea CreateSignalObjects() a partir del LevelModel
                default:
                    if (!TryCreateDialogue(level, c, center))
                        Debug.LogWarning($"Entre Dos Mons: carácter '{c}' desconocido en el nivel {CurrentLevel}, fila {row}, columna {x}.");
                    break;
            }
        }

        GameObject Spawn(string id, Vector3 position)
        {
            GameObject prefab = Resources.Load<GameObject>(PrefabIds.Folder + "/" + id);
            GameObject go;
            if (prefab != null) go = Instantiate(prefab, position, Quaternion.identity, generated);
            else
            {
                // Plan B: el prefab aún no existe (proyecto recién abierto). Se monta con la misma receta.
                go = PrefabRecipes.Create(id, SpriteOf);
                go.transform.SetParent(generated, false);
                go.transform.position = position;
            }
            go.name = id;
            return go;
        }

        // Fuentes y receptores, con su canal de la capa de cables.
        void CreateSignalObjects()
        {
            foreach (LevelModel.Source s in model.Sources)
            {
                string id;
                switch (s.Kind)
                {
                    case LevelLegend.Lever: id = PrefabIds.Lever; break;
                    case LevelLegend.Terminal: id = PrefabIds.Terminal; break;
                    case LevelLegend.Plate: id = PrefabIds.Plate; break;
                    case LevelLegend.PuzzleConsole: id = PrefabIds.Console; break;
                    case LevelLegend.KeyLock: id = PrefabIds.KeyLock; break;
                    case LevelLegend.FuseBox: id = PrefabIds.FuseBox; break;
                    default: id = PrefabIds.Crystal; break;
                }
                GameObject go = Spawn(id, CenterOf(s.X, s.Row));
                go.GetComponent<SignalSource>().Connect(s.Channel);
                if (s.Kind == LevelLegend.PuzzleConsole)
                {
                    if (!Current.TryGetPuzzle(s.Channel, out PuzzleSpot spot))
                        spot = new PuzzleSpot(s.Channel, PuzzleKind.Candado, "Consola", "");
                    go.GetComponent<PuzzleConsole>().Setup(spot, CurrentLevel);
                }
            }

            foreach (LevelModel.Receiver r in model.Receivers)
            {
                if (r.Kind == LevelLegend.Door)
                {
                    // Vertical: el objeto va en la casilla de abajo. Horizontal: en la de la izquierda.
                    int anchor = r.Horizontal ? r.Cells[0] : r.Cells[r.Cells.Count - 1];
                    GameObject go = Spawn(PrefabIds.Door, CenterOf(model.XOf(anchor), model.RowOf(anchor)));
                    var door = go.GetComponent<Door>();
                    door.Build(r.Cells.Count, r.Horizontal);
                    door.Connect(r.Channel, r.Horizontal ? new Vector3(0f, 0.7f, 0f) : new Vector3(0f, r.Cells.Count - 0.2f, 0f));
                }
                else if (r.Kind == LevelLegend.Lift)
                {
                    Vector3 left = CenterOf(r.LiftLeft, r.LiftBottom);
                    int width = r.LiftRight - r.LiftLeft + 1;
                    GameObject go = Spawn(PrefabIds.Lift, left + new Vector3((width - 1) / 2f, 0f, 0f));
                    var lift = go.GetComponent<Lift>();
                    lift.Build(width, r.LiftBottom - r.LiftTop);
                    lift.Connect(r.Channel, new Vector3(0f, 0.7f, 0f));
                }
                // El agua con desagüe la monta CreateWater().
            }
        }

        // Elige la pieza izquierda, central o derecha según los vecinos iguales.
        static string EdgePiece(string line, int x)
        {
            char c = line[x];
            bool left = x > 0 && line[x - 1] == c;
            bool right = x < line.Length - 1 && line[x + 1] == c;
            if (left == right) return "mig";
            return left ? "dreta" : "esquerra";
        }

        static bool IsSolid(char c) => LevelLegend.IsSolidTerrain(c) || LevelLegend.IsBox(c) || c == LevelLegend.Door;

        // Anilla del gancho de Nil (idea 4): un sprite y el componente HookRing (no choca con nada).
        void CreateHookRing(Vector3 center)
        {
            var go = new GameObject("Anilla");
            go.transform.SetParent(generated, false);
            go.transform.position = center;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteOf("obj_anella");
            sr.sortingOrder = 2;
            go.AddComponent<HookRing>();
        }

        // ---------- Recorrido ----------

        void CreateSpikes(LevelDefinition level, int x, int row, Vector3Int cell, Vector3 center)
        {
            bool cave = model.WorldOf(row) == World.Cueva;
            decoration.SetTile(cell, Find(cave ? LevelLegend.SpikesCave : LevelLegend.SpikesExterior));
            // Si hay suelo encima y no debajo, cuelgan del techo (para Volt boca abajo).
            bool hanging = IsSolid(level.At(x, row - 1)) && !IsSolid(level.At(x, row + 1));
            if (hanging) decoration.SetTransformMatrix(cell, Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 180f)));
            Spawn(PrefabIds.Spikes, center + new Vector3(0f, hanging ? 0.25f : -0.25f, 0f));
        }

        // Elementos dinámicos ('_' 'u' 'i'). [POO · Polimorfismo] Los tres son un DynamicObject; aquí solo
        // se elige la subclase y su aspecto según el mundo.
        void CreateDynamic(LevelDefinition level, char c, int x, int row, Vector3 center)
        {
            bool cave = model.WorldOf(row) == World.Cueva;
            string line = level.Map[row];
            if (c == LevelLegend.MovingTrack && x > 0 && line[x - 1] == c) return;   // solo una plataforma por recorrido
            var go = new GameObject(c == LevelLegend.MovingTrack ? "Plataforma movil" : c == LevelLegend.Crumbling ? "Plataforma fragil" : "Estalactita");
            go.transform.SetParent(generated, false);
            int layer = ground.gameObject.layer;
            switch (c)
            {
                case LevelLegend.MovingTrack:
                {
                    int end = x;
                    while (end + 1 < line.Length && line[end + 1] == c) end++;
                    float top = center.y + 0.3f;
                    go.transform.position = new Vector3(center.x + 0.5f, top, 0f);
                    var platform = go.AddComponent<MovingPlatform>();
                    platform.Setup(SpriteOf(cave ? "cova_plataforma_metall" : "ext_plataforma_fusta_mig"), new Vector2(2f, 0.4f), layer);
                    platform.Route(center.x + 0.5f, CenterOf(end, row).x - 0.5f);
                    break;
                }
                case LevelLegend.Crumbling:
                    go.transform.position = center + new Vector3(0f, 0.3f, 0f);
                    go.AddComponent<CrumblingPlatform>().Setup(SpriteOf(cave ? "cova_roca_molsa" : "ext_bloc_pedra"), new Vector2(1f, 0.4f), layer);
                    break;
                default:
                    go.transform.position = center;
                    go.AddComponent<FallingStalactite>().Setup(SpriteOf("cova_estalactita"), Vector2.one, layer);
                    break;
            }
        }

        // Trampas que matan, enemigos y muelles (Mechanics/Traps.cs). Los recorridos ('x' 'y') y las columnas ('l')
        // ocupan varias casillas: el objeto se crea solo en la primera.
        void CreateTrap(LevelDefinition level, char c, int x, int row, Vector3 center)
        {
            bool cave = model.WorldOf(row) == World.Cueva;
            string line = level.Map[row];
            bool run = c == LevelLegend.SawTrack || c == LevelLegend.EnemyPath;
            if (run && x > 0 && line[x - 1] == c) return;
            if (c == LevelLegend.Laser && row > 0 && level.Map[row - 1][x] == c) return;
            int layer = ground.gameObject.layer;
            float offset = Mathf.Repeat(x * 0.37f, 1f);   // cada trampa con su ritmo
            int end = x;
            if (run) while (end + 1 < line.Length && line[end + 1] == c) end++;
            float left = center.x, right = CenterOf(end, row).x;

            var go = new GameObject(c.ToString());
            go.transform.SetParent(generated, false);
            go.transform.position = center;
            switch (c)
            {
                case LevelLegend.SawTrack:
                {
                    go.name = "Sierra";
                    var saw = go.AddComponent<SawBlade>();
                    saw.Setup(SpriteOf("trampa_serra"), new Vector2(0.9f, 0.9f), layer);
                    saw.Route(left, right, offset);
                    break;
                }
                case LevelLegend.Laser:
                {
                    int bottom = row;
                    while (bottom + 1 < level.Height && level.Map[bottom + 1][x] == c) bottom++;
                    int length = bottom - row + 1;
                    go.name = "Laser";
                    go.transform.position = (center + CenterOf(x, bottom)) / 2f;
                    var laser = go.AddComponent<LaserBeam>();
                    laser.Setup(null, new Vector2(0.3f, length), layer);
                    laser.Beam(SpriteOf("trampa_laser_emissor"), SpriteOf("trampa_laser_raig"), length, offset * 3f);
                    break;
                }
                case LevelLegend.Crusher:
                {
                    int floor = row + 1;   // baja hasta justo encima del suelo
                    while (floor < level.Height && !LevelLegend.IsSolidTerrain(level.Map[floor][x]) && level.Map[floor][x] != LevelLegend.Spikes) floor++;
                    go.name = "Prensa";
                    var crusher = go.AddComponent<Crusher>();
                    crusher.Setup(SpriteOf("trampa_premsa"), Vector2.one, layer);
                    crusher.Travel(floor - 1 - row, SpriteOf("trampa_premsa_barra"), offset * 2f);
                    break;
                }
                case LevelLegend.FireJet:
                {
                    go.name = "Llamarada";
                    var jet = go.AddComponent<FireJet>();
                    jet.Setup(SpriteOf("trampa_foc_bec"), Vector2.one, layer);
                    jet.Fire(new[] { SpriteOf("trampa_foc_flama"), SpriteOf("trampa_foc_flama_1") }, offset * 3f);
                    break;
                }
                case LevelLegend.EnemyPath:
                {
                    Enemy enemy;
                    if (cave)
                    {
                        go.name = "Dron";
                        enemy = go.AddComponent<Drone>();
                        enemy.Setup(SpriteOf("enemic_dron_0"), new Vector2(0.9f, 0.9f), layer);
                        enemy.Patrol(left, right, new[] { SpriteOf("enemic_dron_0"), SpriteOf("enemic_dron_1") }, offset);
                    }
                    else
                    {
                        go.name = "Escarabajo";
                        enemy = go.AddComponent<Beetle>();
                        enemy.Setup(SpriteOf("enemic_escarabat_0"), new Vector2(0.9f, 0.9f), layer);
                        enemy.Patrol(left, right, new[] { SpriteOf("enemic_escarabat_0"), SpriteOf("enemic_escarabat_1") }, offset);
                    }
                    break;
                }
                default:
                {
                    go.name = "Muelle";
                    var spring = go.AddComponent<Spring>();
                    spring.Setup(SpriteOf("obj_molla"), Vector2.one, layer);
                    spring.Sprites(SpriteOf("obj_molla"), SpriteOf("obj_molla_premuda"));
                    break;
                }
            }
        }

        // Agua: un rectángulo por cada tramo horizontal de '~' / 'w'. Si el agua tiene cable, todos sus tramos
        // van a un DrainableWater que la vacía cuando se activa su canal.
        void CreateWater(LevelDefinition level)
        {
            var drainOf = new Dictionary<int, LevelModel.Receiver>();
            foreach (LevelModel.Receiver r in model.Receivers)
                if (LevelLegend.IsWater(r.Kind))
                    foreach (int i in r.Cells) drainOf[i] = r;
            var zonesOf = new Dictionary<LevelModel.Receiver, List<WaterZone>>();

            for (int row = 0; row < level.Height; row++)
            {
                string line = level.Map[row];
                int x = 0;
                while (x < line.Length)
                {
                    if (!LevelLegend.IsWater(line[x])) { x++; continue; }
                    int start = x;
                    bool surface = false;
                    while (x < line.Length && LevelLegend.IsWater(line[x]))
                    {
                        surface |= line[x] == LevelLegend.WaterSurface;
                        x++;
                    }
                    Vector3 corner = ground.CellToWorld(CellOf(start, row));
                    var go = new GameObject("Agua");
                    go.transform.SetParent(generated, false);
                    go.transform.position = corner;
                    var zone = go.AddComponent<WaterZone>();
                    zone.Area = new Rect(corner.x, corner.y, x - start, surface ? 0.7f : 1f);
                    if (drainOf.TryGetValue(model.Index(start, row), out LevelModel.Receiver r))
                    {
                        if (!zonesOf.TryGetValue(r, out List<WaterZone> list)) zonesOf[r] = list = new List<WaterZone>();
                        list.Add(zone);
                    }
                }
            }

            foreach (var pair in zonesOf)
            {
                LevelModel.Receiver r = pair.Key;
                var cells = new List<Vector3Int>();
                foreach (int i in r.Cells) cells.Add(CellOf(model.XOf(i), model.RowOf(i)));
                var go = new GameObject("Desague " + r.Channel);
                go.transform.SetParent(generated, false);
                go.transform.position = CenterOf(model.XOf(r.Cells[0]), model.RowOf(r.Cells[0]));
                var drain = go.AddComponent<DrainableWater>();
                drain.Build(pair.Value, decoration, cells);
                drain.Connect(r.Channel, new Vector3(0f, 0.9f, 0f));
            }
        }

        // Cuerdas ('T' + '|') y escaleras ('e'): una zona por cada columna seguida. Sobresale media casilla por arriba
        // para poder terminar de subir a la plataforma.
        void CreateClimbables(LevelDefinition level)
        {
            for (int x = 0; x < level.Width; x++)
            {
                int row = 0;
                while (row < level.Height)
                {
                    ClimbKind? kind = ClimbKindOf(level.At(x, row));
                    if (kind == null) { row++; continue; }
                    int top = row;
                    while (row < level.Height && ClimbKindOf(level.At(x, row)) == kind) row++;
                    Vector3 corner = ground.CellToWorld(CellOf(x, row - 1));   // esquina de abajo
                    var go = new GameObject(kind == ClimbKind.Cuerda ? "Cuerda" : "Escalera");
                    go.transform.SetParent(generated, false);
                    go.transform.position = corner;
                    go.AddComponent<Climbable>().Init(kind.Value, new Rect(corner.x + 0.2f, corner.y, 0.6f, row - top + 0.5f));
                }
            }
        }

        static ClimbKind? ClimbKindOf(char c)
        {
            if (c == LevelLegend.Rope || c == LevelLegend.RopeAnchor) return ClimbKind.Cuerda;
            if (c == LevelLegend.Ladder) return ClimbKind.Escalera;
            return null;
        }

        // ---------- Luces ----------

        // Setas y farolas dan un poco de luz (en las cuevas es casi la única que hay, aparte de Volt y los cristales).
        void CreateDecorLight(char c, Vector3 center)
        {
            if (!createLights) return;
            if (c == 'b') AddLight("Luz setas", center, new Color32(0x62, 0xB5, 0x6B, 0xFF), 1.6f, 0.6f);
            else if (c == 'L') AddLight("Luz farola", center + new Vector3(0f, 0.3f, 0f), new Color32(0xFF, 0xD3, 0x4E, 0xFF), 3f, 0.8f);
        }

        void AddLight(string name, Vector3 position, Color color, float radius, float intensity)
        {
            Light2D light = PrefabRecipes.AddLight(generated, name, Vector3.zero, color, radius, intensity);
            light.transform.position = position;
        }

        // ---------- Diálogos y personajes ----------

        bool TryCreateDialogue(LevelDefinition level, char c, Vector3 center)
        {
            foreach (DialogueSpot spot in level.Dialogues)
            {
                if (spot.Symbol != c) continue;
                // Sin panel de diálogos, una cinemática dejaría al personaje congelado: no se crean las zonas.
                if (FindAnyObjectByType<DialogueUI>() == null && FindAnyObjectByType<DialoguePanel>() == null) return true;
                Vector3 offset = new Vector3(0f, (spot.Size.y - 1f) / 2f, 0f);
                GameObject zone = CreateZone("Dialogo " + spot.Id, center + offset, spot.Size);
                zone.AddComponent<DialogueTrigger>().Setup(spot.Id, spot.Who, spot.Activation);
                return true;
            }
            return false;
        }

        // Personajes recién creados: límites de caída, punto de control y cámara.
        void StartCharacters()
        {
            foreach (PlayerCharacter p in characters)
            {
                p.FallLimitBottom = -5f;
                p.FallLimitTop = Current.Height + 5f;
                p.PlaceAt(p.transform.position);
            }
            var switcher = FindAnyObjectByType<CharacterSwitcher>();
            if (switcher != null)
            {
                if (switcher.CameraFollow == null) switcher.CameraFollow = cameraFollow;
                switcher.SetCharacters(characters);
            }
        }

        GameObject CreateZone(string name, Vector3 position, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(generated, false);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = size;
            return go;
        }

        // Paredes invisibles a izquierda y derecha para no salirse del nivel.
        void CreateBorders(int width, int height)
        {
            for (int side = 0; side < 2; side++)
            {
                var wall = new GameObject(side == 0 ? "Borde izquierdo" : "Borde derecho");
                wall.layer = ground.gameObject.layer;
                wall.transform.SetParent(generated, false);
                wall.transform.position = new Vector3(side == 0 ? -0.5f : width + 0.5f, height / 2f, 0f);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, height + 20f);
            }
        }

        void FitCamera(int width, int height)
        {
            if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow2D>();
            if (cameraFollow == null) return;
            var cam = cameraFollow.GetComponent<Camera>();
            float halfH = cam != null ? cam.orthographicSize : 5.625f;
            float halfW = cam != null ? halfH * cam.aspect : 10f;
            cameraFollow.useBounds = true;
            cameraFollow.min = new Vector2(Mathf.Min(halfW, width / 2f), Mathf.Min(halfH, height / 2f));
            cameraFollow.max = new Vector2(Mathf.Max(width - halfW, width / 2f), Mathf.Max(height - halfH, height / 2f));
        }

        // ---------- Tilemaps y tiles ----------

        // Tilemap de plataformas de madera con PlatformEffector2D: se suben desde abajo y se bajan con abajo + saltar.
        void EnsureOneWayTilemap()
        {
            if (oneWay != null) return;
            Transform existing = ground.transform.parent != null ? ground.transform.parent.Find("Plataformas") : null;
            if (existing != null && existing.TryGetComponent(out oneWay)) return;

            var go = new GameObject("Plataformas", typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(ground.transform.parent, false);
            go.layer = ground.gameObject.layer;
            var groundRenderer = ground.GetComponent<TilemapRenderer>();
            go.GetComponent<TilemapRenderer>().sortingOrder = groundRenderer != null ? groundRenderer.sortingOrder : 0;
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            var tilemapCollider = go.AddComponent<TilemapCollider2D>();
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
            var composite = go.AddComponent<CompositeCollider2D>();
            composite.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            oneWay = go.GetComponent<Tilemap>();
        }

        Tilemap Layer(LevelLayer layer)
        {
            switch (layer)
            {
                case LevelLayer.Decoracion: return decoration;
                case LevelLayer.Fondo: return background;
                default: return ground;
            }
        }

        TileBase Find(string tileName)
        {
            if (tilesByName.TryGetValue(tileName, out TileBase tile)) return tile;
            Debug.LogWarning($"Entre Dos Mons: falta el tile '{tileName}' en la lista Tiles del LevelBuilder (usa el menú Entre Dos Mons > 3).");
            return null;
        }

        // Sprites para las recetas de prefabs: de los tiles y, en el editor, de Assets/Art (los de los personajes).
        Sprite SpriteOf(string spriteName)
        {
            if (tilesByName.TryGetValue(spriteName, out TileBase t) && t is Tile tile) return tile.sprite;
#if UNITY_EDITOR
            foreach (string folder in new[] { "Assets/Art/Tiles/", "Assets/Art/Characters/" })
            {
                var s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(folder + spriteName + ".png");
                if (s != null) return s;
            }
#endif
            return null;
        }

        void IndexTiles()
        {
            tilesByName.Clear();
            if (tiles == null) return;
            foreach (TileBase tile in tiles)
                if (tile != null) tilesByName[tile.name] = tile;
        }

        void Clear()
        {
            ground.ClearAllTiles();
            decoration.ClearAllTiles();
            background.ClearAllTiles();
            if (oneWay != null) oneWay.ClearAllTiles();

            Transform old = transform.Find("Generado");
            if (old != null)
            {
                old.name = "Generado (borrando)";
                old.gameObject.SetActive(false);   // se quitan ya de las listas (personajes, interactuables...)
                if (Application.isPlaying) Destroy(old.gameObject);
                else DestroyImmediate(old.gameObject);
            }
            generated = new GameObject("Generado").transform;
            generated.SetParent(transform, false);
        }
    }
}
