using System.Collections.Generic;
using UnityEngine;

namespace EntreDosMons.Mechanics
{
    // Caja de metal ('A' en el mapa, en las cuevas) para el IMÁN de Volt (idea 4).
    // [POO · Herencia] Es una PushableBox (Nil también la puede empujar) que además se deja ATRAER:
    // Volt pulsa G y, si la caja está en su misma fila, a 6 casillas como mucho y sin nada en medio,
    // se arrastra por el suelo hasta quedar a su lado. Si por el camino se queda sin suelo, cae recta
    // (así sirve de escalón en un foso). El simulador de niveles hace lo mismo (LevelSolver, "imán").
    public class MetalBox : PushableBox
    {
        public const int Range = 6;
        public static readonly List<MetalBox> All = new List<MetalBox>();

        [SerializeField] float pullSpeed = 5f;

        public bool IsPulled { get; private set; }
        float targetX, pullDir, stuckTimer;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        // Empieza a acercarse a "to" hasta quedar en la casilla de al lado.
        public void PullTowards(Vector2 to)
        {
            float voltCell = Mathf.Floor(to.x) + 0.5f;
            pullDir = Mathf.Sign(voltCell - body.position.x);
            targetX = voltCell - pullDir;          // la casilla de al lado de Volt
            if (Mathf.Abs(targetX - body.position.x) < 0.05f) return;
            IsPulled = true;
            snapping = false;
            stuckTimer = 0f;
            Freeze(false);
        }

        protected override void FixedUpdate()
        {
            if (!IsPulled) { base.FixedUpdate(); return; }
            float x = body.position.x;
            bool arrived = (targetX - x) * pullDir <= 0.02f;
            if (!IsResting())
            {
                // Sin suelo: cae recta en la casilla en la que está.
                StopPull();
                body.position = new Vector2(Mathf.Floor(x) + 0.5f, body.position.y);
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                return;
            }
            stuckTimer = Mathf.Abs(body.linearVelocity.x) < 0.2f ? stuckTimer + Time.fixedDeltaTime : 0f;
            if (arrived || IsBlocked(pullDir) || stuckTimer > 0.3f) { StopPull(); return; }
            body.linearVelocity = new Vector2(pullDir * pullSpeed, body.linearVelocity.y);
        }

        void StopPull()
        {
            IsPulled = false;
            snapping = true;    // PushableBox la recoloca en el centro de la casilla y la vuelve a congelar
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }

        public override void ResetPosition()
        {
            IsPulled = false;
            base.ResetPosition();
        }

        // La caja de metal que Volt puede atraer ahora (la más cercana, mejor si está hacia donde mira).
        public static MetalBox FindFor(PlayerCharacter p)
        {
            MetalBox best = null;
            float bestScore = float.MaxValue;
            int solid = LayerMask.GetMask("Suelo");
            Vector2 from = p.Center;
            foreach (MetalBox box in All)
            {
                if (box.IsPulled) continue;
                Vector2 at = box.body.position;
                float dx = at.x - from.x;
                if (Mathf.Abs(at.y - from.y) > 0.6f || Mathf.Abs(dx) > Range + 0.5f || Mathf.Abs(dx) < 1.5f) continue;
                // Nada en medio (la propia caja no cuenta).
                bool clear = true;
                foreach (RaycastHit2D hit in Physics2D.LinecastAll(from, at, solid))
                {
                    if (hit.collider == box.col || hit.collider.GetComponentInParent<PlayerCharacter>() != null) continue;
                    clear = false;
                    break;
                }
                if (!clear) continue;
                float score = Mathf.Abs(dx) + (Mathf.Sign(dx) == p.Facing ? 0f : 3f);
                if (score < bestScore) { best = box; bestScore = score; }
            }
            return best;
        }
    }
}
