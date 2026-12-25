using UnityEngine;

namespace EntreDosMons.Mechanics
{
    // Trampas que matan, enemigos y muelles. Los crea el LevelBuilder por código a partir del mapa:
    //   'x' sierra   'l' láser   'z' prensa   'j' llamarada   'y' enemigo   'q' muelle
    //
    // [POO · Abstracción] DeadlyObject es "algo que mata al tocarlo". No sabe cómo se mueve: solo sabe
    //   cuándo es peligroso (IsDeadly) y qué tipo de daño hace (Kind).
    // [POO · Herencia] DynamicObject → DeadlyObject → SawBlade, LaserBeam, Crusher, FireJet y Enemy.
    //   Enemy es otra clase abstracta: Beetle (escarabajo) y Drone (dron) heredan de ella.
    // [POO · Polimorfismo] Cada clase sobrescribe Tick(), IsDeadly y, si quiere, OnTouched()
    //   (el escarabajo se deja pisar, el dron no). El código que hace daño es el mismo para todos.
    public abstract class DeadlyObject : DynamicObject
    {
        protected abstract DamageType Kind { get; }

        // ¿Hace daño ahora mismo? (el láser apagado o la prensa subiendo no matan)
        protected virtual bool IsDeadly => true;

        public override void Setup(Sprite sprite, Vector2 size, int layer)
        {
            base.Setup(sprite, size, layer);
            view.drawMode = SpriteDrawMode.Simple;   // se dibuja entero (no en mosaico)
            view.sortingOrder = 4;
            box.isTrigger = true;
            box.size = size * 0.8f;   // un poco más pequeña que el dibujo: así no se muere "por un pelo"
        }

        void OnTriggerEnter2D(Collider2D other) => Touch(other);
        void OnTriggerStay2D(Collider2D other) => Touch(other);

        void Touch(Collider2D other)
        {
            if (!IsDeadly) return;
            var who = other.GetComponentInParent<PlayerCharacter>();
            if (who == null || OnTouched(who)) return;
            who.GetComponent<IDamageable>()?.Damage(Kind);
        }

        // Una subclase puede "parar" el golpe (devuelve true si no hace daño).
        protected virtual bool OnTouched(PlayerCharacter who) => false;

