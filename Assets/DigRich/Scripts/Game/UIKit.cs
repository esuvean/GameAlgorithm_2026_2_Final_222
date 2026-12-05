using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DigRich
{
    /// <summary>코드로 UI를 만드는 도우미 (글꼴·패널·글자·버튼)</summary>
    public static class UIKit
    {
        public static readonly Color PanelBg = new Color32(28, 22, 20, 245);
        public static readonly Color BoxBg = new Color32(52, 40, 34, 255);
        public static readonly Color ButtonBg = new Color32(196, 136, 56, 255);
        public static readonly Color ButtonOff = new Color32(96, 84, 76, 255);
        public static readonly Color TabOn = new Color32(240, 190, 80, 255);
        public static readonly Color TabOff = new Color32(90, 70, 58, 255);
        public static readonly Color TextMain = new Color32(250, 240, 220, 255);
        public static readonly Color TextDim = new Color32(200, 184, 160, 255);
        public static readonly Color Gold = new Color32(255, 206, 70, 255);
        public static readonly Color Red = new Color32(240, 90, 80, 255);
        public static readonly Color Green = new Color32(120, 220, 130, 255);

        private static Font font;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.Load<Font>("DigRichFont");
                if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 16);
                return font;
            }
        }

        /// <summary>부모의 위쪽 가운데를 기준으로 배치 (y는 아래로 갈수록 음수)</summary>
        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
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

        public static Image Box(string name, Transform parent, float x, float y, float w, float h, Color color, bool raycast = false)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static Text Label(string name, Transform parent, float x, float y, float w, float h, string text,
            int size, Color color, TextAnchor align = TextAnchor.UpperLeft, bool bold = false)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            return SetupText(rt.gameObject, text, size, color, align, bold);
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
            t.lineSpacing = 1.1f;
            if (bold) t.fontStyle = FontStyle.Bold;
            return t;
        }

        public static UIButton Button(string name, Transform parent, float x, float y, float w, float h,
            string text, int size, UnityAction onClick)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = ButtonBg;
            image.raycastTarget = true;

            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 1f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);

            RectTransform textRt = Stretch("Text", rt);
            textRt.offsetMin = new Vector2(8, 2);
            textRt.offsetMax = new Vector2(-8, -2);
            Text label = SetupText(textRt.gameObject, text, size, new Color32(40, 24, 12, 255), TextAnchor.MiddleCenter, true);

            return new UIButton(button, image, label);
        }
    }

    /// <summary>버튼 + 배경 + 글자를 한 번에 다루는 묶음</summary>
    public sealed class UIButton
    {
        public Button Button { get; }
        public Image Image { get; }
        public Text Label { get; }

        public UIButton(Button button, Image image, Text label)
        {
            Button = button;
            Image = image;
            Label = label;
        }

        public void Set(string text, bool enabled)
        {
            if (Label.text != text) Label.text = text;
            Button.interactable = enabled;
            Image.color = enabled ? UIKit.ButtonBg : UIKit.ButtonOff;
            Label.color = enabled ? (Color)new Color32(40, 24, 12, 255) : UIKit.TextDim;
        }
    }
}
