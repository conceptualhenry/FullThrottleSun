using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Static world-space canvas on the dash (same idea as gear / speed readouts):
    /// fixed to the car, not the headset. Use <see cref="SetMessage"/> for tutorial copy.
    /// </summary>
    [DefaultExecutionOrder(-4)]
    public class TutorialDashPrompt : MonoBehaviour
    {
        public static TutorialDashPrompt Instance { get; private set; }

        [SerializeField] Canvas canvas;
        [SerializeField] TextMeshProUGUI body;
        [SerializeField] CanvasGroup group;
        [TextArea(2, 6)]
        [SerializeField] string message =
            "Pick up the phone to start.\nRest your hand on it, then press the grip trigger to grab.";
        [SerializeField] bool visibleOnStart = true;

        public string Message => message;
        public bool IsVisible => group != null ? group.alpha > 0.01f : (canvas != null && canvas.enabled);

        void Awake()
        {
            Instance = this;
            EnsureBuilt();
            ApplyMessage();
            SetVisible(visibleOnStart && !string.IsNullOrWhiteSpace(message));
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static TutorialDashPrompt EnsureOnCar()
        {
            if (Instance != null)
                return Instance;
            var existing = FindAnyObjectByType<TutorialDashPrompt>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var car = FindAnyObjectByType<TireFrictionCar>(FindObjectsInactive.Include);
            Transform parent = car != null ? car.transform : null;
            var go = new GameObject("TutorialDashPrompt");
            if (parent != null)
                go.transform.SetParent(parent, false);
            var prompt = go.AddComponent<TutorialDashPrompt>();
            prompt.EnsureBuilt();
            return prompt;
        }

        public void SetMessage(string text, bool show = true)
        {
            message = text ?? "";
            ApplyMessage();
            if (show)
                SetVisible(!string.IsNullOrWhiteSpace(message));
        }

        public void Clear()
        {
            message = "";
            ApplyMessage();
            SetVisible(false);
        }

        public void SetVisible(bool on)
        {
            EnsureBuilt();
            if (group != null)
            {
                group.alpha = on ? 1f : 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }
            if (canvas != null)
                canvas.enabled = on;
        }

        void ApplyMessage()
        {
            EnsureBuilt();
            if (body != null)
                body.text = message ?? "";
        }

        public void EnsureBuilt()
        {
            if (canvas != null && body != null && group != null)
                return;

            if (canvas == null)
            {
                var existing = transform.Find("Canvas");
                if (existing != null)
                    canvas = existing.GetComponent<Canvas>();
            }

            if (canvas == null)
                BuildCanvas();

            if (group == null && canvas != null)
                group = canvas.GetComponent<CanvasGroup>() ?? canvas.gameObject.AddComponent<CanvasGroup>();

            if (body == null && canvas != null)
            {
                var t = canvas.transform.Find("Panel/Body");
                if (t != null)
                    body = t.GetComponent<TextMeshProUGUI>();
            }
        }

        void BuildCanvas()
        {
            // Sit just below / in front of the gauge cluster — scene-editable after create.
            transform.localPosition = new Vector3(-0.42f, 0.78f, 0.82f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 80;

            group = canvasGo.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.referencePixelsPerUnit = 100f;

            var root = canvasGo.GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(520f, 160f);
            // ~0.42m wide plate in world space
            root.localScale = new Vector3(0.00085f, 0.00085f, 0.00085f);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;

            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(canvasGo.transform, false);
            var panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            var panelImg = panelGo.GetComponent<Image>();
            panelImg.color = new Color(0.06f, 0.07f, 0.09f, 0.82f);
            panelImg.raycastTarget = false;

            var bodyGo = new GameObject("Body", typeof(RectTransform));
            bodyGo.transform.SetParent(panelGo.transform, false);
            var bodyRt = bodyGo.GetComponent<RectTransform>();
            bodyRt.anchorMin = Vector2.zero;
            bodyRt.anchorMax = Vector2.one;
            bodyRt.offsetMin = new Vector2(18f, 14f);
            bodyRt.offsetMax = new Vector2(-18f, -14f);
            body = bodyGo.AddComponent<TextMeshProUGUI>();
            body.text = message;
            body.fontSize = 36f;
            body.alignment = TextAlignmentOptions.Center;
            body.color = new Color(0.95f, 0.93f, 0.88f, 1f);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.raycastTarget = false;
            body.overflowMode = TextOverflowModes.Ellipsis;
        }
    }
}
