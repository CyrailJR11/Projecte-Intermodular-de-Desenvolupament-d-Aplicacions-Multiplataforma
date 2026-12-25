using System.Collections.Generic;
using UnityEngine;

namespace EntreDosMons.Mechanics
{
    // Anilla de hierro ('O' en el mapa) para el GANCHO de Nil (idea 4).
    // Nil pulsa F cerca de una anilla (a 5,5 casillas como mucho, más arriba o a su altura y sin nada en medio):
    // el gancho sale disparado, tira de él hasta la casilla de debajo de la anilla y se queda colgado.
    // Desde ahí: Saltar = salto completo, abajo o F = soltarse.
    // El simulador de niveles (LevelSolver.Hook) usa las mismas medidas.
    public class HookRing : MonoBehaviour
    {
        public const float Range = 5.5f;
        public static readonly List<HookRing> All = new List<HookRing>();

        [SerializeField] Color ropeColor = new Color32(0xA8, 0xBD, 0xC7, 0xFF);

        public PlayerCharacter Holder { get; private set; }
        public Vector2 Anchor => transform.position;
        public Vector2 HangPoint => Anchor + Vector2.down;   // centro de la casilla de debajo

        LineRenderer line;
        static Material lineMaterial;

        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); if (Holder != null) Holder.DetachHook(); }

        void Awake()
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = 0.07f;
            line.startColor = line.endColor = ropeColor;
            line.sortingOrder = 9;
            if (lineMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader != null) lineMaterial = new Material(shader);
            }
            line.sharedMaterial = lineMaterial;
            line.enabled = false;
        }

        public void SetHolder(PlayerCharacter p)
        {
            Holder = p;
            line.enabled = p != null;
        }

        void LateUpdate()
        {
            if (Holder == null) return;
            line.SetPosition(0, Anchor);
            line.SetPosition(1, Holder.Center);
        }

        // La anilla más cercana a la que puede engancharse este personaje (o null).
        public static HookRing FindFor(PlayerCharacter p)
        {
            HookRing best = null;
            float bestDist = float.MaxValue;
            int solid = LayerMask.GetMask("Suelo");
            foreach (HookRing ring in All)
            {
                if (ring.Holder != null) continue;
                Vector2 from = p.Center;
                if (ring.Anchor.y < from.y - 0.5f) continue;              // tiene que estar arriba o a su altura
                float d = Vector2.Distance(from, ring.Anchor);
                if (d > Range || d >= bestDist) continue;
                if (Vector2.Distance(from, ring.HangPoint) < 0.3f) continue;   // ya está colgado ahí
                RaycastHit2D hit = Physics2D.Linecast(from, ring.Anchor, solid);
                if (hit.collider != null && hit.collider.GetComponentInParent<PlayerCharacter>() == null) continue;
                best = ring;
                bestDist = d;
            }
            return best;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.66f, 0.74f, 0.78f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, Range);
        }
    }
}
