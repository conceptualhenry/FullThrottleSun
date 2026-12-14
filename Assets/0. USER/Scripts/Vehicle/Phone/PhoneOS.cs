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
    /// Phone screen: tutorial sprites while held (A next / B prev), then call sprites.
    /// Random events stay locked until every tutorial page has been advanced past.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    [RequireComponent(typeof(HandGrabbable))]
    public class PhoneOS : MonoBehaviour
    {
        [SerializeField] HandGrabbable grab;
        [SerializeField] Canvas screenCanvas;
        [SerializeField] CanvasGroup screenGroup;
        [SerializeField] RectTransform screenRoot;
        [SerializeField] Image contentImage;
        [SerializeField] Text statusText;

        [Header("Tutorial slides (A next, B previous)")]
        [SerializeField] Sprite[] tutorialPages;

        [Header("Call screens")]
        [Tooltip("Shown on IncomingCall — phone icon + A hang up / B answer.")]
        [SerializeField] Sprite incomingCallSprite;
        [Tooltip("Optional. Falls back to incomingCallSprite while connected.")]
        [SerializeField] Sprite inCallSprite;
        [SerializeField] Sprite readyIdleSprite;

        [Header("Flow")]
        [SerializeField] bool skipTutorial;
        [SerializeField] float dimDelay = 2f;
        [SerializeField] float litAlpha = 1f;
        [SerializeField] float dimAlpha = 0.15f;

        PhoneMode mode = PhoneMode.Tutorial;
        int tutorialIndex;
        bool tutorialCompleted;
        bool built;
        bool wasHeld;
        float releasedAt = -999f;
        string callCaller = "Unknown Caller";

        public bool SkipTutorial => skipTutorial;
        public Canvas ScreenCanvas => screenCanvas;
        public RectTransform ScreenRoot => screenRoot;
        public bool IsHeld => grab != null && grab.IsHeld;
        public HandGrabbable Grab => grab;
        public PhoneMode Mode => mode;
        public int TutorialIndex => tutorialIndex;
        public int TutorialCount => tutorialPages != null ? tutorialPages.Length : 0;
        /// <summary>True once the player finishes every tutorial slide (or skip is on).</summary>
        public bool TutorialFinished => tutorialCompleted || skipTutorial;

        public event System.Action<PhoneMode> ModeChanged;
        public event System.Action TutorialCompleted;

        void Awake()
        {
            if (grab == null)
                grab = GetComponent<HandGrabbable>();
        }

        void Start()
        {
            EnsureUi();
            if (skipTutorial || TutorialCount == 0)
            {
                tutorialCompleted = true;
                SetMode(PhoneMode.Ready);
                SetScreenVisible(false);
                return;
            }

            tutorialIndex = 0;
            tutorialCompleted = false;
            SetMode(PhoneMode.Tutorial);
            // Ringing on dash — hide slides until grabbed.
            SetScreenVisible(false);
        }

        void Update()
        {
            EnsureUi();

            bool held = IsHeld;
            if (mode == PhoneMode.Tutorial)
            {
                // Slides only while held.
                SetScreenVisible(held);
                if (held)
                {
                    RefreshContent();
                    SetLit(true);
                }
            }
            else if (mode == PhoneMode.IncomingCall || mode == PhoneMode.InCall)
            {
                SetScreenVisible(true);
                SetLit(true);
            }
            else if (held)
            {
                SetScreenVisible(readyIdleSprite != null);
                RefreshContent();
                SetLit(true);
                releasedAt = -999f;
            }
            else if (wasHeld)
            {
                releasedAt = Time.time;
            }
            else if (releasedAt > 0f && Time.time - releasedAt >= dimDelay)
            {
                SetScreenVisible(false);
                releasedAt = -999f;
            }

            wasHeld = held;
        }

        public void TutorialNext()
        {
            if (mode != PhoneMode.Tutorial || !IsHeld)
                return;
            if (TutorialCount <= 0)
            {
                FinishTutorial();
                return;
            }

            if (tutorialIndex >= TutorialCount - 1)
            {
                FinishTutorial();
                return;
            }

            tutorialIndex++;
            RefreshContent();
        }

        public void TutorialPrevious()
        {
            if (mode != PhoneMode.Tutorial || !IsHeld)
                return;
            if (tutorialIndex <= 0)
                return;
            tutorialIndex--;
            RefreshContent();
        }

        void FinishTutorial()
        {
            if (tutorialCompleted)
                return;
            tutorialCompleted = true;
            SetMode(PhoneMode.Ready);
            SetScreenVisible(false);
            TutorialCompleted?.Invoke();
        }

        public void BeginIncomingCall(string caller)
        {
            if (!TutorialFinished || mode == PhoneMode.InCall || mode == PhoneMode.IncomingCall)
                return;
            StartIncomingCall(caller);
        }

        /// <summary>Debug / test: start a call even if the tutorial is not finished.</summary>
        public void ForceIncomingCall(string caller)
        {
            if (mode == PhoneMode.IncomingCall || mode == PhoneMode.InCall)
                DeclineOrHangUp();
            StartIncomingCall(caller);
        }

        void StartIncomingCall(string caller)
        {
            callCaller = string.IsNullOrEmpty(caller) ? "Unknown Caller" : caller;
            SetMode(PhoneMode.IncomingCall);
            SetScreenVisible(true);
            SetLit(true);
        }

        public void AnswerCall()
        {
            if (mode != PhoneMode.IncomingCall)
                return;
            SetMode(PhoneMode.InCall);
            SetScreenVisible(true);
            SetLit(true);
        }

        public void DeclineOrHangUp()
        {
            if (mode == PhoneMode.IncomingCall || mode == PhoneMode.InCall)
            {
                SetMode(PhoneMode.Ready);
                SetScreenVisible(IsHeld && readyIdleSprite != null);
            }
        }

        public void SetMode(PhoneMode next)
        {
            if (mode == next && built)
            {
                RefreshContent();
                return;
            }

            mode = next;
            RefreshContent();
            ModeChanged?.Invoke(mode);
        }

        void RefreshContent()
        {
            EnsureUi();
            if (contentImage == null)
                return;

            Sprite sprite = null;
            string status = "";

            switch (mode)
            {
                case PhoneMode.Tutorial:
                    if (tutorialPages != null && tutorialPages.Length > 0)
                    {
                        sprite = tutorialPages[Mathf.Clamp(tutorialIndex, 0, tutorialPages.Length - 1)];
                        status = (tutorialIndex + 1) + " / " + TutorialCount + "  A next · B back";
                    }
                    break;
                case PhoneMode.IncomingCall:
                    sprite = incomingCallSprite;
                    status = callCaller + "\nA hang up · B answer";
                    break;
                case PhoneMode.InCall:
                    sprite = inCallSprite != null ? inCallSprite : incomingCallSprite;
                    status = callCaller + "\nA hang up";
                    break;
                default:
                    sprite = readyIdleSprite;
                    status = "";
                    break;
            }

            contentImage.enabled = sprite != null;
            contentImage.sprite = sprite;
            contentImage.color = sprite != null ? Color.white : new Color(0.08f, 0.09f, 0.1f, 1f);
            contentImage.preserveAspect = true;

            // Screen stays phone-sized; tutorial landscape slides rotate 90° inside it.
            if (screenRoot != null)
                PhoneUIFactory.ApplyPose(screenRoot);
            PhoneUIFactory.ApplyContentOrientation(
                contentImage.rectTransform,
                landscapeSlide: mode == PhoneMode.Tutorial);

            if (statusText != null)
            {
                // Hide footer when a full instructional sprite is present (except page index in tutorial).
                bool showStatus = mode == PhoneMode.Tutorial
                                  || (mode == PhoneMode.IncomingCall && incomingCallSprite == null)
                                  || (mode == PhoneMode.InCall && inCallSprite == null && incomingCallSprite == null);
                statusText.enabled = showStatus && !string.IsNullOrEmpty(status);
                statusText.text = status;
            }
        }

        void SetLit(bool lit)
        {
            if (screenGroup == null)
                return;
            screenGroup.alpha = lit ? litAlpha : dimAlpha;
            screenGroup.interactable = false;
            screenGroup.blocksRaycasts = false;
        }

        void SetScreenVisible(bool visible)
        {
            if (screenCanvas != null)
                screenCanvas.enabled = visible;
            if (screenGroup != null)
                screenGroup.alpha = visible ? litAlpha : 0f;
        }

        void EnsureUi()
        {
            if (built && screenCanvas != null && contentImage != null)
                return;

            // Prefer the scene object under Phone/Screen (editable in Hierarchy).
            if (screenCanvas != null && contentImage != null)
            {
                built = true;
                return;
            }

            if (PhoneUIFactory.TryBindExisting(this, out screenCanvas, out screenGroup, out screenRoot, out contentImage, out statusText))
            {
                built = true;
                return;
            }

            built = true;
            PhoneUIFactory.Build(this, out screenCanvas, out screenGroup, out screenRoot, out contentImage, out statusText);
        }

        internal void BindBuiltUi(
            Canvas canvas,
            CanvasGroup group,
            RectTransform root,
            Image content,
            Text status)
        {
            screenCanvas = canvas;
            screenGroup = group;
            screenRoot = root;
            contentImage = content;
            statusText = status;
        }
    }
}