        // Ayuda para dibujar partes que no se mueven con el objeto (el rayo, la barra de la prensa, la llama).
        protected SpriteRenderer Part(string partName, Sprite sprite, Vector3 localPos, Vector3 scale, int order)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }
    }

    // 'x' Sierra: rueda por el suelo de un extremo a otro de su recorrido. Hay que saltarla.
    public sealed class SawBlade : DeadlyObject
    {
        float from, to, speed = 3.2f;
        int direction = 1;

        protected override DamageType Kind => DamageType.Trampa;

        public void Route(float leftX, float rightX, float startOffset)
        {
            from = leftX; to = rightX;
            body.position = new Vector2(Mathf.Lerp(from, to, startOffset), body.position.y);
        }

        protected override void Tick(float dt)
        {
            Vector2 pos = body.position;
            float target = direction > 0 ? to : from;
            float x = Mathf.MoveTowards(pos.x, target, speed * dt);
            if (Mathf.Approximately(x, target)) direction = -direction;
            body.MovePosition(new Vector2(x, pos.y));
            body.MoveRotation(body.rotation - direction * 600f * dt);   // gira hacia donde rueda
        }
    }

    // 'l' Láser: un emisor arriba y un rayo hasta abajo. Encendido mata; parpadea justo antes de encenderse.
    public sealed class LaserBeam : DeadlyObject
    {
        const float OnTime = 1.3f, OffTime = 1.7f, WarnTime = 0.5f;
        float clock;
        SpriteRenderer ray;
        UnityEngine.Rendering.Universal.Light2D glow;   // idea 2: el rayo ilumina la cueva

        protected override DamageType Kind => DamageType.Trampa;
        float Phase => Mathf.Repeat(clock, OnTime + OffTime);
        protected override bool IsDeadly => Phase < OnTime;

        // length: casillas de la columna (la de arriba es el emisor). offset: para que no vayan todos a la vez.
        public void Beam(Sprite emitter, Sprite raySprite, int length, float offset)
        {
            clock = offset;
            float half = (length - 1) / 2f;
            Part("Emisor", emitter, new Vector3(0f, half, 0f), Vector3.one, 3);
            ray = Part("Rayo", raySprite, new Vector3(0f, -0.5f, 0f), new Vector3(1f, length - 1, 1f), 2);
            box.size = new Vector2(0.3f, length - 1.2f);
            box.offset = new Vector2(0f, -0.5f);
            glow = Levels.PrefabRecipes.AddLight(transform, "Luz laser", new Vector3(0f, -0.5f, 0f), new Color32(0xFF, 0x4A, 0x3D, 0xFF), length * 0.6f, 0.9f);
        }

        protected override void Tick(float dt)
        {
            float before = Phase;
            clock += dt;
            if (ray == null) return;
            bool on = IsDeadly;
            bool warning = !on && Phase > OnTime + OffTime - WarnTime;
            ray.enabled = on || (warning && Mathf.Repeat(clock * 10f, 1f) < 0.5f);
            ray.color = on ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            if (glow != null) glow.enabled = ray.enabled;
            if (on && before > Phase) GameAudio.Play("linterna", 0.25f);   // acaba de encenderse
        }
    }

    // 'z' Prensa: espera arriba, tiembla, cae de golpe hasta el suelo, se queda un momento y vuelve a subir.
    public sealed class Crusher : DeadlyObject
    {
        enum State { Arriba, Temblando, Cayendo, Abajo, Subiendo }
        State state = State.Arriba;
        float timer, drop, fallSpeed;
        SpriteRenderer rod;

        protected override DamageType Kind => DamageType.Trampa;
        protected override bool IsDeadly => state == State.Cayendo;

        // distance: cuántas unidades baja. offset: retraso inicial (para que no caigan todas a la vez).
        public void Travel(float distance, Sprite rodSprite, float offset)
        {
            drop = distance;
            timer = 1.2f + offset;
            rod = Part("Barra", rodSprite, Vector3.up, Vector3.one, 1);
        }

        protected override void Tick(float dt)
        {
            Vector2 pos = body.position;
            switch (state)
            {
                case State.Arriba:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Temblando; timer = 0.45f; }
                    break;
                case State.Temblando:
                    timer -= dt;
                    body.MovePosition(home + new Vector2(Mathf.Sin(Time.time * 70f) * 0.05f, 0f));
                    if (timer <= 0f) { state = State.Cayendo; fallSpeed = 4f; }
                    break;
                case State.Cayendo:
                    fallSpeed += 60f * dt;
                    pos.y = Mathf.Max(home.y - drop, pos.y - fallSpeed * dt);
                    pos.x = home.x;
                    body.MovePosition(pos);
                    if (pos.y <= home.y - drop + 0.001f)
                    {
                        state = State.Abajo; timer = 0.7f; GameAudio.Play("dano", 0.4f);
                        Effects.ShakeNear(pos, 0.12f, 0.25f);                               // idea 2: la pantalla tiembla
                        Effects.Dust(pos + Vector2.down * 0.5f);
                    }
                    break;
                case State.Abajo:
                    timer -= dt;
                    if (timer <= 0f) state = State.Subiendo;
                    break;
                case State.Subiendo:
                    pos.y = Mathf.Min(home.y, pos.y + 2.5f * dt);
                    body.MovePosition(pos);
                    if (pos.y >= home.y - 0.001f) { state = State.Arriba; timer = 1.6f; }
                    break;
            }
            if (rod != null)   // la barra va desde el techo hasta la prensa
            {
                float length = home.y - body.position.y;
                rod.transform.localPosition = new Vector3(0f, 0.5f + length / 2f, 0f);
                rod.transform.localScale = new Vector3(1f, Mathf.Max(0.01f, length), 1f);
            }
        }
    }

    // 'j' Llamarada: una boquilla en el suelo. Echa humo (llama pequeña, no mata) y luego fuego de 3 casillas.
    public sealed class FireJet : DeadlyObject
    {
        const float Height = 3f, OffTime = 1.8f, WarnTime = 0.6f, OnTime = 1.2f;
        float clock;
        SpriteRenderer flame;
        Sprite[] flames;
        UnityEngine.Rendering.Universal.Light2D glow;

        protected override DamageType Kind => DamageType.Trampa;
        float Phase => Mathf.Repeat(clock, OffTime + OnTime);
        protected override bool IsDeadly => Phase >= OffTime;

        public void Fire(Sprite[] flameFrames, float offset)
        {
            flames = flameFrames;
            clock = offset;
            flame = Part("Llama", flames[0], new Vector3(0f, (Height + 1f) / 2f, 0f), new Vector3(1f, Height, 1f), 3);
            box.size = new Vector2(0.55f, Height - 0.3f);
            box.offset = new Vector2(0f, (Height + 1f) / 2f);
            glow = Levels.PrefabRecipes.AddLight(transform, "Luz fuego", new Vector3(0f, 1.5f, 0f), new Color32(0xFF, 0x9E, 0x3D, 0xFF), 3f, 1f);
            glow.gameObject.AddComponent<LightFlicker>();
        }

        protected override void Tick(float dt)
        {
            float before = Phase;
            clock += dt;
            if (flame == null) return;
            bool on = IsDeadly;
            bool warning = !on && Phase > OffTime - WarnTime;
            flame.enabled = on || warning;
            float h = on ? Height : 0.6f;
            flame.transform.localScale = new Vector3(warning ? 0.5f : 1f, h, 1f);
            flame.transform.localPosition = new Vector3(0f, 0.5f + h / 2f - (warning ? 0.2f : 0f), 0f);
            flame.color = warning ? new Color(1f, 1f, 1f, 0.6f) : Color.white;
            if (glow != null) glow.enabled = on;
            flame.sprite = flames[Mathf.FloorToInt(clock * 10f) % flames.Length];
            if (on && before < OffTime) GameAudio.Play("chapuzon", 0.2f);   // suena el "fuuush"
        }
    }

    // 'y' Enemigo: va y viene por su recorrido. Tocarlo quita una vida.
    // [POO · Abstracción] Enemy reúne lo común (recorrido, velocidad, animación de dos dibujos).
    public abstract class Enemy : DeadlyObject
    {
        protected float from, to;
        protected int direction = 1;
        protected float clock;
        Sprite[] frames;

        protected abstract float Speed { get; }
        protected override DamageType Kind => DamageType.Enemigo;

        public void Patrol(float leftX, float rightX, Sprite[] animation, float startOffset)
        {
            from = leftX; to = rightX; frames = animation;
            body.position = new Vector2(Mathf.Lerp(from, to, startOffset), body.position.y);
            clock = startOffset * 10f;
        }

        protected override void Tick(float dt)
        {
            clock += dt;
            Vector2 pos = body.position;
            float target = direction > 0 ? to : from;
            float x = Mathf.MoveTowards(pos.x, target, Speed * dt);
            if (Mathf.Approximately(x, target)) direction = -direction;
            body.MovePosition(new Vector2(x, home.y) + Offset());
            view.flipX = direction < 0;   // los dibujos miran a la derecha
            if (frames != null && frames.Length > 0) view.sprite = frames[Mathf.FloorToInt(clock * 6f) % frames.Length];
        }

        // Movimiento extra encima del ir y venir (el dron sube y baja).
        protected virtual Vector2 Offset() => Vector2.zero;
    }

    // Escarabajo del bosque: anda por el suelo. Si le caes encima, se queda aplastado un rato y rebotas (como en los
    // plataformas clásicos). Si lo tocas de lado, quita una vida.
    public sealed class Beetle : Enemy
    {
        float squashed;
        protected override float Speed => 1.6f;
        protected override bool IsDeadly => squashed <= 0f;

        protected override bool OnTouched(PlayerCharacter who)
        {
            float g = who.GravitySign;
            bool fromAbove = (who.Body.position.y - body.position.y) * g > 0.35f && who.Body.linearVelocity.y * g <= 0.5f;
            if (!fromAbove) return false;
            squashed = 4f;
            view.enabled = false;
            Vector2 v = who.Body.linearVelocity;
            v.y = 11f * g;   // rebote
            who.Body.linearVelocity = v;
            GameAudio.Play("salto");
            return true;
        }

        protected override void Tick(float dt)
        {
            if (squashed > 0f)
            {
                squashed -= dt;
                if (squashed <= 0f) view.enabled = true;
                return;
            }
            base.Tick(dt);
        }
    }

    // Dron de la estación: vuela subiendo y bajando. No se puede pisar: hay que esquivarlo.
    public sealed class Drone : Enemy
    {
        protected override float Speed => 2.2f;
        protected override Vector2 Offset() => new Vector2(0f, Mathf.Sin(clock * 2.5f) * 0.9f);
    }

    // 'q' Muelle: quien lo pisa sale disparado hacia arriba (unas 5 casillas). Volt con la gravedad al revés, hacia abajo.
    public sealed class Spring : DynamicObject
    {
        const float LaunchSpeed = 18.5f;
        Sprite idle, pressed;
        float cooldown;

        public void Sprites(Sprite normal, Sprite down)
        {
            idle = normal; pressed = down;
            box.isTrigger = true;
            box.size = new Vector2(0.8f, 0.5f);
            box.offset = new Vector2(0f, -0.2f);
        }

        protected override void Tick(float dt)
        {
            if (cooldown > 0f)
            {
                cooldown -= dt;
                if (cooldown <= 0f) view.sprite = idle;
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (cooldown > 0f) return;
            var who = other.GetComponentInParent<PlayerCharacter>();
            if (who == null || who.IsGravityFlipped) return;
            Vector2 v = who.Body.linearVelocity;
            if (v.y > 1f) return;   // ya va hacia arriba
            v.y = LaunchSpeed;
            who.Body.linearVelocity = v;
            view.sprite = pressed;
            cooldown = 0.3f;
            GameAudio.Play("salto");
        }
    }
}
