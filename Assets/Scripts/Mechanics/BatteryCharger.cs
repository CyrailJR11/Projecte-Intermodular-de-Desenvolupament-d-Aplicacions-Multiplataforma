using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EntreDosMons.Mechanics
{
    // Cargador de batería ('c' en el mapa). Volt se recarga mientras está encima y además guarda ahí su punto de control.
    // [POO · Herencia] Hereda de CharacterTrigger; como solo sirve a quien tenga batería, Nil lo ignora.
    public class BatteryCharger : CharacterTrigger
    {
        [Tooltip("% por segundo.")]
        [SerializeField] float chargeRate = 30f;
        [SerializeField] Light2D glow;

        float pulse;

        protected override void Awake()
        {
            base.Awake();
            if (glow == null) glow = GetComponentInChildren<Light2D>();
        }

        protected override void OnCharacterEnter(PlayerCharacter who)
        {
            var battery = who.GetComponent<VoltBattery>();
            if (battery == null) return;
            who.SetCheckpoint(transform.position);
            if (battery.Normalized < 1f) GameAudio.Play("carga");
        }

        protected override void OnCharacterStay(PlayerCharacter who)
        {
            var battery = who.GetComponent<VoltBattery>();
            if (battery == null) return;
            battery.AddCharge(chargeRate * Time.deltaTime);
            pulse = 0.3f;
        }

        void Update()
        {
            if (glow == null) return;
            pulse -= Time.deltaTime;
            float target = pulse > 0f ? 1.4f + Mathf.Sin(Time.time * 10f) * 0.4f : 0.8f;
            glow.intensity = Mathf.MoveTowards(glow.intensity, target, Time.deltaTime * 4f);
        }
    }
}
