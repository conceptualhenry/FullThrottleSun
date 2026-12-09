using UnityEngine;
using UnityEngine.UI;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>Builds a display-only world-space phone screen (no buttons).</summary>
    public static class PhoneUIFactory
    {
        public static readonly Color Accent = new(0.95f, 0.72f, 0.28f, 1f);
        public static readonly Color Text = new(0.95f, 0.96f, 0.97f, 1f);
        public static readonly Color Muted = new(0.75f, 0.78f, 0.82f, 1f);
        public static readonly Color Panel = new(0f, 0f, 0f, 0.28f);

        public const float ScreenWidthM = 0.062f;
        public const float ScreenHeightM = 0.118f;
        public const float ReferencePixels = 1000f;

        public static void Build(
            PhoneOS os,
            out Canvas canvas,
            out CanvasGroup group,
            out RectTransform screenRoot,
            out Image backgroundImage,
            out Text titleText,
            out Text bodyText,
            out Text pageIndexText,
            out Text hintText)
        {
            var screenGo = new GameObject("Screen", typeof(RectTransform));
            screenGo.transform.SetParent(os.transform, false);
            screenGo.transform.localPosition = new Vector3(0f, 0f, 0.0045f);
            screenGo.transform.localRotation = Quaternion.identity;
            screenGo.transform.localScale = Vector3.one;

            canvas = screenGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;

            group = screenGo.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var scaler = screenGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            scaler.referencePixelsPerUnit = ReferencePixels;

            screenRoot = screenGo.GetComponent<RectTransform>();
            screenRoot.sizeDelta = new Vector2(ScreenWidthM * ReferencePixels, ScreenHeightM * ReferencePixels);
            screenRoot.localScale = new Vector3(1f / ReferencePixels, 1f / ReferencePixels, 1f / ReferencePixels);

            var bg = CreatePanel("Background", screenRoot, new Color(0.12f, 0.14f, 0.16f, 1f));
            Stretch(bg);
            backgroundImage = bg.GetComponent<Image>();
            backgroundImage.raycastTarget = false;

            var header = CreatePanel("Header", screenRoot, Panel);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 88f);
            header.anchoredPosition = Vector2.zero;
            header.GetComponent<Image>().raycastTarget = false;

            titleText = CreateText("Title", header, "Home", 34, Text, TextAnchor.MiddleCenter);
            Stretch(titleText.rectTransform);
            titleText.rectTransform.offsetMin = new Vector2(16f, 8f);
            titleText.rectTransform.offsetMax = new Vector2(-16f, -8f);

            bodyText = CreateText("Body", screenRoot, "", 26, Text, TextAnchor.UpperLeft);
            var bodyRt = bodyText.rectTransform;
            bodyRt.anchorMin = new Vector2(0f, 0f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.offsetMin = new Vector2(28f, 90f);
            bodyRt.offsetMax = new Vector2(-28f, -110f);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;

            hintText = CreateText("Hint", screenRoot, "", 20, Accent, TextAnchor.LowerCenter);
            var hintRt = hintText.rectTransform;
            hintRt.anchorMin = new Vector2(0f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.sizeDelta = new Vector2(0f, 40f);
            hintRt.anchoredPosition = new Vector2(0f, 48f);

            pageIndexText = CreateText("PageIndex", screenRoot, "1 / 1", 20, Muted, TextAnchor.LowerCenter);
            var idx = pageIndexText.rectTransform;
            idx.anchorMin = new Vector2(0f, 0f);
            idx.anchorMax = new Vector2(1f, 0f);
            idx.pivot = new Vector2(0.5f, 0f);
            idx.sizeDelta = new Vector2(0f, 36f);
            idx.anchoredPosition = new Vector2(0f, 12f);

            os.BindBuiltUi(canvas, group, screenRoot, backgroundImage, titleText, bodyText, pageIndexText, hintText);
        }

        public static RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        public static Text CreateText(string name, Transform parent, string content, int fontSize, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }
    }
}
