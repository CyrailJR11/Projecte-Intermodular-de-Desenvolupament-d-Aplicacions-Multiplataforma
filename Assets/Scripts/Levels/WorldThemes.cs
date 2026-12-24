using UnityEngine;

namespace EntreDosMons.Levels
{
    // Los MUNDOS del juego. Cada zona del mapa tiene su aspecto: color del cielo, montañas del fondo,
    // tono de la tierra y de la roca, luz, partículas (hojas, nieve, chispas...) y su música.
    // El LevelBuilder pide el tema del nivel con WorldThemes.For(zona) y lo aplica (WorldThemeView).
    //
    // [POO · Abstracción] WorldTheme dice QUÉ tiene que tener un mundo, sin decir cómo es ninguno.
    // [POO · Herencia] Cada mundo (Bosque, Cresta, Minas, Cima, Nucli, Observatorio) es una subclase.
    // [POO · Polimorfismo] El resto del juego solo usa WorldTheme: no sabe en qué mundo está y no le hace falta.
    public abstract class WorldTheme
    {
        public abstract string Name { get; }

        // Cielo del bosque (degradado de arriba a abajo) y fondo de la cueva.
        public abstract Color SkyTop { get; }
        public abstract Color SkyBottom { get; }
        public abstract Color CaveBack { get; }

        // Color con el que se tiñen los tiles de cada mundo (blanco = sin cambiar).
        public abstract Color ExteriorTint { get; }
        public abstract Color CaveTint { get; }

        // Silueta del horizonte (montañas, cristales, antenas...) y su color.
        public abstract Color HorizonColor { get; }
        public abstract float HorizonHeight(float x);   // x de 0 a 1 → altura de 0 a 1

        // Luz ambiente.
        public virtual Color ExteriorLight => Color.white;
        public virtual float ExteriorIntensity => 1f;
        public virtual Color CaveLight => new Color(0.75f, 0.85f, 1f);
        public virtual float CaveIntensity => 0.12f;

        // Partículas de ambiente (null = ninguna).
        public virtual Ambience ExteriorAmbience => null;
        public virtual Ambience CaveAmbience => null;

        // Música (archivos de Assets/Resources/Audio).
        public abstract string ExteriorMusic { get; }
        public virtual string CaveMusic => "musica_estacion";

        // Herramienta para las siluetas: ruido suave hecho con senos (siempre igual para el mismo mundo).
        protected static float Wave(float x, float a, float b, float c) =>
            0.5f + 0.25f * Mathf.Sin(x * a) + 0.15f * Mathf.Sin(x * b + 1.3f) + 0.1f * Mathf.Sin(x * c + 4.1f);
    }

    // Descripción de unas partículas de ambiente. La pinta WorldThemeView con un ParticleSystem.
    public class Ambience
    {
        public Color Color = Color.white;
        public float Rate = 6f;          // partículas por segundo cada 10 casillas
        public Vector2 Velocity = new Vector2(0f, -0.5f);
        public float Size = 0.12f;
        public float Lifetime = 8f;
        public float Wobble = 0.3f;      // cuánto se mueven de lado a lado
        public bool Glow;                // brillan en la oscuridad (cristales, chispas)
    }

    // ---------------------------------------------------------------------------------------------
    public sealed class BosqueTheme : WorldTheme
    {
        public override string Name => "Bosc de les Arrels";
        public override Color SkyTop => new Color32(0x4B, 0x89, 0xA6, 255);
        public override Color SkyBottom => new Color32(0xA8, 0xD8, 0xC8, 255);
        public override Color CaveBack => new Color32(0x10, 0x22, 0x1C, 255);
        public override Color ExteriorTint => Color.white;
        public override Color CaveTint => new Color(0.85f, 1f, 0.9f);
        public override Color HorizonColor => new Color32(0x3E, 0x7A, 0x5A, 255);
        public override float HorizonHeight(float x) => 0.35f + 0.3f * Wave(x * 9f, 1.7f, 4.3f, 9.1f);   // colinas
        public override Ambience ExteriorAmbience => new Ambience
            { Color = new Color32(0x9C, 0xC5, 0x5A, 255), Rate = 3f, Velocity = new Vector2(0.6f, -0.6f), Size = 0.14f, Wobble = 0.6f };
        public override Ambience CaveAmbience => new Ambience
            { Color = new Color32(0x9E, 0xE6, 0xB0, 255), Rate = 2f, Velocity = new Vector2(0f, 0.15f), Size = 0.08f, Glow = true };
        public override string ExteriorMusic => "musica_bosque";
    }

