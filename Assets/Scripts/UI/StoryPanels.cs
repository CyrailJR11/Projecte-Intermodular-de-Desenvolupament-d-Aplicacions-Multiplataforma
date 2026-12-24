using System.Collections;
using EntreDosMons.Levels;
using UnityEngine;
using UnityEngine.UI;
using Text = UnityEngine.UI.Text;

namespace EntreDosMons.UI
{
    // Viñetas de historia entre capítulos (idea 3).
    // Al empezar el primer nivel de cada capítulo sale una viñeta de pixel art con un texto corto.
    // La imagen se DIBUJA POR CÓDIGO: arriba el mundo de Nil (cielo y montañas del mundo del nivel),
    // abajo el de Volt (la cueva), y encima el decorado de ese capítulo (la estación, la cúpula, cristales...).
    // Se pasa con Intro, Espacio, E o clic.
    public static class StoryPanels
    {
        // Qué capítulo es cada nivel: lo que va antes del "·" de su nombre.
        public static string Chapter(int level)
        {
            if (level < 0 || level >= LevelLibrary.Levels.Length) return "";
            string name = LevelLibrary.Levels[level].Name;
            int dot = name.IndexOf('·');
            return (dot > 0 ? name.Substring(0, dot) : name).Trim();
        }

        // Sale viñeta en el primer nivel de cada capítulo.
        public static bool StartsChapter(int level) =>
            level >= 0 && level < LevelLibrary.Levels.Length && (level == 0 || Chapter(level) != Chapter(level - 1));

        enum Scene { Valle, DosMundos, Cresta, Cima, Sala, Derrumbe }

        static Scene SceneFor(string chapter)
        {
            if (chapter.StartsWith("Prólogo")) return Scene.Valle;
            if (chapter.StartsWith("Capítulo 1")) return Scene.DosMundos;
            if (chapter.StartsWith("Capítulo 2")) return Scene.Cresta;
            if (chapter.StartsWith("Capítulo 3")) return Scene.Cima;
            if (chapter.StartsWith("Huida")) return Scene.Derrumbe;
            return Scene.Sala;
        }

        static string TextFor(Scene s)
        {
            switch (s)
            {
                case Scene.Valle: return L.T("Nil vive en el refugio del valle. Una noche, la vieja estación de la montaña se enciende por primera vez en muchos años.");
                case Scene.DosMundos: return L.T("Bajo el bosque hay otro mundo: las cuevas, donde un pequeño robot llamado Volt lleva años esperando. Solos no pueden avanzar. Juntos, sí.");
                case Scene.Cresta: return L.T("La planta que da vida al valle se está secando. Para salvarla hay que subir: la cresta del viento, las minas de cristal...");
                case Scene.Cima: return L.T("En la cima el frío lo congela todo. La batería de Volt falla y el núcleo de la estación ruge bajo el hielo.");
                case Scene.Derrumbe: return L.T("La cúpula se ha abierto, pero la estación no aguanta más. ¡Hay que salir antes de que se derrumbe todo!");
                default: return L.T("La Sala de Control. Detrás de esa puerta está la cúpula... y la razón por la que la estación despertó.");
            }
        }

