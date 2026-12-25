using UnityEngine;
using EntreDosMons.UI;
using EntreDosMons.Mechanics;

namespace EntreDosMons
{
    // ================================================================================================
    // [POO · Herencia + Polimorfismo] Volt es un PlayerCharacter con habilidades propias.
    // Sobrescribe (override) los "huecos" de la clase base:
    //   · UpdateAbilities → F invierte la gravedad (botas magnéticas) gastando batería.
    //                       G usa el IMÁN: atrae las cajas de metal 'A' (idea 4).
    //   · OnEnterWater    → Volt no flota: chispazo y aviso (la batería se gasta en VoltBattery).
    //   · OnPushBlocked   → no tiene fuerza para las cajas: lo dice por el HUD.
    //
    // Por qué Volt necesita a Nil (y al revés):
    //   · Volt es una unidad de mantenimiento pequeña: se conecta a los TERMINALES (devuelve la corriente a
    //     montacargas, verjas y trampillas), lleva LINTERNA (carga los cristales) y anda por el TECHO.
    //   · Pero pesa poco y sus motores no mueven cajas ni válvulas, y en el agua se hunde y se cortocircuita.
    //     El río que inunda sus cuevas, las placas que abren sus compuertas... eso lo resuelve Nil desde arriba.
    // ================================================================================================
    [RequireComponent(typeof(VoltBattery))]
    [RequireComponent(typeof(VoltFlashlight))]
    public sealed class VoltCharacter : PlayerCharacter
    {
        [Tooltip("Batería que gasta cada cambio de gravedad.")]
        [SerializeField] float flipBatteryCost = 5f;
        [Tooltip("Batería que gasta cada uso del imán.")]
        [SerializeField] float magnetBatteryCost = 3f;

        public override string DisplayName => "Volt";
        public override World HomeWorld => World.Cueva;
        public override CharacterAbility Abilities =>
            CharacterAbility.ConexionDatos | CharacterAbility.BotasMagneticas | CharacterAbility.Linterna | CharacterAbility.TreparEscaleras;

        VoltBattery battery;
        VoltFlashlight flashlight;
        float pushWarningCooldown;

        public VoltBattery Battery => battery;
        public VoltFlashlight Flashlight => flashlight;

        protected override void Awake()
        {
            base.Awake();   // primero lo de la clase base
            battery = GetComponent<VoltBattery>();
            flashlight = GetComponent<VoltFlashlight>();
        }

        protected override void UpdateAbilities(bool canAct)
        {
            pushWarningCooldown -= Time.deltaTime;
            if (!canAct) return;
            if (SecondaryPressedThisFrame && flashlight != null) flashlight.Toggle();   // L: linterna
            if (ToolPressedThisFrame) UseMagnet();                                        // G: imán
            if (AbilityPressedThisFrame && IsGrounded && !IsClimbing)                    // F: botas magnéticas
            {
                if (battery == null || battery.TryConsume(flipBatteryCost))
                {
                    FlipGravity();
                    GameAudio.Play("gravedad");
                }
                else GameHUD.Say(L.T("Volt: Batería insuficiente para las botas magnéticas."), 1.5f);
            }
        }

        void UseMagnet()
        {
            MetalBox box = MetalBox.FindFor(this);
            if (box == null)
            {
                if (pushWarningCooldown <= 0f)
                {
                    pushWarningCooldown = 2f;
                    GameHUD.Say(L.T("Volt: Ninguna caja de metal en línea recta (misma altura, 6 casillas)."), 1.5f);
                }
                return;
            }
            if (battery != null && !battery.TryConsume(magnetBatteryCost))
            {
                GameHUD.Say(L.T("Volt: Batería insuficiente para el imán."), 1.5f);
                return;
            }
            box.PullTowards(Center);
            GameAudio.Play("iman");
            Effects.Sparks(box.transform.position, new Color32(0x5B, 0xC8, 0xF0, 0xFF));
        }

        protected override void OnEnterWater()
        {
            base.OnEnterWater();
            GameHUD.Say(L.T("Volt: ¡Agua! Esta unidad no flota."), 1.5f);
        }

        protected override void OnPushBlocked(IPushable pushable)
        {
            if (pushWarningCooldown > 0f) return;
            pushWarningCooldown = 3f;
            GameHUD.Say(L.T("Volt: Peso de la caja > fuerza de esta unidad. Necesito a Nil."), 2f);
        }
    }
}
