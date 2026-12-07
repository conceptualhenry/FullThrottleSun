using System.Collections.Generic;
using FullThrottleSun.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// Display-only phone: no on-screen buttons. Grip picks it up; interact advances pages.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    [RequireComponent(typeof(HandGrabbable))]
    public class PhoneOS : MonoBehaviour
    {
        [System.Serializable]
        public struct Page
        {
            public string title;
            [TextArea(2, 8)] public string body;
        }

        [SerializeField] HandGrabbable grab;
        [SerializeField] Canvas screenCanvas;
        [SerializeField] CanvasGroup screenGroup;
        [SerializeField] RectTransform screenRoot;
        [SerializeField] Text titleText;
        [SerializeField] Text bodyText;
        [SerializeField] Text pageIndexText;
        [SerializeField] float dimDelay = 2f;
        [SerializeField] float litAlpha = 1f;
        [SerializeField] float dimAlpha = 0.18f;
        [SerializeField] Page[] pages =
        {
            new Page { title = "Home", body = "Full Throttle Sun\n\nHold Grip to carry.\nPress Interact for next page." },
            new Page { title = "Map", body = "Stub map\n\nYou are here.\n(Navigation comes later.)" },
            new Page { title = "Phone", body = "Contacts\n\nAlex\nSam\nJordan\nMom\nRoadside" },
            new Page { title = "Settings", body = "Settings\n\nVolume — local only\nBrightness — local only\n(Not wired yet.)" },
            new Page { title = "Music", body = "Now Playing\n\nNight Drive\n\nStub playlist." },
        };

        int pageIndex;
        float releasedAt = -999f;
        bool wasHeld;
        bool built;

        public Canvas ScreenCanvas => screenCanvas;
        public RectTransform ScreenRoot => screenRoot;
        public bool IsLit => screenGroup != null && screenGroup.alpha >= litAlpha * 0.9f;
        public bool IsHeld => grab != null && grab.IsHeld;
        public HandGrabbable Grab => grab;
        public int PageIndex => pageIndex;
        public int PageCount => pages != null ? pages.Length : 0;

        void Awake()
        {
            if (grab == null)
                grab = GetComponent<HandGrabbable>();
        }

        void Start()
        {
            EnsureUi();
            ShowPage(0);
            SetLit(false);
        }

        void Update()
        {
            EnsureUi();
            bool held = IsHeld;
            if (held)
            {
                SetLit(true);
                releasedAt = -999f;
            }
            else if (wasHeld)
            {
                releasedAt = Time.time;
            }
            else if (releasedAt > 0f && Time.time - releasedAt >= dimDelay)
            {
                ShowPage(0);
                SetLit(false);
                releasedAt = -999f;
            }

            wasHeld = held;
        }

        public void NextPage()
        {
            EnsureUi();
            if (pages == null || pages.Length == 0)
                return;
            ShowPage((pageIndex + 1) % pages.Length);
            SetLit(true);
        }

        public void ShowPage(int index)
        {
            EnsureUi();
            if (pages == null || pages.Length == 0)
                return;
            pageIndex = Mathf.Clamp(index, 0, pages.Length - 1);
            var page = pages[pageIndex];
            if (titleText != null)
                titleText.text = page.title;
            if (bodyText != null)
                bodyText.text = page.body;
            if (pageIndexText != null)
                pageIndexText.text = $"{pageIndex + 1} / {pages.Length}";
        }

        void SetLit(bool lit)
        {
            if (screenGroup == null)
                return;
            screenGroup.alpha = lit ? litAlpha : dimAlpha;
            screenGroup.interactable = false;
            screenGroup.blocksRaycasts = false;
        }

        void EnsureUi()
        {
            if (built)
                return;

            Transform existing = transform.Find("Screen");
            if (existing != null)
                DestroyImmediate(existing.gameObject);

            built = true;
            PhoneUIFactory.Build(this, out screenCanvas, out screenGroup, out screenRoot, out titleText, out bodyText, out pageIndexText);
        }

        internal void BindBuiltUi(Canvas canvas, CanvasGroup group, RectTransform root, Text title, Text body, Text pageLabel)
        {
            screenCanvas = canvas;
            screenGroup = group;
            screenRoot = root;
            titleText = title;
            bodyText = body;
            pageIndexText = pageLabel;
        }
    }
}