    public sealed class CrestaTheme : WorldTheme
    {
        public override string Name => "Carena del Vent";
        public override Color SkyTop => new Color32(0x2F, 0x5D, 0x8A, 255);
        public override Color SkyBottom => new Color32(0xF2, 0xC6, 0x8E, 255);   // atardecer ventoso
        public override Color CaveBack => new Color32(0x1C, 0x1A, 0x26, 255);
        public override Color ExteriorTint => new Color(1f, 0.93f, 0.82f);
        public override Color CaveTint => new Color(0.92f, 0.9f, 1f);
        public override Color HorizonColor => new Color32(0x5B, 0x4E, 0x6E, 255);
        public override float HorizonHeight(float x) => 0.25f + 0.65f * Mathf.Abs(Mathf.Sin(x * 11f)) * Wave(x * 5f, 2f, 5f, 7f);   // picos
        public override Color ExteriorLight => new Color(1f, 0.92f, 0.82f);
        public override Ambience ExteriorAmbience => new Ambience
            { Color = new Color(1f, 1f, 1f, 0.6f), Rate = 10f, Velocity = new Vector2(4f, 0f), Size = 0.05f, Lifetime = 5f, Wobble = 0.1f };
        public override string ExteriorMusic => "musica_cumbre";
    }

    public sealed class MinasTheme : WorldTheme
    {
        public override string Name => "Mines de Cristall";
        public override Color SkyTop => new Color32(0x22, 0x2E, 0x4F, 255);
        public override Color SkyBottom => new Color32(0x6E, 0x7F, 0xB8, 255);
        public override Color CaveBack => new Color32(0x14, 0x10, 0x2A, 255);
        public override Color ExteriorTint => new Color(0.88f, 0.9f, 1f);
        public override Color CaveTint => new Color(0.85f, 0.8f, 1f);
        public override Color HorizonColor => new Color32(0x3A, 0x35, 0x66, 255);
        public override float HorizonHeight(float x)   // cristales puntiagudos
        {
            float t = Mathf.Repeat(x * 23f, 1f);
            return 0.2f + 0.6f * Wave(Mathf.Floor(x * 23f), 3.1f, 7.7f, 1.3f) * (1f - Mathf.Abs(t - 0.5f) * 2f);
        }
        public override Color CaveLight => new Color(0.8f, 0.7f, 1f);
        public override float CaveIntensity => 0.16f;
        public override Ambience CaveAmbience => new Ambience
            { Color = new Color32(0xC9, 0xA8, 0xFF, 255), Rate = 6f, Velocity = new Vector2(0f, 0.1f), Size = 0.07f, Glow = true, Wobble = 0.2f };
        public override string ExteriorMusic => "musica_cumbre";
        public override string CaveMusic => "musica_nucleo";
    }

    public sealed class CimaTheme : WorldTheme
    {
        public override string Name => "Cim Glaçat";
        public override Color SkyTop => new Color32(0x8F, 0xB4, 0xD0, 255);
        public override Color SkyBottom => new Color32(0xF5, 0xF0, 0xF0, 255);
        public override Color CaveBack => new Color32(0x16, 0x24, 0x33, 255);
        public override Color ExteriorTint => new Color(0.92f, 0.97f, 1.08f);
        public override Color CaveTint => new Color(0.8f, 0.92f, 1f);
        public override Color HorizonColor => new Color32(0xD9, 0xE6, 0xF0, 255);
        public override float HorizonHeight(float x) => 0.3f + 0.6f * Mathf.Abs(Mathf.Sin(x * 7f + 0.4f)) * Wave(x * 3f, 1.5f, 3.5f, 6f);
        public override Color ExteriorLight => new Color(0.92f, 0.96f, 1f);
        public override Ambience ExteriorAmbience => new Ambience
            { Color = Color.white, Rate = 14f, Velocity = new Vector2(0.4f, -1.2f), Size = 0.09f, Wobble = 0.5f };
        public override string ExteriorMusic => "musica_cumbre";
    }

