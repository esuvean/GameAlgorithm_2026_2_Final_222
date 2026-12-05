using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DigRich
{
    /// <summary>코드로 UI를 만드는 도우미 (글꼴·둥근 패널·글자·버튼·막대)</summary>
    public static class UIKit
    {
        // ───────── 색 ─────────
        public static readonly Color PanelBg = new Color32(20, 22, 34, 250);
        public static readonly Color Card = new Color32(36, 40, 60, 255);
        public static readonly Color CardDark = new Color32(28, 31, 47, 255);
        public static readonly Color Hud = new Color32(16, 18, 28, 215);
        public static readonly Color ButtonBg = new Color32(255, 196, 64, 255);
        public static readonly Color ButtonOff = new Color32(64, 68, 88, 255);
        public static readonly Color ButtonGreen = new Color32(84, 206, 120, 255);
        public static readonly Color ButtonRed = new Color32(240, 96, 84, 255);
        public static readonly Color TabOn = new Color32(255, 196, 64, 255);
        public static readonly Color TabOff = new Color32(44, 48, 70, 255);
        public static readonly Color TextMain = new Color32(244, 246, 252, 255);
        public static readonly Color TextDim = new Color32(150, 158, 186, 255);
        public static readonly Color TextDark = new Color32(30, 24, 16, 255);
        public static readonly Color Gold = new Color32(255, 204, 72, 255);
        public static readonly Color Red = new Color32(255, 100, 90, 255);
        public static readonly Color Green = new Color32(110, 230, 140, 255);
        public static readonly Color Blue = new Color32(110, 180, 255, 255);

        // ───────── 글꼴 · 그림 ─────────
        private static Font font;
        private static Sprite rounded;
        private static Sprite circle;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.Load<Font>("DigRichFont");
                if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 16);
                return font;
            }
        }

        /// <summary>모서리가 둥근 사각형 (9-slice)</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded == null) rounded = MakeRounded(64, 18);
                return rounded;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null) circle = MakeRounded(64, 32);
                return circle;
            }
        }

        private static Sprite MakeRounded(int size, int radius)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            float border = Mathf.Min(radius, size / 2 - 1);
            return Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        // ───────── 배치 ─────────

        /// <summary>부모의 위쪽 가운데 기준 (y는 아래로 갈수록 음수)</summary>
        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            return Anchored(name, parent, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(w, h));
        }

        /// <summary>anchor 지점 기준 배치 (pivot도 같은 지점)</summary>
        public static RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image AddImage(GameObject go, Color color, bool roundedShape, bool raycast = false)
        {
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            if (roundedShape)
            {
                image.sprite = Rounded;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        public static Image Box(string name, Transform parent, float x, float y, float w, float h, Color color, bool raycast = false)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            return AddImage(rt.gameObject, color, true, raycast);
        }

        public static Image Dot(string name, Transform parent, Vector2 anchor, Vector2 pos, float size, Color color)
        {
            RectTransform rt = Anchored(name, parent, anchor, pos, new Vector2(size, size));
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = Circle;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(string name, Transform parent, float x, float y, float w, float h, string text,
            int size, Color color, TextAnchor align = TextAnchor.UpperLeft, bool bold = false)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            return SetupText(rt.gameObject, text, size, color, align, bold);
        }

        public static Text AnchoredLabel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string text,
            int fontSize, Color color, TextAnchor align, bool bold)
        {
            RectTransform rt = Anchored(name, parent, anchor, pos, size);
            return SetupText(rt.gameObject, text, fontSize, color, align, bold);
        }

        public static Text SetupText(GameObject go, string text, int size, Color color, TextAnchor align, bool bold)
        {
            Text t = go.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            if (bold) t.fontStyle = FontStyle.Bold;
            return t;
        }

        public static void AddOutline(Graphic graphic, float alpha = 0.85f, float distance = 2f)
        {
            Outline o = graphic.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, alpha);
            o.effectDistance = new Vector2(distance, -distance);
        }

        public static UIButton Button(string name, Transform parent, float x, float y, float w, float h,
            string text, int size, UnityAction onClick)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            return MakeButton(rt, text, size, onClick);
        }

        public static UIButton AnchoredButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 sizeDelta,
            string text, int size, UnityAction onClick)
        {
            RectTransform rt = Anchored(name, parent, anchor, pos, sizeDelta);
            return MakeButton(rt, text, size, onClick);
        }

        private static UIButton MakeButton(RectTransform rt, string text, int size, UnityAction onClick)
        {
            Image image = AddImage(rt.gameObject, ButtonBg, true, true);

            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<ButtonPunch>();

            RectTransform textRt = Stretch("Text", rt);
            textRt.offsetMin = new Vector2(6, 2);
            textRt.offsetMax = new Vector2(-6, -2);
            Text label = SetupText(textRt.gameObject, text, size, TextDark, TextAnchor.MiddleCenter, true);
            label.lineSpacing = 0.95f;

            return new UIButton(button, image, label);
        }

        /// <summary>왼쪽 기준으로 너비가 줄어드는 막대 (bg + fill)</summary>
        public static RectTransform Bar(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color fill, out Image fillImage)
        {
            RectTransform back = Anchored(name, parent, anchor, pos, size);
            AddImage(back.gameObject, bg, true);
            RectTransform front = Stretch("Fill", back);
            front.anchorMax = new Vector2(1f, 1f);
            fillImage = AddImage(front.gameObject, fill, true);
            return front;
        }

        public static void SetBar(RectTransform fill, float ratio)
        {
            if (fill == null) return;
            fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        }
    }

    /// <summary>버튼 + 배경 + 글자 묶음</summary>
    public sealed class UIButton
    {
        public Button Button { get; }
        public Image Image { get; }
        public Text Label { get; }
        public Color OnColor = UIKit.ButtonBg;

        public UIButton(Button button, Image image, Text label)
        {
            Button = button;
            Image = image;
            Label = label;
        }

        public void Set(string text, bool enabled)
        {
            if (Label.text != text) Label.text = text;
            if (Button.interactable != enabled) Button.interactable = enabled;
            Image.color = enabled ? OnColor : UIKit.ButtonOff;
            Label.color = enabled ? UIKit.TextDark : UIKit.TextDim;
        }
    }

    /// <summary>버튼을 누르면 살짝 눌렸다 튀어오르는 효과</summary>
    public sealed class ButtonPunch : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler
    {
        private float timer;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
        {
            timer = 0.15f;
        }

        private void Update()
        {
            if (timer <= 0f) return;
            timer -= Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / 0.15f);
            transform.localScale = Vector3.one * (1f - 0.08f * Mathf.Sin(t * Mathf.PI));
            if (timer <= 0f) transform.localScale = Vector3.one;
        }
    }
}
