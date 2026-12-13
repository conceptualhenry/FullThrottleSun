using UnityEngine;
using UnityEngine.UI;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// World-space phone screen on the driver-facing face of the phone
    /// (local −Z — the +Z bezel side faces into the dash).
    /// </summary>
    public static class PhoneUIFactory
    {
        public const string ScreenName = "Screen";
        // Matches Phone/Bezel face (~0.06 x 0.12 m).
        public const float ScreenWidthM = 0.056f;
        public const float ScreenHeightM = 0.112f;
        // Slightly proud of the −Z face so it isn't z-fought inside the body.
        public const float ZOffset = -0.0065f;

        public static bool TryBindExisting(
            PhoneOS os,
            out Canvas canvas,
            out CanvasGroup group,
            out RectTransform screenRoot,
            out Image contentImage,
            out Text statusText)
        {
            canvas = null;
            group = null;
            screenRoot = null;
            contentImage = null;
            statusText = null;

            Transform existing = os != null ? os.transform.Find(ScreenName) : null;
            if (existing == null)
                return false;

            canvas = existing.GetComponent<Canvas>();
            group = existing.GetComponent<CanvasGroup>();
            screenRoot = existing as RectTransform ?? existing.GetComponent<RectTransform>();
            Transform content = existing.Find("Content");
            if (content != null)
                contentImage = content.GetComponent<Image>();
            Transform status = existing.Find("Status");
            if (status != null)
                statusText = status.GetComponent<Text>();

            if (canvas == null || group == null || screenRoot == null || contentImage == null)
                return false;

            ApplyPose(existing);
            if (canvas.worldCamera == null)
                canvas.worldCamera = Camera.main;

            os.BindBuiltUi(canvas, group, screenRoot, contentImage, statusText);
            return true;
        }

        public static void Build(
            PhoneOS os,
            out Canvas canvas,
            out CanvasGroup group,
            out RectTransform screenRoot,
            out Image contentImage,
            out Text statusText)
        {
            if (TryBindExisting(os, out canvas, out group, out screenRoot, out contentImage, out statusText))
                return;

            var screenGo = new GameObject(ScreenName, typeof(RectTransform));
            screenGo.transform.SetParent(os.transform, false);

            canvas = screenGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            canvas.sortingOrder = 20;

            group = screenGo.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            // Size in metres, scale = 1 — avoids VR precision issues from 0.001 scale.
            var scaler = screenGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            scaler.referencePixelsPerUnit = 1f;

            screenRoot = screenGo.GetComponent<RectTransform>();
            screenRoot.sizeDelta = new Vector2(ScreenWidthM, ScreenHeightM);
            ApplyPose(screenGo.transform);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            contentGo.transform.SetParent(screenRoot, false);
            contentImage = contentGo.GetComponent<Image>();
            contentImage.color = Color.white;
            contentImage.raycastTarget = false;
            contentImage.preserveAspect = false;
            Stretch(contentImage.rectTransform);

            var statusGo = new GameObject("Status", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            statusGo.transform.SetParent(screenRoot, false);
            statusText = statusGo.GetComponent<Text>();
            statusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (statusText.font == null)
                statusText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            statusText.fontSize = 1; // metres-based canvas: keep tiny relative to 0.11m height — use world-ish
            // With metre sizeDelta, fontSize is in the same units; use a readable fraction of height.
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 1;
            statusText.resizeTextMaxSize = 48;
            statusText.color = new Color(0.95f, 0.96f, 0.97f, 1f);
            statusText.alignment = TextAnchor.LowerCenter;
            statusText.raycastTarget = false;
            var statusRt = statusText.rectTransform;
            statusRt.anchorMin = new Vector2(0f, 0f);
            statusRt.anchorMax = new Vector2(1f, 0.12f);
            statusRt.offsetMin = Vector2.zero;
            statusRt.offsetMax = Vector2.zero;

            os.BindBuiltUi(canvas, group, screenRoot, contentImage, statusText);
        }

        /// <summary>Driver-facing face = local −Z, canvas forward = −Z.</summary>
        public static void ApplyPose(Transform screen)
        {
            screen.localPosition = new Vector3(0f, 0f, ZOffset);
            screen.localRotation = Quaternion.Euler(0f, 180f, 0f);
            screen.localScale = Vector3.one;
            var rt = screen as RectTransform ?? screen.GetComponent<RectTransform>();
            if (rt != null)
                rt.sizeDelta = new Vector2(ScreenWidthM, ScreenHeightM);
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }
    }
}
