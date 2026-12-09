using FullThrottleSun.Vehicle;
using UnityEngine;
using UnityEngine.UI;

namespace FullThrottleSun.Vehicle.Phone
{
    public enum PhoneMode
    {
        Tutorial,
        Ready,
        IncomingCall,
        InCall
    }

    /// <summary>
    /// Mode-driven phone screen. Tutorial pages auto-advance when objectives complete.
    /// After tutorial: Ready, then IncomingCall / InCall. No on-screen buttons.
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
            public Color background;
            public string hint;
        }

        [SerializeField] HandGrabbable grab;
        [SerializeField] Canvas screenCanvas;
        [SerializeField] CanvasGroup screenGroup;
        [SerializeField] RectTransform screenRoot;
        [SerializeField] Image backgroundImage;
        [SerializeField] Text titleText;
        [SerializeField] Text bodyText;
        [SerializeField] Text pageIndexText;
        [SerializeField] Text hintText;
        [SerializeField] float dimDelay = 2f;
        [SerializeField] float litAlpha = 1f;
        [SerializeField] float dimAlpha = 0.22f;

        [Header("Tutorial defaults (colored pages)")]
        [SerializeField] Page[] tutorialPages =
        {
            new Page
            {
                title = "Incoming Lesson",
                body = "Your phone is buzzing.\n\nPick it up with Grip to start the driving tutorial.\nYou can't continue until these lessons are done.",
                background = new Color(0.12f, 0.18f, 0.28f, 1f),
                hint = "Pick up the buzzing phone"
            },
            new Page
            {
                title = "Steering",
                body = "Grab the steering wheel with Grip.\nTurn left and right a little.",
                background = new Color(0.16f, 0.28f, 0.22f, 1f),
                hint = "Hold the wheel"
            },
            new Page
            {
                title = "Throttle",
                body = "Press the right trigger to accelerate.\nEase into it.",
                background = new Color(0.28f, 0.22f, 0.12f, 1f),
                hint = "Give it gas"
            },
            new Page
            {
                title = "Brake",
                body = "Press the left trigger to brake.\nCome to a controlled stop.",
                background = new Color(0.30f, 0.14f, 0.14f, 1f),
                hint = "Brake"
            },
            new Page
            {
                title = "Shifter",
                body = "Car starts in Neutral.\nGrab the shift lever and move it into Drive (or Reverse).",
                background = new Color(0.22f, 0.16f, 0.30f, 1f),
                hint = "Shift out of Neutral"
            },
            new Page
            {
                title = "Signals",
                body = "Use the light stalk to turn on a blinker.\nLeft or right — either works.",
                background = new Color(0.28f, 0.24f, 0.10f, 1f),
                hint = "Turn signal on"
            },
            new Page
            {
                title = "Ready",
                body = "Lessons done.\n\nKeep driving — calls may come in.\nPick up the phone: A answer, B decline / hang up.",
                background = new Color(0.10f, 0.26f, 0.20f, 1f),
                hint = "Drive on"
            },
        };

        [SerializeField] Page readyPage = new Page
        {
            title = "Drive",
            body = "No active call.\nMusic / map hooks come later.",
            background = new Color(0.12f, 0.14f, 0.16f, 1f),
            hint = "Waiting…"
        };

        [SerializeField] Page incomingPage = new Page
        {
            title = "Incoming",
            body = "Unknown Caller\n\nPick up the phone\nA — Answer\nB — Decline",
            background = new Color(0.08f, 0.32f, 0.18f, 1f),
            hint = "A answer · B decline"
        };

        [SerializeField] Page inCallPage = new Page
        {
            title = "On Call",
            body = "Connected\n\n…\n\nB — Hang up",
            background = new Color(0.10f, 0.20f, 0.34f, 1f),
            hint = "B hang up"
        };

        PhoneMode mode = PhoneMode.Tutorial;
        int tutorialIndex;
        float releasedAt = -999f;
        bool wasHeld;
        bool built;
        string callCaller = "Unknown Caller";

        public Canvas ScreenCanvas => screenCanvas;
        public RectTransform ScreenRoot => screenRoot;
        public bool IsHeld => grab != null && grab.IsHeld;
        public HandGrabbable Grab => grab;
        public PhoneMode Mode => mode;
        public int TutorialIndex => tutorialIndex;
        public int TutorialCount => tutorialPages != null ? tutorialPages.Length : 0;
        public bool TutorialFinished => mode != PhoneMode.Tutorial;

        public event System.Action<PhoneMode> ModeChanged;
        public event System.Action<int> TutorialAdvanced;

        void Awake()
        {
            if (grab == null)
                grab = GetComponent<HandGrabbable>();
        }

        void Start()
        {
            EnsureUi();
            SetMode(PhoneMode.Tutorial);
            ShowTutorialPage(0);
            // Tutorial stays readable on the dash.
            SetLit(true);
        }

        void Update()
        {
            EnsureUi();

            bool held = IsHeld;
            if (mode == PhoneMode.Tutorial)
            {
                SetLit(true);
            }
            else if (mode == PhoneMode.IncomingCall || mode == PhoneMode.InCall)
            {
                SetLit(true);
            }
            else if (held)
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
                RefreshContent();
                SetLit(false);
                releasedAt = -999f;
            }

            wasHeld = held;
        }

        public void CompleteCurrentTutorialStep()
        {
            if (mode != PhoneMode.Tutorial || tutorialPages == null || tutorialPages.Length == 0)
                return;

            if (tutorialIndex >= tutorialPages.Length - 1)
            {
                SetMode(PhoneMode.Ready);
                return;
            }

            ShowTutorialPage(tutorialIndex + 1);
            TutorialAdvanced?.Invoke(tutorialIndex);
        }

        public void BeginIncomingCall(string caller)
        {
            if (mode == PhoneMode.Tutorial || mode == PhoneMode.InCall)
                return;
            callCaller = string.IsNullOrEmpty(caller) ? "Unknown Caller" : caller;
            SetMode(PhoneMode.IncomingCall);
        }

        public void AnswerCall()
        {
            if (mode != PhoneMode.IncomingCall)
                return;
            SetMode(PhoneMode.InCall);
        }

        public void DeclineOrHangUp()
        {
            if (mode == PhoneMode.IncomingCall || mode == PhoneMode.InCall)
                SetMode(PhoneMode.Ready);
        }

        public void SetMode(PhoneMode next)
        {
            if (mode == next && built)
            {
                RefreshContent();
                return;
            }

            mode = next;
            if (mode == PhoneMode.Tutorial && tutorialIndex >= TutorialCount)
                tutorialIndex = Mathf.Max(0, TutorialCount - 1);
            RefreshContent();
            SetLit(true);
            ModeChanged?.Invoke(mode);
        }

        void ShowTutorialPage(int index)
        {
            if (tutorialPages == null || tutorialPages.Length == 0)
                return;
            tutorialIndex = Mathf.Clamp(index, 0, tutorialPages.Length - 1);
            RefreshContent();
            SetLit(true);
        }

        void RefreshContent()
        {
            EnsureUi();
            Page page = mode switch
            {
                PhoneMode.Tutorial => tutorialPages != null && tutorialPages.Length > 0
                    ? tutorialPages[Mathf.Clamp(tutorialIndex, 0, tutorialPages.Length - 1)]
                    : readyPage,
                PhoneMode.IncomingCall => WithCaller(incomingPage),
                PhoneMode.InCall => WithCaller(inCallPage),
                _ => readyPage
            };

            if (titleText != null)
                titleText.text = page.title;
            if (bodyText != null)
                bodyText.text = page.body;
            if (hintText != null)
                hintText.text = page.hint;
            if (backgroundImage != null)
                backgroundImage.color = page.background;
            if (pageIndexText != null)
            {
                pageIndexText.text = mode == PhoneMode.Tutorial
                    ? $"{tutorialIndex + 1} / {TutorialCount}"
                    : mode.ToString();
            }
        }

        Page WithCaller(Page template)
        {
            var p = template;
            if (mode == PhoneMode.IncomingCall)
                p.body = $"{callCaller}\n\nPick up the phone\nA — Answer\nB — Decline";
            else if (mode == PhoneMode.InCall)
                p.body = $"{callCaller}\n\nConnected\n\nB — Hang up";
            return p;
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
            PhoneUIFactory.Build(
                this,
                out screenCanvas,
                out screenGroup,
                out screenRoot,
                out backgroundImage,
                out titleText,
                out bodyText,
                out pageIndexText,
                out hintText);
        }

        internal void BindBuiltUi(
            Canvas canvas,
            CanvasGroup group,
            RectTransform root,
            Image background,
            Text title,
            Text body,
            Text pageLabel,
            Text hint)
        {
            screenCanvas = canvas;
            screenGroup = group;
            screenRoot = root;
            backgroundImage = background;
            titleText = title;
            bodyText = body;
            pageIndexText = pageLabel;
            hintText = hint;
        }
    }
}
