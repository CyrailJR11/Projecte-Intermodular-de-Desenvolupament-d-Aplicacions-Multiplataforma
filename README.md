<div align="center">

<img src="docs/img/title_screen.jpg" alt="Entre Dos Mundos, pantalla de título" width="100%">

# Entre Dos Mundos

**Una aventura de puzles y plataformas 2D en pixel art donde dos personajes, dos mundos y una sola tecla lo cambian todo.**

[![Unity](https://img.shields.io/badge/Unity-6.3_LTS-000000?logo=unity&logoColor=white)](https://unity.com)
[![C#](https://img.shields.io/badge/C%23-.NET-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![URP 2D](https://img.shields.io/badge/URP-2D_Pixel_Perfect-4B89A6)](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/manual/index.html)
[![itch.io](https://img.shields.io/badge/itch.io-Entre_Dos_Mundos-FA5C5C?logo=itchdotio&logoColor=white)](https://pabloabaad25.itch.io/entre-dos-mundos)
[![Instagram](https://img.shields.io/badge/Instagram-@pcpixelstudio__oficial-E4405F?logo=instagram&logoColor=white)](https://www.instagram.com/pcpixelstudio_oficial/)
![Estado](https://img.shields.io/badge/estado-versión_final_(en_pruebas)-FFD34E)
![Niveles](https://img.shields.io/badge/niveles-13-6BBF59)
![Puzles](https://img.shields.io/badge/puzles_en_ventana-8-4B89A6)

[Jugar en itch.io](https://pabloabaad25.itch.io/entre-dos-mundos) ·
[Instagram](https://www.instagram.com/pcpixelstudio_oficial/) ·
[Versión final](#-qué-trae-la-versión-final) ·
[Cómo cooperan](#-cómo-cooperan-nil-y-volt) ·
[Arquitectura](#-arquitectura-poo) ·
[Ramas](#-ramas-del-repositorio) ·
[Cómo abrir el proyecto](#-cómo-abrir-el-proyecto)

</div>

---

## 🌄 Sobre el juego

Una vieja estación de investigación escondida bajo la montaña ha dejado de funcionar y, desde entonces, el pueblo del valle se ha quedado sin luz.

**Nil**, un joven explorador, sube a la montaña con el cuaderno de su padre para descubrir qué ha pasado. Al mismo tiempo, en las cuevas, **Volt**, un pequeño robot de mantenimiento, despierta en la oscuridad con la batería casi vacía.

Los dos avanzan por separado, pero lo que hace uno abre el camino al otro: si Nil tira un tronco al río, el agua deja de entrar en la cueva de Volt; si Volt reactiva un generador, fuera se enciende un ascensor para Nil. El objetivo es llegar a la Sala de Control de la estación y volver a ponerla en marcha en un puzle final donde, por fin, los dos se encuentran. El juego tiene **13 niveles** (el último, una huida contrarreloj), un **final** y un **epílogo secreto** para quien encuentre todas las páginas del cuaderno.

<div align="center">
<img src="docs/img/nil_y_volt.jpg" alt="Nil y Volt" width="85%">
</div>

### ✨ Lo que lo hace especial

| | |
|---|---|
| 🔀 **Dos personajes, dos mundos** | Cambias entre Nil y Volt al instante con una sola tecla. Cada uno se mueve a su manera. |
| 🌍 **Un mundo afecta al otro** | Lo que pasa fuera cambia las cuevas y al revés. Los puzles se piensan con los dos a la vez. |
| 🧲 **Gravedad invertida** | Las botas magnéticas de Volt le dejan caminar por el techo. |
| 🔦 **La luz es un recurso** | En las cuevas no se ve nada sin la linterna de Volt, y la linterna gasta batería. |
| 🪢 **Física divertida** | Cuerdas, péndulos, muelles, plataformas móviles y puentes que se caen. |
| 🧩 **Puzles en ventana** | Algunas consolas abren una pestaña en pantalla con un puzle: candado, tuberías, luces, radio, memoria, deslizante, engranajes y espejos. |
| ⚠️ **Trampas que matan** | Sierras, láseres, prensas y llamaradas con su ritmo, y escarabajos y drones que patrullan. Difícil pero justo: todo avisa antes. |
| 🤝 **Ninguno termina solo** | Cada nivel solo se supera si los dos se ayudan. Un solucionador automático lo comprueba. |

Inspirado en *Celeste*, *Brothers: A Tale of Two Sons*, *Limbo* y *Hollow Knight*.

---

## 🏁 Qué trae la versión final

> Las imágenes de este apartado son **vistas previas generadas desde el código** (los mismos mapas y menús que monta el juego), no capturas hechas dentro de Unity.

| | |
|---|---|
| 🗺️ **13 niveles** | Del Prólogo a la Sala de Control, de 145 a 175 casillas de ancho, más la **huida final contrarreloj** (la estación se derrumba). Todos se generan por código. |
| 🌐 **3 idiomas** | Castellano, català e inglés, elegibles en *Opciones* (753 textos traducidos, diálogos incluidos). |
| 🪝 **Gancho y imán** | Nil se cuelga de las anillas con el gancho (`F`) y Volt atrae cajas de metal con el imán (`G`). |
| 🛠️ **Editor de niveles** | Desde el menú de título: pinta tu nivel, compruébalo con el validador, guárdalo en 3 ranuras y juégalo. |
| 📖 **Viñetas de historia** | Escenas ilustradas entre capítulos. |
| ♿ **Accesibilidad** | Modo daltónico (letra en cada cable), modo asistido (las trampas no quitan vidas) y opción para quitar el temblor de cámara. Teclas configurables. |
| 🌍 **Versión web** | Menú de Unity para crear la versión WebGL lista para subir a itch.io. |
| 🌍 **6 mundos** | Bosque, Cresta del viento, Minas de cristal, Cima helada, Observatorio y Núcleo, cada uno con sus colores y su música. |
| 🧩 **8 puzles en ventana** | Candado, Tuberías, Luces, Radio, Memoria, Deslizante, Engranajes y Espejos. La pista de algunos está en el otro mundo. Cada partida cambia las soluciones. |
| 🔑 **Objetos con sentido** | Llaves y cerraduras, fusibles y cuadros eléctricos, tubos neumáticos para pasar objetos de un mundo al otro, pistas y 10 páginas del cuaderno de papá. |
| ⚠️ **Trampas y enemigos** | Sierras, láseres, prensas, llamaradas y estalactitas; escarabajos (se pueden pisar) y drones; muelles que lanzan muy alto. |
| 🎚️ **3 dificultades** | Fácil, Normal y Difícil: cambian las vidas (5 / 3 / 2), el aire de Nil, la batería de Volt y las pistas (en Difícil no hay). |
| 🏅 **Medallas y logros** | Tiempo y medalla por nivel, y 12 logros. |
| 📋 **Menús para todo** | Título, nueva partida (pregunta antes de borrar la anterior), continuar, capítulos, opciones, pausa, cuaderno, cómo se juega, resultados, logros, créditos y final. La partida se guarda sola. |

<div align="center">
<img src="docs/img/version_final/menu_01_titulo.png" alt="Menú de título" width="49%">
<img src="docs/img/version_final/menu_02_dificultad.png" alt="Elegir dificultad" width="49%">
<br>
<img src="docs/img/version_final/puzle_1_candado.png" alt="Puzle del candado" width="49%">
<img src="docs/img/version_final/puzle_2_tuberias.png" alt="Puzle de tuberías" width="49%">
<br>
<img src="docs/img/version_final/puzle_7_engranajes.png" alt="Puzle de engranajes" width="49%">
<img src="docs/img/version_final/puzle_10_espejos.png" alt="Puzle de espejos" width="49%">
<br>
<img src="docs/img/version_final/objetos_nuevos.png" alt="Objetos nuevos" width="49%">
<img src="docs/img/version_final/menu_11_logros.png" alt="Logros" width="49%">
<br>
<img src="docs/img/version_final/trampas_00_dibujos.png" alt="Trampas y enemigos" width="100%"><br>
<sub>Trampas y enemigos: sierra, láser, prensa, llamarada, escarabajo, dron y muelle.</sub>
<br><br>
<img src="docs/img/version_final/mundos_6.png" alt="Los 6 mundos" width="70%"><br>
<sub>Los 6 mundos.</sub>
</div>

### Los 13 niveles

| # | Nivel |
|---|---|
| 0 | Prólogo · El refugio y la estación |
| 1 | Capítulo 1 · Bosc de les Arrels / Coves Humides |
| 2 | Capítulo 1 · El invernadero de la estación |
| 3 | Capítulo 2 · La cresta del viento |
| 4 | Capítulo 2 · Mines de Cristall |
| 5 | Capítulo 2 · Donde se volvió |
| 6 | Capítulo 3 · Cim Glaçat |
| 7 | Capítulo 3 · Batería crítica |
| 8 | Capítulo 3 · El Nucli |
| 9 | Capítulo 3 · Comunicaciones |
| 10 | Capítulo 3 · La cúpula |
| 11 | Final · La Sala de Control |
| 12 | Huida · La estación se derrumba (contrarreloj) |

---

## 🧑‍🤝‍🧑 Personajes

<table>
<tr>
<td align="center" width="50%">
<img src="docs/img/nil.png" alt="Nil" height="180"><br>
<b>Nil</b><br>
Explorador de montaña. Recorre el bosque con cuerdas y péndulos siguiendo el cuaderno de su padre.
</td>
<td align="center" width="50%">
<img src="docs/img/volt.png" alt="Volt" height="180"><br>
<b>Volt</b> (VLT-05)<br>
Robot de mantenimiento de la estación. Botas magnéticas, linterna y una batería que se agota.
</td>
</tr>
</table>

---

## 🎮 Controles

| Acción | Teclado |
|---|---|
| Moverse | `A` / `D` o flechas |
| Saltar | `Espacio` o `W` |
| Trepar cuerdas y escaleras | `W` / `S` |
| Cambiar entre Nil y Volt | `Q` |
| Girar válvula, usar terminal o consola, coger objetos, avanzar diálogo | `E` |
| Invertir la gravedad (Volt) / lanzar el gancho a una anilla (Nil) | `F` |
| Imán: atraer cajas de metal (solo Volt) | `G` |
| Encender la linterna (solo Volt) | `L` |
| Reiniciar el nivel | `R` |
| Pausa | `Esc` o `P` |
| Mando | También se puede jugar con mando |

Las teclas se pueden cambiar en *Opciones › Controles*.

**Editor de niveles:** ratón para pintar/borrar, rueda o `Tab` para elegir pieza, `C` canal del cable, `Z` mundo, `+`/`-` ancho, `1`/`2`/`3` ranura, `G` guardar, `L` cargar, `N` nuevo, `V` validar, `P` probar, `Esc` guardar y salir.

---

## 🤝 Cómo cooperan Nil y Volt

La dependencia sale de lo que sabe hacer cada uno:

| | Nil (bosque) | Volt (cuevas) |
|---|---|---|
| Empujar cajas | ✅ tiene fuerza | ❌ no las mueve |
| Girar válvulas | ✅ | ❌ |
| Usar terminales eléctricos | ❌ | ✅ con su batería |
| Invertir la gravedad | ❌ | ✅ |
| Linterna | ❌ | ✅ gasta batería |
| Agua | ✅ bucea con aire limitado | ❌ le descarga la batería |

Lo que acciona uno abre el camino del otro. Los objetos se conectan con una **capa de cables**: una letra encima de una fuente (válvula, terminal, placa, cristal) y la misma letra encima de un receptor (compuerta, montacargas, agua que se vacía). Una lucecita del color del canal indica qué está conectado con qué. El nivel termina cuando **los dos** llegan a su salida.

**Prólogo:** Nil pisa la placa que abre la compuerta de Volt; Volt activa el terminal que sube el montacargas de Nil.

**Capítulo 1:** Volt apaga la valla eléctrica del bosque; Nil vacía la galería inundada de Volt; Nil deja una caja sobre una trampilla, Volt la abre y la caja cae sobre una placa de la cueva que abre la puerta de Volt; Volt enciende el generador que sube a Nil.

**Niveles siguientes:** la pista de una consola está en el mundo del otro personaje, la llave que encuentra Nil viaja por un tubo neumático hasta la cerradura de Volt, y al final los dos abren a la vez la puerta doble de la Sala de Control.

---

## 🗺️ Niveles generados por código

Los niveles **no se pintan a mano** con la Tile Palette: se escriben como texto en C# y el juego los construye al arrancar. Cada carácter es una casilla de 32×32 px. Los niveles 0 y 1 están escritos a mano en `LevelLibrary.cs`; los niveles 2 a 11 los escribe el script `Tools/niveles_finales.py` en `LevelLibraryFinal.cs`, a base de tramos (trampas, puzles, cuerdas…) que se encadenan.

```csharp
// Assets/Scripts/Levels/LevelLibrary.cs (fragmento del Prólogo)
".................f..............::==========================",
"................BBBB............::##########################",
".N.1.2.3.L.X....BBBB.a6.o...af..HH##########################",
"============================================================",
```

Cada nivel tiene además una **capa de cables** con las mismas medidas, donde una letra (`a`–`z`) conecta fuentes y receptores.

| Carácter | Significado |
|---|---|
| `N` / `V` | Aparición de Nil / Volt |
| `C` / `E` | Checkpoint / salida del nivel |
| `1`–`9` | Disparador de diálogo |
| `=` `-` `r` | Hierba, plataforma de madera, roca (con bordes automáticos) |
| `#` `B` `X` `R` `M` | Tierra, bloque de piedra, caja, roca de cueva, plataforma metálica |
| `X` | Caja: solo Nil la empuja |
| `p` / `G` / `o` / `k` | Válvula (Nil), terminal (Volt), placa de presión, cristal (fuentes de señal) |
| `D` / `H` `:` | Compuerta o trampilla / montacargas y su recorrido (receptores) |
| `c` | Cargador de batería de Volt (y su checkpoint) |
| `^` `P` `e` | Pinchos, cuerda-péndulo, escalera |
| `_` `u` `i` | Plataforma móvil, puente que se cae, estalactita |
| `x` `l` `z` `j` `y` `q` | Sierra, láser, prensa, llamarada, enemigo (escarabajo o dron), muelle |
| `Z` / `Q` | Consola de puzle en ventana / su pista (en el otro mundo) |
| `K` → `Y`, `F` → `U` | Llave → cerradura, fusible → cuadro eléctrico |
| `J` / `n` | Tubo neumático entre mundos / página del cuaderno |
| `~` `w` `\|` `T` `L` … | Agua, cuerda, farol, cristales, tuberías, engranajes… (decoración) |

La leyenda completa está en `LevelLegend.cs`. `LevelBuilder` coloca los tiles en las capas *Fondo*, *Suelo* (con colisión) y *Decoración*, pone los personajes, checkpoints, salida, diálogos, paredes y límites de cámara.

<div align="center">
<img src="docs/img/version_final/nivel_00.png" alt="Nivel 0, Prólogo" width="100%"><br>
<sub><b>Nivel 0 · Prólogo</b>: el bosque de Nil arriba y las cuevas de Volt abajo (vista previa generada desde el código).</sub>
<br><br>
<img src="docs/img/version_final/nivel_05.png" alt="Nivel 5" width="100%"><br>
<sub><b>Nivel 5 · Donde se volvió</b></sub>
<br><br>
<img src="docs/img/version_final/nivel_11.png" alt="Nivel 11, Final" width="100%"><br>
<sub><b>Nivel 11 · La Sala de Control</b></sub>
<br><br>
<img src="docs/img/version_final/nivel_12.png" alt="Nivel 12, Huida" width="100%"><br>
<sub><b>Nivel 12 · Huida</b>: contrarreloj, con gancho, imán y la estación cayéndose (vista previa generada desde el código).</sub>
</div>

---

## 🧱 Arquitectura POO

Cada concepto está marcado en el código con un comentario `[POO · …]`.

```text
PlayerCharacter (abstracta)          CharacterResource (abstracta)
 ├─ NilCharacter                      ├─ NilBreath    (aire)
 └─ VoltCharacter                     └─ VoltBattery  (batería)

SignalSource (abstracta)             SignalReceiver (abstracta)
 ├─ InteractableSource (abstracta)    ├─ Door  (compuerta o trampilla)
 │   ├─ Lever     (solo Nil)          ├─ Lift  (montacargas)
 │   └─ Terminal  (solo Volt)         └─ DrainableWater
 ├─ PressurePlate
 ├─ Crystal
 ├─ PuzzleConsole (abre un puzle en ventana)
 └─ ItemLock      (cerradura / cuadro eléctrico)

DynamicObject (abstracta)            PuzzleBase (abstracta)
 ├─ MovingPlatform                    ├─ CodeLockPuzzle   (candado)
 ├─ CrumblingPlatform                 ├─ PipesPuzzle      (tuberías)
 ├─ FallingStalactite                 ├─ LightsPuzzle     (luces)
 ├─ Spring        (muelle)            ├─ RadioPuzzle      (radio)
 └─ DeadlyObject (abstracta)          ├─ MemoryPuzzle     (memoria)
     ├─ SawBlade  (sierra)            ├─ SlidingPuzzle    (deslizante)
     ├─ LaserBeam (láser)             ├─ GearsPuzzle      (engranajes)
     ├─ Crusher   (prensa)            └─ MirrorsPuzzle    (espejos)
     ├─ FireJet   (llamarada)
     └─ Enemy (abstracta)            WorldInteractable (abstracta)
         ├─ Beetle (escarabajo)       ├─ ItemPickup   (llave, fusible)
         └─ Drone  (dron)             ├─ ClueBoard    (pista)
                                      ├─ PneumaticTube
CharacterTrigger (abstracta)          └─ NotebookPage
 ├─ Checkpoint, LevelExit
 ├─ Hazard, BatteryCharger           WorldTheme (abstracta) → 6 mundos
                                     WorldArea<T> (genérica) → WaterZone, Climbable
```

- **Herencia:** lo común (moverse, saltar, cuerdas, agua) está en `PlayerCharacter`; Nil y Volt solo añaden lo suyo.
- **Abstracción:** las clases base son `abstract` y cada personaje declara sus habilidades con el enum `[Flags] CharacterAbility`.
- **Polimorfismo:** el HUD pinta cualquier `CharacterResource`; la ventana de puzles abre cualquier `PuzzleBase`; cada trampa decide cuándo mata con `IsDeadly`; interfaces `IInteractable`, `ISignalReceiver`, `IPushable`, `IDamageable`, `ILightReceiver`, `IEntryExit` e `IInputSource`.
- **Encapsulamiento:** campos privados con propiedades de solo lectura; un `LevelDefinition` no se puede modificar después de crearlo.
- **Prefabs:** `Assets/Resources/Prefabs`, creados por código (`PrefabFactory`) e instanciados por el `LevelBuilder`.

### ✅ Pruebas

- `LevelSolver` recorre todos los estados de cada nivel y comprueba que tiene solución, que **ningún objeto sobra** y que **Nil y Volt se necesitan**. Los 13 niveles pasan.
- Tests **EditMode** (flujo de niveles, arquitectura POO, puzles y seguridad: una partida guardada manipulada o dañada se corrige sola) y **PlayMode** (empujar cajas, placas, válvulas, montacargas) en *Window › General › Test Runner*.
- `LevelEditorTests`: un nivel nuevo del editor se puede terminar, guardar y cargar da lo mismo, y un archivo de nivel manipulado no entra.

---

## 🎨 Arte

Pixel art a 32 px por unidad, con cámara *Pixel Perfect* a 640×360. Dos juegos de 16 tiles: el exterior (`ext_*`, bosque) y las cuevas (`cova_*`).

**Tipografía oficial:** [Press Start 2P](https://fonts.google.com/specimen/Press+Start+2P) para títulos, nombres y números, y [Atkinson Hyperlegible](https://fonts.google.com/specimen/Atkinson+Hyperlegible) para diálogos y textos largos (HUD, diálogos, imágenes y presentación).

<div align="center">
<img src="docs/img/escenas.png" alt="Escenas de ejemplo con los tiles" width="49%">
<img src="docs/img/tiles.png" alt="Tileset de Entre Dos Mundos" width="49%">
</div>

---

## 🌿 Ramas del repositorio

| Rama | Contenido |
|---|---|
| [`main`](../../tree/main) | **Versión actual del juego.** Proyecto de Unity 6.3 LTS completo: 13 niveles, 6 mundos, puzles en ventana, trampas, menús, dificultades, arquitectura POO y pruebas. Usa esta. |
| [`upload/entre-dos-mons`](../../tree/upload/entre-dos-mons) | Primera subida del proyecto completo (niveles por código, paletas, escena). Ya fusionada en `main`. |
| `claude/*` | Ramas de trabajo de cada cambio (mecánicas, diálogos, refactor POO, pantalla, versión final…). Fusionadas en `main` mediante pull requests. |

```mermaid
gitGraph
    commit id: "Paquete de arranque"
    branch upload/entre-dos-mons
    checkout upload/entre-dos-mons
    commit id: "Proyecto Unity"
    commit id: "Mecánicas"
    checkout main
    merge upload/entre-dos-mons
    commit id: "Diálogos y fuentes"
    commit id: "Refactor POO y puzles"
    commit id: "Pantalla 2560x1440"
    commit id: "Versión final: 12 niveles"
    commit id: "Mundos, trampas y pruebas"
```

> Para probar el juego tal y como está ahora, usa la rama `main`.

---

## 🚀 Cómo abrir el proyecto

**Requisitos:** Unity **6.3 LTS (6000.3.23f1)** con Unity Hub, y Visual Studio o Rider para el código.

```bash
git clone https://github.com/CyrailJR11/Projecte-Intermodular-de-Desenvolupament-d-Aplicacions-Multiplataforma.git
```

1. En Unity Hub, pulsa **Add project from disk** y elige la carpeta clonada.
2. Abre `Assets/Scenes/SampleScene.unity`.
3. Usa el menú **Entre Dos Mons** de la barra superior:
   - **1. Crear tiles y paletas**: crea un Tile por cada PNG y las paletas *Exterior* y *Coves*.
   - **2. Preparar escena de prueba**: Grid con 3 Tilemaps, cámara pixel perfect y el gestor de diálogos.
   - **3. Usar niveles por código**: monta el nivel a partir de `LevelLibrary`.
   - **4. Crear prefabs**: rehace los prefabs (se crean solos al abrir el proyecto).
   - **5. Validar niveles**: escribe en la Consola la solución de cada nivel.
   - **6. Crear versión web (itch.io)**: crea `Builds/EntreDosMundos_web.zip` para subirlo a itch.io (si da error, usa **6b**, sin compresión).
4. Pulsa ▶️ **Play**. El juego empieza en el menú de título.

> **Para probar un nivel sin pasar por los menús:** selecciona el objeto que tiene el `LevelBuilder` en la escena y desmarca **Show Menus** en el Inspector.

### 🖥️ Pantalla (2560×1440 y otras)

El juego se dibuja a **640×360** y se amplía con la Pixel Perfect Camera (`Core/ScreenSetup.cs`):

| Pantalla | Ampliación | Resultado |
|---|---|---|
| 2560×1440 | ×4 exacto | Nítido y sin bordes |
| 1920×1080 | ×3 exacto | Nítido y sin bordes |
| 3840×2160 | ×6 exacto | Nítido y sin bordes |
| Otras | múltiplo entero + estirado mínimo | Sin bandas negras |

- En la versión compilada arranca a pantalla completa con la resolución del monitor.
- En el Editor, en la pestaña **Game**, elige **2560x1440** en el desplegable de resolución (o añádela con **+**) y deja la escala en **1x**. Desmarca *Low Resolution Aspect Ratios*.

---

## 📁 Estructura

```text
Assets/
├── Art/
│   ├── Characters/   Nil (4 fotogramas) y Volt (6), 32×32
│   ├── Palettes/     Exterior y Coves
│   └── Tiles/        32 tiles 32×32 (ext_* y cova_*)
├── Editor/           Menú "Entre Dos Mundos" e importador de pixel art
├── Resources/
│   ├── Dialogues/    dialogos_es.json (guion de Nil y Volt)
│   ├── Lang/         textos.json (castellano, català e inglés; lo genera Tools/idiomas.py)
│   └── Prefabs/      Nil, Volt, Caja, Valvula, Terminal, PlacaPresion… (los crea el menú 4)
├── Scenes/           SampleScene (sin personajes fijos: el LevelBuilder los instancia)
├── Tests/            EditMode (niveles, arquitectura, puzles, seguridad) y PlayMode (cajas, placas, montacargas)
└── Scripts/          ensamblado EntreDosMons.asmdef
    ├── Core/         interfaces, partida guardada, opciones, logros, medallas, mundos, entrada
    ├── Characters/   PlayerCharacter (abstracta) → NilCharacter / VoltCharacter, vidas, aire, batería
    ├── Mechanics/    Signals/, Items/ (llaves, fusibles, tubos, páginas), Traps.cs, plataformas móviles…
    ├── Puzzles/      PuzzleWindow y los 8 puzles en ventana (Logic/)
    ├── Levels/       LevelLibrary, LevelLibraryFinal, LevelBuilder, WorldThemes y Validation/ (solucionador)
    ├── UI/           GameFlow (todos los menús), GameHUD, UIKit
    ├── Audio/        efectos y música de cada mundo
    ├── Dialogue/     DialogueManager, DialogueUI, DialogueTrigger…
    └── Player/       CharacterSwitcher, CameraFollow2D, GameInput, MenuInput…

Tools/                scripts de Python: niveles_finales.py (genera los niveles 2-12), idiomas.py (traducciones),
                      musica_chiptune.py (música) y sprites_trampas.py (dibujos de las trampas)
```

Vistas previas de la versión final: [`docs/img/version_final/`](docs/img/version_final). Las del Prólogo y el Capítulo 1 con su solución numerada: [`Docs/niveles/`](Docs/niveles).

---

## 🛠️ Tecnologías

- **Unity 6.3 LTS** con **URP 2D**, Tilemap y Input System
- **C#** (namespace `EntreDosMons`)
- **Krita** y **Piskel** para el pixel art
- **Visual Studio / VS Code** para programar
- **GitHub** para el control de versiones y **Trello** para la planificación

---

## 👥 PC Pixel Studio

<img src="docs/img/pc_pixel_studio.png" alt="PC Pixel Studio" width="120" align="right">

Somos **Pablo Abad Ortega** y **Carlos Rodriguez**, un pequeño estudio indie de Girona. *Entre Dos Mundos* es nuestro Projecte Intermodular del **CFGS de Desarrollo de Aplicaciones Multiplataforma (DAM)**, curso 2026-2027.

| | Rol |
|---|---|
| **Pablo Abad Ortega** ([@pabloabaad25](https://github.com/pabloabaad25)) | Diseño, arte e interfaz |
| **Carlos Rodriguez** ([@CyrailJR11](https://github.com/CyrailJR11)) | Programación, producción y sonido |

📸 Síguenos en Instagram: [@pcpixelstudio_oficial](https://www.instagram.com/pcpixelstudio_oficial/)<br>
🕹️ Página del juego: [pabloabaad25.itch.io/entre-dos-mundos](https://pabloabaad25.itch.io/entre-dos-mundos)

<div align="center">
<br>
<img src="docs/img/poster.jpg" alt="Póster de Entre Dos Mundos" width="320">
<br><br>
<sub>© 2026 PC Pixel Studio · Girona. Proyecto académico.</sub>
</div>
