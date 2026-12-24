using System.Collections.Generic;
using UnityEngine;

namespace EntreDosMons.Mechanics
{
    // Elementos que se mueven y hacen los niveles más dinámicos. Todos los crea el LevelBuilder por código
    // a partir del mapa ('_' plataforma móvil, 'u' plataforma que se derrumba, 'i' estalactita que cae).
    //
    // [POO · Abstracción] DynamicObject guarda lo común: su sprite, su caja de choque, su posición de salida,
    // y un "ciclo" que vuelve a empezar (Reaparecer). Cada subclase decide CÓMO se mueve en Tick().
    // [POO · Herencia] MovingPlatform, CrumblingPlatform y FallingStalactite heredan de DynamicObject.
    // [POO · Polimorfismo] FixedUpdate() de la base llama a Tick() y Unity no sabe (ni le importa) de qué tipo es.
    public abstract class DynamicObject : MonoBehaviour
    {
        protected SpriteRenderer view;
        protected BoxCollider2D box;
        protected Rigidbody2D body;
        protected Vector2 home;   // dónde estaba al principio (para volver a aparecer)

        // Lo llama el LevelBuilder justo después de crearlo.
        public virtual void Setup(Sprite sprite, Vector2 size, int layer)
        {
            gameObject.layer = layer;
            home = transform.position;
            view = gameObject.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.drawMode = sprite != null ? SpriteDrawMode.Tiled : SpriteDrawMode.Simple;
            if (sprite != null) view.size = size;
            view.sortingOrder = 2;
            body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            box = gameObject.AddComponent<BoxCollider2D>();
            box.size = size;
        }

        void FixedUpdate() => Tick(Time.fixedDeltaTime);

        // Obligatorio: cada tipo se mueve a su manera.
        protected abstract void Tick(float dt);

        // Vuelve a su sitio y al estado del principio.
        protected virtual void Respawn()
        {
            transform.position = home;
            body.position = home;
            view.enabled = true;
            box.enabled = true;
        }

        // Personajes que están de pie encima (o colgados debajo, si es Volt con la gravedad al revés).
        protected List<PlayerCharacter> Riders()
        {
            var list = new List<PlayerCharacter>();
            Vector2 size = new Vector2(box.size.x - 0.1f, 0.25f);
            foreach (float side in new[] { 1f, -1f })
            {
                Vector2 probe = body.position + new Vector2(0f, side * (box.size.y / 2f + 0.12f));
                foreach (Collider2D hit in Physics2D.OverlapBoxAll(probe, size, 0f))
                {
                    var who = hit.GetComponentInParent<PlayerCharacter>();
                    if (who != null && !list.Contains(who)) list.Add(who);
                }
            }
            return list;
        }
    }

    // '_' Plataforma móvil: va y viene por su recorrido y lleva encima a quien esté de pie.
    public sealed class MovingPlatform : DynamicObject
    {
        float from, to, speed = 2.2f, wait;
        int direction = 1;

        public void Route(float leftX, float rightX)
        {
            from = leftX; to = rightX;
        }

        protected override void Tick(float dt)
        {
            if (wait > 0f) { wait -= dt; return; }
            Vector2 pos = body.position;
            float target = direction > 0 ? to : from;
            float step = Mathf.MoveTowards(pos.x, target, speed * dt) - pos.x;
            if (Mathf.Approximately(pos.x + step, target)) { direction = -direction; wait = 0.6f; }
            Vector2 delta = new Vector2(step, 0f);
            foreach (PlayerCharacter rider in Riders()) rider.Body.position += delta;   // los lleva encima
            body.MovePosition(pos + delta);
        }
    }

    // 'u' Plataforma que se derrumba: tiembla un momento al pisarla, cae, y al rato vuelve a salir.
    public sealed class CrumblingPlatform : DynamicObject
    {
        const float ShakeTime = 0.55f, GoneTime = 3f;
        float timer;
        enum State { Firme, Temblando, Caida }
        State state = State.Firme;

        protected override void Tick(float dt)
        {
            switch (state)
            {
                case State.Firme:
                    if (Riders().Count > 0) { state = State.Temblando; timer = ShakeTime; }
                    break;
                case State.Temblando:
                    timer -= dt;
                    transform.position = home + new Vector2(Mathf.Sin(Time.time * 60f) * 0.04f, 0f);
                    if (timer <= 0f)
                    {
                        state = State.Caida; timer = GoneTime;
                        view.enabled = false; box.enabled = false;
                        GameAudio.Play("dano");
                    }
                    break;
                case State.Caida:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Firme; Respawn(); }
                    break;
            }
        }
    }

    // 'i' Estalactita: cuando un personaje pasa por debajo, tiembla, cae y hace daño. Después vuelve a crecer.
    public sealed class FallingStalactite : DynamicObject
    {
        const float Warning = 0.35f, RegrowTime = 2.5f, Gravity = 30f;
        float timer, fallSpeed, floorY;
        enum State { Colgada, Avisando, Cayendo, Rota }
        State state = State.Colgada;

        public override void Setup(Sprite sprite, Vector2 size, int layer)
        {
            base.Setup(sprite, size, layer);
            box.isTrigger = true;
            box.size = new Vector2(size.x * 0.5f, size.y * 0.8f);
            floorY = home.y - 8f;   // la cueva mide 7 casillas: más abajo ya no hay nada que romper
        }

        protected override void Tick(float dt)
        {
            switch (state)
            {
                case State.Colgada:
                    if (SomeoneBelow()) { state = State.Avisando; timer = Warning; }
                    break;
                case State.Avisando:
                    timer -= dt;
                    transform.position = home + new Vector2(Mathf.Sin(Time.time * 70f) * 0.05f, 0f);
                    if (timer <= 0f) { state = State.Cayendo; fallSpeed = 0f; transform.position = home; }
                    break;
                case State.Cayendo:
                    fallSpeed += Gravity * dt;
                    body.MovePosition(body.position + Vector2.down * fallSpeed * dt);
                    if (body.position.y < floorY || HitsGround()) Break();
                    break;
                case State.Rota:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Colgada; Respawn(); }
                    break;
            }
        }

        bool SomeoneBelow()
        {
            Vector2 area = new Vector2(1.2f, 7f);
            foreach (Collider2D hit in Physics2D.OverlapBoxAll(home + Vector2.down * 3.6f, area, 0f))
                if (hit.GetComponentInParent<PlayerCharacter>() != null) return true;
            return false;
        }

        bool HitsGround()
        {
            foreach (Collider2D hit in Physics2D.OverlapPointAll(body.position + Vector2.down * 0.45f))
                if (!hit.isTrigger && hit.GetComponentInParent<PlayerCharacter>() == null && hit != box) return true;
            return false;
        }

        void Break()
        {
            state = State.Rota; timer = RegrowTime;
            view.enabled = false; box.enabled = false;
            GameAudio.Play("dano");
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (state != State.Cayendo) return;
            var who = other.GetComponentInParent<PlayerCharacter>();
            if (who == null) return;
            who.GetComponent<IDamageable>()?.Damage(DamageType.Trampa);
            Break();
        }
    }
}
