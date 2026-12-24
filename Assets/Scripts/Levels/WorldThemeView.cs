using UnityEngine;
using UnityEngine.Tilemaps;

namespace EntreDosMons.Levels
{
    // Pinta un WorldTheme en el nivel: cielo con degradado, siluetas del horizonte, fondo de la cueva,
    // color de los tiles de cada mundo, color de la cámara y partículas de ambiente. Todo se genera por código
    // (texturas incluidas), así que no hace falta ningún dibujo nuevo.
    public static class WorldThemeView
    {
        const int SkyOrder = -100, FarOrder = -95, NearOrder = -90;

        // caveTopRow: fila del texto donde empieza la roca de la cueva (-1 si el nivel no tiene cueva).
        public static void Apply(WorldTheme theme, Transform parent, int width, int height, int caveTopRow, params Tilemap[] maps)
        {
            float split = caveTopRow >= 0 ? height - caveTopRow : 0f;   // altura (en casillas) donde empieza el bosque
            float skyHeight = height - split;

            // Cielo: degradado de arriba a abajo, más ancho que el nivel para que no se vean los bordes.
            Sprite(parent, "Cielo", Gradient(theme.SkyBottom, theme.SkyTop), SkyOrder,
                new Vector2(width / 2f, split + skyHeight / 2f + 4f), new Vector2(width + 40f, skyHeight + 16f));

            // Horizonte: dos capas de silueta (la de lejos, más clara y más alta).
            Color far = Color.Lerp(theme.HorizonColor, theme.SkyBottom, 0.55f);
            Sprite(parent, "Horizonte lejano", Silhouette(theme, far, width + 40, 0.37f), FarOrder,
                new Vector2(width / 2f, split + 2.5f + 4.5f), new Vector2(width + 40f, 9f));
            Sprite(parent, "Horizonte", Silhouette(theme, theme.HorizonColor, width + 40, 0f), NearOrder,
                new Vector2(width / 2f, split + 2.5f + 3f), new Vector2(width + 40f, 6f));

            // Fondo de la cueva.
            if (caveTopRow >= 0)
                Sprite(parent, "Fondo de la cueva", Gradient(theme.CaveBack * 0.7f, theme.CaveBack), SkyOrder,
                    new Vector2(width / 2f, split / 2f), new Vector2(width + 40f, split + 2f));

            // Tiles teñidos con el color de cada mundo.
            foreach (Tilemap map in maps)
            {
                if (map == null) continue;
                BoundsInt bounds = map.cellBounds;
                foreach (Vector3Int cell in bounds.allPositionsWithin)
                {
                    if (!map.HasTile(cell)) continue;
                    map.SetTileFlags(cell, TileFlags.None);
                    map.SetColor(cell, cell.y + 0.5f < split ? theme.CaveTint : theme.ExteriorTint);
                }
            }

            if (Camera.main != null) Camera.main.backgroundColor = theme.SkyTop;

            // Partículas de ambiente.
            if (theme.ExteriorAmbience != null)
                Particles(parent, "Ambiente del bosque", theme.ExteriorAmbience, new Rect(0f, split, width, skyHeight));
            if (caveTopRow >= 0 && theme.CaveAmbience != null)
                Particles(parent, "Ambiente de la cueva", theme.CaveAmbience, new Rect(0f, 1f, width, split - 3f));
        }

        // ---------- Piezas ----------

        static void Sprite(Transform parent, string name, Texture2D texture, int order, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 5f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 1f);
            sr.sortingOrder = order;
            go.transform.localScale = new Vector3(size.x / texture.width, size.y / texture.height, 1f);
        }

        static Texture2D Gradient(Color bottom, Color top)
        {
            var tex = new Texture2D(1, 32) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 32; y++) tex.SetPixel(0, y, Color.Lerp(bottom, top, y / 31f));
            tex.Apply();
            return tex;
        }

        // 8 píxeles por casilla (pixel art): la silueta se lee "a cuadritos" como el resto del juego.
        static Texture2D Silhouette(WorldTheme theme, Color color, int widthInTiles, float shift)
        {
            int w = widthInTiles * 8, h = 48;
            var tex = new Texture2D(w, h) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int x = 0; x < w; x++)
            {
                float top = Mathf.Clamp01(theme.HorizonHeight(Mathf.Repeat((float)x / w + shift, 1f))) * h;
                for (int y = 0; y < h; y++) tex.SetPixel(x, y, y < top ? color : clear);
            }
            tex.Apply();
            return tex;
        }

        static void Particles(Transform parent, string name, Ambience a, Rect area)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(area.center.x, area.center.y, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = a.Lifetime;
            main.startSpeed = 0f;
            main.startSize = a.Size;
            main.startColor = a.Color;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;

            var emission = ps.emission;
            emission.rateOverTime = a.Rate * area.width / 10f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.width, area.height, 0.1f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(a.Velocity.x - a.Wobble, a.Velocity.x + a.Wobble);
            velocity.y = new ParticleSystem.MinMaxCurve(a.Velocity.y - a.Wobble * 0.5f, a.Velocity.y + a.Wobble * 0.5f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new UnityEngine.Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find(a.Glow ? "Universal Render Pipeline/2D/Sprite-Unlit-Default" : "Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) renderer.material = new Material(shader);
            renderer.sortingOrder = a.Glow ? 5 : -80;
            ps.Play();
        }
    }
}