        // Muestra la viñeta y espera a que el jugador pulse una tecla. Va por encima de todo (orden 90).
        public static IEnumerator Show(int level)
        {
            LevelDefinition def = LevelLibrary.Levels[level];
            Scene scene = SceneFor(Chapter(level));
            var root = new GameObject("Viñeta");
            UIKit.MakeCanvas(root, 90);
            UIKit.Fill("Negro", root.transform, UIKit.Night);

            RectTransform frame = UIKit.Panel("Marco", root.transform, UIKit.Center, new Vector2(0f, 46f), new Vector2(392f, 224f), UIKit.Gold, UIKit.Night);
            var pic = UIKit.Rect("Dibujo", frame, UIKit.Center, Vector2.zero, new Vector2(384f, 216f)).gameObject.AddComponent<RawImage>();
            Texture2D tex = Draw(scene, WorldThemes.For(def.Zone), level);
            pic.texture = tex;
            pic.raycastTarget = false;

            string shown = L.T(def.Name);
            int dot = shown.IndexOf('·');
            if (dot > 0) shown = shown.Substring(0, dot).Trim();
            UIKit.Text("Capítulo", root.transform, shown.ToUpperInvariant(), GameFonts.Pixel, 10, TextAnchor.MiddleCenter, UIKit.Gold,
                UIKit.Center, new Vector2(0f, 168f), new Vector2(600f, 16f));
            UIKit.Text("Texto", root.transform, TextFor(scene), GameFonts.Body, 13, TextAnchor.UpperCenter, UIKit.Ink,
                UIKit.Center, new Vector2(0f, -102f), new Vector2(520f, 60f), true);
            Text prompt = UIKit.Text("Seguir", root.transform, L.T("Pulsa Intro para seguir"), GameFonts.Pixel, 8, TextAnchor.MiddleCenter, UIKit.Mist,
                UIKit.Center, new Vector2(0f, -160f), new Vector2(600f, 12f));

            float t = 0f;
            while (true)
            {
                t += Time.unscaledDeltaTime;
                prompt.enabled = Mathf.Repeat(t, 1f) < 0.7f;
                if (scene == Scene.Derrumbe)   // la viñeta de la huida tiembla
                    frame.anchoredPosition = new Vector2(0f, 46f) + Random.insideUnitCircle * 1.5f;
                if (t > 0.5f && (MenuInput.Confirm() || GameInput.JumpPressed() || GameInput.InteractPressed() || MenuInput.LeftClick()))
                    break;
                yield return null;
            }
            GameAudio.Play("palanca", 0.5f);
            Object.Destroy(root);
            Object.Destroy(tex);
        }

        // Cartel con el nombre del nivel sobre el fundido (dura poco y no hay que pulsar nada).
        public static IEnumerator TitleCard(string name)
        {
            var root = new GameObject("Cartel");
            UIKit.MakeCanvas(root, 90);
            Text title = UIKit.Text("Nombre", root.transform, name, GameFonts.Pixel, 14, TextAnchor.MiddleCenter, UIKit.Gold,
                UIKit.Center, Vector2.zero, new Vector2(620f, 60f), true);
            for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                float a = Mathf.Clamp01(Mathf.Min(t / 0.25f, (1.1f - t) / 0.25f));
                title.color = UIKit.WithAlpha(UIKit.Gold, a);
                yield return null;
            }
            Object.Destroy(root);
        }

        // ---------- Dibujo (192 x 108 píxeles, se ve al doble) ----------
        const int W = 192, H = 108, Ground = 56;   // filas 0..55 = cueva (abajo), 56..107 = exterior (arriba)