    public sealed class NucliTheme : WorldTheme
    {
        public override string Name => "Nucli";
        public override Color SkyTop => new Color32(0x3A, 0x1E, 0x1A, 255);
        public override Color SkyBottom => new Color32(0xC0, 0x5A, 0x2E, 255);   // resplandor del núcleo
        public override Color CaveBack => new Color32(0x22, 0x12, 0x0E, 255);
        public override Color ExteriorTint => new Color(1f, 0.85f, 0.75f);
        public override Color CaveTint => new Color(1f, 0.82f, 0.7f);
        public override Color HorizonColor => new Color32(0x2A, 0x16, 0x14, 255);
        public override float HorizonHeight(float x)   // chimeneas y naves
        {
            float block = Mathf.Floor(x * 18f);
            return 0.2f + 0.5f * Mathf.Round(Wave(block, 2.3f, 5.9f, 11f) * 4f) / 4f;
        }
        public override Color ExteriorLight => new Color(1f, 0.8f, 0.65f);
        public override float ExteriorIntensity => 0.85f;
        public override Color CaveLight => new Color(1f, 0.6f, 0.4f);
        public override float CaveIntensity => 0.15f;
        public override Ambience ExteriorAmbience => new Ambience
            { Color = new Color32(0xFF, 0xB0, 0x60, 255), Rate = 5f, Velocity = new Vector2(0.2f, 0.8f), Size = 0.06f, Glow = true };
        public override Ambience CaveAmbience => new Ambience
            { Color = new Color32(0xFF, 0xD3, 0x4E, 255), Rate = 5f, Velocity = new Vector2(0f, 1.2f), Size = 0.05f, Lifetime = 3f, Glow = true };
        public override string ExteriorMusic => "musica_nucleo";
        public override string CaveMusic => "musica_nucleo";
    }

    public sealed class ObservatorioTheme : WorldTheme
    {
        public override string Name => "Observatori";
        public override Color SkyTop => new Color32(0x07, 0x18, 0x27, 255);
        public override Color SkyBottom => new Color32(0x17, 0x3F, 0x55, 255);   // noche estrellada
        public override Color CaveBack => new Color32(0x08, 0x10, 0x1C, 255);
        public override Color ExteriorTint => new Color(0.78f, 0.85f, 1f);
        public override Color CaveTint => new Color(0.8f, 0.9f, 1f);
        public override Color HorizonColor => new Color32(0x10, 0x2B, 0x3A, 255);
        public override float HorizonHeight(float x)   // la cúpula y las antenas
        {
            float d = Mathf.Abs(x - 0.7f) / 0.12f;
            float dome = d < 1f ? Mathf.Sqrt(1f - d * d) * 0.8f : 0f;
            float antenna = Mathf.Repeat(x * 9f, 1f) < 0.04f ? 0.9f : 0f;
            return Mathf.Max(0.15f + 0.1f * Wave(x * 4f, 2f, 5f, 9f), Mathf.Max(dome, antenna));
        }
        public override Color ExteriorLight => new Color(0.7f, 0.8f, 1f);
        public override float ExteriorIntensity => 0.6f;
        public override Ambience ExteriorAmbience => new Ambience
            { Color = new Color(1f, 1f, 0.85f), Rate = 4f, Velocity = Vector2.zero, Size = 0.06f, Lifetime = 4f, Glow = true, Wobble = 0f };
        public override string ExteriorMusic => "musica_estacion";
    }

    // Elige el mundo a partir de la zona del nivel ("Cim Glaçat / Nucli" → la primera parte manda).
    public static class WorldThemes
    {
        public static WorldTheme Current { get; private set; } = new BosqueTheme();

        public static WorldTheme For(string zone)
        {
            string z = (zone ?? "").Split('/')[0];
            if (z.Contains("Carena")) return new CrestaTheme();
            if (z.Contains("Mines")) return new MinasTheme();
            if (z.Contains("Cim")) return new CimaTheme();
            if (z.Contains("Nucli")) return new NucliTheme();
            if (z.Contains("Observatori") || z.Contains("Sala")) return new ObservatorioTheme();
            return new BosqueTheme();
        }

        public static WorldTheme Use(string zone) => Current = For(zone);
    }
}
