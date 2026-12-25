using UnityEngine;

namespace EntreDosMons.Mechanics
{
    // Lucecita del color del canal encima de cada fuente y de cada receptor: así el jugador ve qué palanca mueve
    // qué compuerta (aunque estén en mundos distintos). Brilla cuando el canal está activo.
    public class ChannelLamp : MonoBehaviour
    {
        // La pone el LevelBuilder (tile "senyal_canal").
        public static Sprite LampSprite;

        char channel;
        SpriteRenderer sr;
        TextMesh letter;   // modo daltónico: la letra del cable encima de la luz

        public static ChannelLamp Attach(Transform parent, char channel, Vector3 localOffset)
        {
            if (channel == '\0' || LampSprite == null) return null;
            var go = new GameObject("Señal " + channel);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localOffset;
            var lamp = go.AddComponent<ChannelLamp>();
            lamp.channel = channel;
            lamp.sr = go.AddComponent<SpriteRenderer>();
            lamp.sr.sprite = LampSprite;
            lamp.sr.sortingOrder = 20;
            lamp.Set(SignalNetwork.IsActive(channel));
            if (GameSettings.Colorblind) lamp.AddLetter();
            return lamp;
        }

        void OnEnable() => SignalNetwork.ChannelChanged += OnChanged;
        void OnDisable() => SignalNetwork.ChannelChanged -= OnChanged;

        void OnChanged(char ch, bool on) { if (ch == channel) Set(on); }

        void AddLetter()
        {
            var go = new GameObject("Letra");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            letter = go.AddComponent<TextMesh>();
            letter.text = char.ToUpperInvariant(channel).ToString();
            letter.anchor = TextAnchor.LowerCenter;
            letter.alignment = TextAlignment.Center;
            letter.characterSize = 0.08f;
            letter.fontSize = 48;
            letter.color = Color.white;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                letter.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
            go.GetComponent<MeshRenderer>().sortingOrder = 21;
        }

        void Set(bool on)
        {
            if (sr == null) return;
            Color c = SignalNetwork.ColorOf(channel);
            sr.color = on ? c : new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 1f);
        }
    }
}
