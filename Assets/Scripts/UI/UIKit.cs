using UnityEngine;
using UnityEngine.UI;

namespace EntreDosMons.UI
{
    // Piezas de interfaz hechas por código (uGUI), con la paleta y las fuentes del juego.
    // Las usan los menús (GameFlow) y las ventanas de puzle (PuzzleWindow). Todo se diseña a 640x360
    // y el CanvasScaler lo escala a cualquier pantalla (también a 2560x1440).
    public static class UIKit
    {
        // Paleta oficial de Entre Dos Mons.
        public static readonly Color Night = new Color32(0x07, 0x18, 0x27, 0xFF);
        public static readonly Color Deep = new Color32(0x10, 0x2B, 0x3A, 0xFF);
        public static readonly Color Slate = new Color32(0x17, 0x3F, 0x55, 0xFF);
        public static readonly Color Steel = new Color32(0x4B, 0x63, 0x74, 0xFF);
        public static readonly Color Sky = new Color32(0x4B, 0x89, 0xA6, 0xFF);
        public static readonly Color Mist = new Color32(0xA8, 0xBD, 0xC7, 0xFF);
        public static readonly Color Ink = new Color32(0xF5, 0xF0, 0xD8, 0xFF);
        public static readonly Color Gold = new Color32(0xFF, 0xD3, 0x4E, 0xFF);
        public static readonly Color Orange = new Color32(0xEE, 0x6C, 0x2F, 0xFF);
        public static readonly Color Green = new Color32(0x62, 0xB5, 0x6B, 0xFF);

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        static Sprite white;
        public static Sprite White
        {
            get
            {
                if (white != null) return white;
                var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
                var pixels = new Color[16];
                for (int i = 0; i < 16; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                return white;
            }
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        public static Canvas MakeCanvas(GameObject go, int sortingOrder)
        {
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(640f, 360f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = position;
            r.sizeDelta = size;
            return r;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static Image Image(string name, Transform parent, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform r = Rect(name, parent, anchor, position, size);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = White;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Fill(string name, Transform parent, Color color)
        {
            RectTransform r = Stretch(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = White;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // Panel con borde de 2 px (estilo pixel art).
        public static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color border, Color fill)
        {
            Image outer = Image(name, parent, border, anchor, position, size);
            Image("Fondo", outer.transform, fill, Center, Vector2.zero, size - new Vector2(4f, 4f));
            return outer.rectTransform;
        }

        public static Text Text(string name, Transform parent, string text, Font font, int size, TextAnchor align, Color color,
            Vector2 anchor, Vector2 position, Vector2 box, bool wrap = false)
        {
            RectTransform r = Rect(name, parent, anchor, position, box);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = text;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.1f;
            var shadow = r.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Night;
            shadow.effectDistance = new Vector2(1f, -1f);
            return t;
        }

        // ¿Está el ratón encima? (sin EventSystem: se comprueba a mano).
        public static bool PointerOver(RectTransform r) =>
            r != null && r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, MenuInput.PointerPosition(), null);
    }
}