        static Texture2D Draw(Scene scene, WorldTheme theme, int seed)
        {
            var px = new Color32[W * H];
            var rng = new System.Random(seed * 7919 + 13);

            // Exterior: cielo en degradado y la silueta de montañas del mundo.
            for (int y = Ground; y < H; y++)
            {
                Color c = Color.Lerp(theme.SkyBottom, theme.SkyTop, (y - Ground) / (float)(H - Ground));
                for (int x = 0; x < W; x++) px[y * W + x] = c;
            }
            for (int x = 0; x < W; x++)
            {
                int top = Ground + 4 + Mathf.RoundToInt(theme.HorizonHeight(x / (float)W) * 26f);
                for (int y = Ground; y < top && y < H; y++) px[y * W + x] = theme.HorizonColor;
            }
            // Suelo de hierba / tierra.
            Fill(px, 0, Ground, W, 4, new Color32(0x3E, 0x7A, 0x3F, 0xFF));
            Fill(px, 0, Ground - 3, W, 3, new Color32(0x5A, 0x3A, 0x22, 0xFF));

            // Cueva: fondo oscuro con rocas y gotas de luz.
            Color cave = theme.CaveBack;
            Fill(px, 0, 0, W, Ground - 3, cave);
            Color rock = Color.Lerp(cave, Color.black, 0.35f);
            for (int i = 0; i < 40; i++) Blob(px, rng.Next(W), rng.Next(4, Ground - 6), rng.Next(2, 6), rock);
            Fill(px, 0, 0, W, 6, Color.Lerp(cave, Color.black, 0.5f));

            // Decorado del capítulo.
            switch (scene)
            {
                case Scene.Valle:
                    Stars(px, rng, 30);
                    Station(px, 140, Ground + 18, true);
                    House(px, 30, Ground + 4);
                    break;
                case Scene.DosMundos:
                    Trees(px, rng);
                    Crystals(px, rng, 6, new Color32(0x5B, 0xC8, 0xF0, 0xFF));
                    break;
                case Scene.Cresta:
                    Clouds(px, rng);
                    Plant(px, 150, Ground + 4, true);
                    Crystals(px, rng, 14, new Color32(0xB0, 0x7C, 0xF0, 0xFF));
                    break;
                case Scene.Cima:
                    Snow(px, rng, 90);
                    Station(px, 150, Ground + 16, false);
                    Fill(px, 80, 10, 30, 14, new Color32(0x6E, 0x1F, 0x1F, 0xFF));   // el núcleo, al rojo
                    Blob(px, 95, 17, 5, new Color32(0xFF, 0x5A, 0x3D, 0xFF));
                    break;
                case Scene.Derrumbe:
                    Station(px, 96, Ground + 16, true);
                    for (int i = 0; i < 26; i++) Blob(px, rng.Next(W), rng.Next(8, H - 4), rng.Next(1, 4), new Color32(0x6B, 0x5A, 0x4A, 0xFF));
                    for (int x = 0; x < W; x += 3) px[(Ground - 2) * W + x] = new Color32(0x12, 0x0C, 0x08, 0xFF);   // grieta
                    break;
                default:
                    Screens(px, rng);
                    Station(px, 96, Ground + 18, true);
                    break;
            }

            // Nil arriba y Volt abajo: uno en cada mundo, mirándose.
            Nil(px, 70, Ground + 1);
            Volt(px, 112, 6);

            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        static void Set(Color32[] px, int x, int y, Color c) { if (x >= 0 && x < W && y >= 0 && y < H) px[y * W + x] = c; }

        static void Fill(Color32[] px, int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) Set(px, x, y, c);
        }

