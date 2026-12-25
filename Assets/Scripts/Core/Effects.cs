using System.Collections.Generic;
using UnityEngine;

namespace EntreDosMons
{
    // ================================================================================================
    // Pulido visual (idea 2): partículas de píxeles y temblor de cámara, todo por código.
    //   Effects.Dust(pies)              → polvo al saltar
    //   Effects.Burst(centro, color)    → estallido de píxeles al perder una vida
    //   Effects.Sparks(posición, color) → chispas (imán, gancho, prensas)
    //   Effects.Shake(fuerza, tiempo)   → la cámara tiembla (se puede quitar en Opciones > Temblor de cámara)
    // Las "partículas" son cuadraditos (SpriteRenderer) que se mueven solos: así se ven pixeladas como el resto
    // del juego y no hace falta configurar ningún material ni ParticleSystem.
    // ================================================================================================
    public static class Effects
    {
        static Sprite pixel;

        public static Sprite Pixel
        {
            get
            {
                if (pixel == null)
                {
                    var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                    tex.SetPixel(0, 0, Color.white);
                    tex.Apply();
                    pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 8f);   // 1 píxel = 1/8 de casilla
                }
                return pixel;
            }
        }

        public static void Dust(Vector2 feet, float gravityDir = 1f) =>
            PixelBurst.Spawn(feet, new Color32(0xD7, 0xC8, 0xA8, 0xFF), 8, 1.8f, 0.35f, -3f * gravityDir, new Vector2(0f, 0.8f * gravityDir));

        public static void Burst(Vector2 center, Color color) =>
            PixelBurst.Spawn(center, color, 26, 5f, 0.7f, -9f, Vector2.zero);

        public static void Sparks(Vector2 at, Color color) =>
            PixelBurst.Spawn(at, color, 10, 3.5f, 0.35f, -6f, Vector2.zero);

        public static void Shake(float strength, float time)
        {
            if (!GameSettings.ScreenShake) return;
            CameraFollow2D.AddShake(strength, time);
        }

        // Temblor solo si la cosa que lo provoca está cerca de la cámara (una prensa lejana no mueve la pantalla).
        public static void ShakeNear(Vector2 at, float strength, float time, float range = 9f)
        {
            Camera cam = Camera.main;
            if (cam == null || Vector2.Distance(cam.transform.position, at) > range) return;
            Shake(strength, time);
        }
    }

    // Un grupo de cuadraditos que salen disparados, caen y se desvanecen. Se destruye solo.
    public class PixelBurst : MonoBehaviour
    {
        struct Bit { public Transform t; public SpriteRenderer sr; public Vector2 v; }

        readonly List<Bit> bits = new List<Bit>();
        float life, age, gravity;

        public static PixelBurst Spawn(Vector2 at, Color color, int count, float speed, float life, float gravity, Vector2 bias)
        {
            var go = new GameObject("Particulas");
            go.transform.position = at;
            var burst = go.AddComponent<PixelBurst>();
            burst.life = life;
            burst.gravity = gravity;
            for (int i = 0; i < count; i++)
            {
                var b = new GameObject("p").transform;
                b.SetParent(go.transform, false);
                var sr = b.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = Effects.Pixel;
                sr.sortingOrder = 30;
                Color c = color;
                float shade = Random.Range(0.75f, 1.1f);
                sr.color = new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
                Vector2 dir = Random.insideUnitCircle.normalized;
                burst.bits.Add(new Bit { t = b, sr = sr, v = dir * Random.Range(speed * 0.4f, speed) + bias });
            }
            return burst;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            float alpha = 1f - age / life;
            if (alpha <= 0f) { Destroy(gameObject); return; }
            for (int i = 0; i < bits.Count; i++)
            {
                Bit b = bits[i];
                b.v.y += gravity * dt;
                b.t.localPosition += (Vector3)(b.v * dt);
                Color c = b.sr.color;
                c.a = alpha;
                b.sr.color = c;
                bits[i] = b;
            }
        }
    }

    // Luz que parpadea un poco (fuego, setas, pantallas viejas). Va con una Light2D en el mismo objeto.
    public class LightFlicker : MonoBehaviour
    {
        public float amount = 0.25f, speed = 9f;
        UnityEngine.Rendering.Universal.Light2D light2D;
        float baseIntensity, seed;

        void Start()
        {
            light2D = GetComponent<UnityEngine.Rendering.Universal.Light2D>();
            if (light2D != null) baseIntensity = light2D.intensity;
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (light2D == null) return;
            float n = Mathf.PerlinNoise(seed, Time.time * speed);
            light2D.intensity = baseIntensity * (1f - amount + n * amount * 2f);
        }
    }
}