        static void Blob(Color32[] px, int cx, int cy, int r, Color c)
        {
            for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r) Set(px, cx + x, cy + y, c);
        }

        // Dibuja una plantilla: cada letra es un color, "." es transparente. La fila 0 es la de arriba.
        static void Sprite(Color32[] px, int x0, int y0, string[] rows, Color32[] palette, string keys)
        {
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++)
                {
                    int k = keys.IndexOf(rows[r][c]);
                    if (k >= 0) Set(px, x0 + c, y0 + rows.Length - 1 - r, palette[k]);
                }
        }

        static readonly Color32 Orange = new Color32(0xEE, 0x6C, 0x2F, 0xFF), Skin = new Color32(0xF2, 0xC2, 0x8C, 0xFF),
            Dark = new Color32(0x07, 0x18, 0x27, 0xFF), Gold = new Color32(0xFF, 0xD3, 0x4E, 0xFF), Steel = new Color32(0x8A, 0x9B, 0xA8, 0xFF),
            Blue = new Color32(0x5B, 0xC8, 0xF0, 0xFF), Glass = new Color32(0xA8, 0xE0, 0xF0, 0xFF), Wall = new Color32(0x4B, 0x63, 0x74, 0xFF);

        static void Nil(Color32[] px, int x, int y) => Sprite(px, x, y, new[]
        {
            ".oooo.", "oooooo", "osssso", ".sdsd.", ".ssss.", ".oooo.", "oooooo", "o.oo.o", ".o..o.", ".d..d.",
        }, new[] { Orange, Skin, Dark }, "osd");

        static void Volt(Color32[] px, int x, int y) => Sprite(px, x, y, new[]
        {
            "...g...", "...s...", ".sssss.", "sbbbbbs", "sbdbdbs", "sbbbbbs", ".sssss.", ".s...s.", "ss...ss",
        }, new[] { Gold, Steel, Blue, Dark }, "gsbd");

        static void Station(Color32[] px, int cx, int y, bool lit)
        {
            Fill(px, cx - 14, y, 28, 12, Wall);
            Blob(px, cx, y + 12, 9, Steel);                 // la cúpula
            Fill(px, cx - 1, y + 21, 2, 6, Steel);          // antena
            Set(px, cx, y + 27, lit ? Gold : Steel);
            for (int i = 0; i < 4; i++) Fill(px, cx - 11 + i * 6, y + 4, 3, 3, lit ? Gold : Dark);
            Fill(px, cx - 2, y, 4, 5, Dark);                // puerta
            for (int yy = Ground; yy < y; yy++) Set(px, cx + 16, yy, Steel);   // poste
        }

        static void House(Color32[] px, int x, int y)
        {
            Fill(px, x, y, 16, 9, new Color32(0x7A, 0x4E, 0x2C, 0xFF));
            for (int i = 0; i < 9; i++) Fill(px, x - 2 + i, y + 9 + i, 20 - i * 2, 1, new Color32(0x9C, 0x3B, 0x2A, 0xFF));
            Fill(px, x + 10, y + 3, 3, 3, Gold);
            Fill(px, x + 3, y, 3, 5, Dark);
        }

        static void Stars(Color32[] px, System.Random rng, int n)
        {
            for (int i = 0; i < n; i++) Set(px, rng.Next(W), rng.Next(Ground + 30, H), i % 4 == 0 ? Gold : Glass);
        }

        static void Snow(Color32[] px, System.Random rng, int n)
        {
            for (int i = 0; i < n; i++) Set(px, rng.Next(W), rng.Next(Ground + 2, H), Color.white);
            Fill(px, 0, Ground, W, 3, new Color32(0xE8, 0xF4, 0xFA, 0xFF));
        }

        static void Clouds(Color32[] px, System.Random rng)
        {
            for (int i = 0; i < 5; i++)
            {
                int x = rng.Next(W), y = rng.Next(Ground + 30, H - 6);
                for (int k = 0; k < 4; k++) Blob(px, x + k * 4, y + (k % 2), 3, new Color32(0xE6, 0xEE, 0xF2, 0xFF));
            }
        }

        static void Trees(Color32[] px, System.Random rng)
        {
            for (int x = 6; x < W; x += 22 + rng.Next(8))
            {
                if (x > 60 && x < 84) continue;   // hueco para Nil
                Fill(px, x, Ground + 4, 2, 6, new Color32(0x5A, 0x3A, 0x22, 0xFF));
                Blob(px, x + 1, Ground + 13, 5, new Color32(0x2E, 0x6B, 0x3A, 0xFF));
                Blob(px, x - 1, Ground + 11, 3, new Color32(0x3E, 0x8A, 0x4A, 0xFF));
            }
        }

        static void Crystals(Color32[] px, System.Random rng, int n, Color32 color)
        {
            for (int i = 0; i < n; i++)
            {
                int x = rng.Next(4, W - 4), h = rng.Next(3, 8);
                if (x > 104 && x < 124) continue;   // hueco para Volt
                for (int k = 0; k < h; k++) Fill(px, x - (h - k) / 3, 6 + k, 1 + 2 * ((h - k) / 3), 1, color);
            }
        }

        static void Plant(Color32[] px, int x, int y, bool dry)
        {
            Color32 leaf = dry ? new Color32(0x9C, 0x8A, 0x3A, 0xFF) : new Color32(0x62, 0xB5, 0x6B, 0xFF);
            Fill(px, x, y, 2, 16, new Color32(0x5A, 0x6A, 0x2A, 0xFF));
            for (int i = 0; i < 4; i++) { Blob(px, x - 3, y + 5 + i * 3, 2, leaf); Blob(px, x + 4, y + 6 + i * 3, 2, leaf); }
            Blob(px, x + 1, y + 18, 3, dry ? new Color32(0xB0, 0x5A, 0x3A, 0xFF) : Gold);
        }

        static void Screens(Color32[] px, System.Random rng)
        {
            for (int i = 0; i < 6; i++)
            {
                int x = 8 + i * 30, y = 18;
                Fill(px, x, y, 20, 14, Dark);
                Fill(px, x + 1, y + 1, 18, 12, new Color32(0x1E, 0x5A, 0x4A, 0xFF));
                for (int l = 0; l < 4; l++) Fill(px, x + 3, y + 3 + l * 3, 4 + rng.Next(10), 1, new Color32(0x7C, 0xF0, 0xB0, 0xFF));
            }
        }
    }
}
