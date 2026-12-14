using FullThrottleSun.Controller;
using FullThrottleSun.Vehicle.Phone;
using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Dash prompts + arrows synced to phone tutorial pages.
    /// Required actions only work on their page; A next is blocked until done.
    /// Page order: Grab → Steer → Gauges → Shift/Lights → Horn.
    /// </summary>
    [DefaultExecutionOrder(25)]
    public class PhoneGuidanceHints : MonoBehaviour
    {
        public enum PageKind
        {
            Grab,
            Steer,
            Gauges,
            Shift,
            Lights,
            Horn,
            None
        }

        public static PhoneGuidanceHints Instance { get; private set; }

        [SerializeField] PhoneOS os;
        [SerializeField] Transform phone;
        [SerializeField] TutorialDashPrompt dashPrompt;
        [SerializeField] SteeringWheelGrab wheelGrab;
        [SerializeField] ShiftLever shiftLever;
        [SerializeField] LightStalk lightStalk;
        [SerializeField] SteeringHorn horn;
        [SerializeField] Transform wheelArrowTarget;
        [SerializeField] Transform gaugesArrowTarget;
        [SerializeField] Transform shiftArrowTarget;
        [SerializeField] Transform lightsArrowTarget;
        [SerializeField] Transform hornArrowTarget;

        [TextArea(2, 4)]
        [SerializeField] string pickupPrompt =
            "Pick up the phone to start.\nRest your hand on it, then press the grip trigger to grab.";
        [TextArea(2, 4)]
        [SerializeField] string grabPagePrompt =
            "Press A to go to the next page.\nPress B to go back.";
        [TextArea(2, 4)]
        [SerializeField] string steerPrompt =
            "On this page: grab the steering wheel and turn it.\nThen press A.";
        [TextArea(2, 4)]
        [SerializeField] string steerReadyPrompt =
            "Nice turn. Press A for the next page.";
        [TextArea(2, 4)]
        [SerializeField] string gaugesPrompt =
            "Look at the gauges — left is RPM, right is speed.\nPress A to continue.";
        [TextArea(2, 4)]
        [SerializeField] string shiftPrompt =
            "On this page: grab the gear lever, then push/pull or flick the stick into Drive (D).\nTry the light stalk too.";
        [TextArea(2, 4)]
        [SerializeField] string shiftReadyPrompt =
            "You're in Drive. Press A for the next page.";
        [TextArea(2, 4)]
        [SerializeField] string hornPrompt =
            "On this page: press the horn in the center of the wheel.\nThen press A.";
        [TextArea(2, 4)]
        [SerializeField] string hornReadyPrompt =
            "Horn works. Press A to finish.";
        [TextArea(2, 4)]
        [SerializeField] string incomingPrompt =
            "The phone is ringing — grab it. B answer, A hang up.";
        [TextArea(2, 4)]
        [SerializeField] string blockedAdvancePrompt =
            "Finish this page's task before pressing A.";
        [TextArea(2, 4)]
        [SerializeField] string completePrompt =
            "Tutorial complete — you're free to drive.";
        [SerializeField] float completePromptSeconds = 3f;

        [SerializeField] Vector3 phoneArrowOffset = new Vector3(0.12f, 0.16f, 0.03f);
        [SerializeField] Vector3 wheelArrowOffset = new Vector3(0f, 0.08f, 0.12f);
        [SerializeField] Vector3 gaugesArrowOffset = new Vector3(0f, 0.06f, 0.05f);
        // Lever tip sits off the pivot — bias right/up so the arrow isn't on the hinge.
        [SerializeField] Vector3 shiftArrowOffset = new Vector3(0.16f, 0.08f, 0.04f);
        [SerializeField] Vector3 lightsArrowOffset = new Vector3(-0.08f, 0.06f, 0.02f);
        [SerializeField] Vector3 hornArrowOffset = new Vector3(0f, 0.02f, 0.08f);
        [SerializeField] float steerAngleNeeded = 20f;

        // Sticky completion so returning to a finished page still allows A.
        bool steerDone;
        bool shiftDone;
        bool hornDone;
        bool wasTutorialFinished;
        float completePromptUntil = -1f;

        string shown;
        bool arrowOn;
        Transform arrowTarget;

        public PhoneOS OS => os;

        void Awake()
        {
            Instance = this;
            ResolveRefs();
            wasTutorialFinished = os != null && os.TutorialFinished;
        }

        void OnEnable()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            ResolveRefs();
            if (os == null)
                return;

            if (!wasTutorialFinished && os.TutorialFinished)
            {
                wasTutorialFinished = true;
                completePromptUntil = Time.time + Mathf.Max(0.5f, completePromptSeconds);
                GuidanceSystem.Hide();
            }

            TrackPageProgress();
            ApplyCue();
        }

        public PageKind CurrentPageKind()
        {
            if (os == null || os.TutorialFinished || os.SkipTutorial)
                return PageKind.None;
            if (os.Mode == PhoneMode.IncomingCall)
                return PageKind.None;
            // Keep the active slide even if the phone was put down (need free hands for wheel / horn).
            if (os.Mode != PhoneMode.Tutorial)
                return PageKind.None;

            switch (os.TutorialIndex)
            {
                case 0: return PageKind.Grab;
                case 1: return PageKind.Steer;
                case 2: return PageKind.Gauges;
                case 3: return PageKind.Shift; // levers page: shift + lights
                case 4: return PageKind.Horn;
                default: return PageKind.None;
            }
        }

        public bool IsActionAllowed(PageKind kind)
        {
            if (os == null || os.TutorialFinished || os.SkipTutorial)
                return true;
            if (os.Mode != PhoneMode.Tutorial)
                return false;

            PageKind page = CurrentPageKind();
            if (kind == PageKind.Lights)
                return page == PageKind.Shift; // same levers slide
            return page == kind;
        }

        public bool CanAdvanceCurrentPage()
        {
            if (os == null || os.Mode != PhoneMode.Tutorial)
                return true;
            if (!os.IsHeld)
                return false;

            switch (CurrentPageKind())
            {
                case PageKind.Grab:
                case PageKind.Gauges:
                    return true;
                case PageKind.Steer:
                    return steerDone;
                case PageKind.Shift:
                    return shiftDone;
                case PageKind.Horn:
                    return hornDone;
                default:
                    return true;
            }
        }

        void TrackPageProgress()
        {
            if (os == null || os.TutorialFinished || os.Mode != PhoneMode.Tutorial)
                return;

            PageKind page = CurrentPageKind();
            if (page == PageKind.Steer
                && wheelGrab != null
                && wheelGrab.IsHolding
                && Mathf.Abs(wheelGrab.WheelAngle) >= steerAngleNeeded)
                steerDone = true;

            if (page == PageKind.Shift && IsInDrive())
                shiftDone = true;

            if (page == PageKind.Horn && horn != null && horn.IsSounding)
                hornDone = true;
        }

        bool IsInDrive()
        {
            if (shiftLever != null)
                return shiftLever.Gear == TireFrictionCar.AutoGear.Drive;
            var car = FindAnyObjectByType<TireFrictionCar>(FindObjectsInactive.Include);
            return car != null && car.Gear == TireFrictionCar.AutoGear.Drive;
        }

        void ApplyCue()
        {
            string next = null;
            bool wantArrow = false;
            Transform target = null;
            Vector3 offset = phoneArrowOffset;

            if (os.Mode == PhoneMode.IncomingCall)
            {
                next = incomingPrompt;
                wantArrow = !os.IsHeld;
                target = phone;
                offset = phoneArrowOffset;
            }
            else if (os.TutorialFinished || os.SkipTutorial)
            {
                if (Time.time < completePromptUntil)
                    next = completePrompt;
                else
                    next = null;
            }
            else if (os.Mode == PhoneMode.Tutorial)
            {
                // Still on the first slide and phone not held → pickup cue.
                if (!os.IsHeld && os.TutorialIndex == 0)
                {
                    next = pickupPrompt;
                    wantArrow = true;
                    target = phone;
                    offset = phoneArrowOffset;
                }
                else
                {
                    switch (CurrentPageKind())
                    {
                        case PageKind.Grab:
                            next = grabPagePrompt;
                            break;
                        case PageKind.Steer:
                            next = steerDone ? steerReadyPrompt : steerPrompt;
                            wantArrow = !steerDone;
                            target = wheelArrowTarget != null
                                ? wheelArrowTarget
                                : (wheelGrab != null ? wheelGrab.transform : null);
                            offset = wheelArrowOffset;
                            break;
                        case PageKind.Gauges:
                            next = gaugesPrompt;
                            wantArrow = gaugesArrowTarget != null;
                            target = gaugesArrowTarget;
                            offset = gaugesArrowOffset;
                            break;
                        case PageKind.Shift:
                            next = shiftDone ? shiftReadyPrompt : shiftPrompt;
                            wantArrow = !shiftDone;
                            target = shiftArrowTarget != null
                                ? shiftArrowTarget
                                : (shiftLever != null ? shiftLever.transform : null);
                            offset = shiftArrowOffset;
                            break;
                        case PageKind.Horn:
                            next = hornDone ? hornReadyPrompt : hornPrompt;
                            wantArrow = !hornDone;
                            target = hornArrowTarget != null
                                ? hornArrowTarget
                                : (horn != null ? horn.transform : null);
                            offset = hornArrowOffset;
                            break;
                    }
                }
            }
            else
            {
                next = pickupPrompt;
                wantArrow = true;
                target = phone;
                offset = phoneArrowOffset;
            }

            bool sameTarget = arrowTarget == target;
            if (next == shown && wantArrow == arrowOn && sameTarget)
                return;

            shown = next;
            arrowOn = wantArrow;
            arrowTarget = target;

            if (string.IsNullOrEmpty(next))
            {
                GuidanceSystem.Hide();
                if (dashPrompt != null)
                    dashPrompt.Clear();
                return;
            }

            if (dashPrompt != null)
                dashPrompt.SetMessage(next, true);

            if (wantArrow && target != null)
                GuidanceSystem.Show("", target, offset);
            else
                GuidanceSystem.Hide();
        }

        public void NotifyAdvanceBlocked()
        {
            if (dashPrompt == null || CanAdvanceCurrentPage())
                return;
            dashPrompt.SetMessage(blockedAdvancePrompt + "\n" + (shown ?? ""), true);
            shown = null; // force refresh next frame back to task text
        }

        void ResolveRefs()
        {
            if (os == null)
                os = GetComponent<PhoneOS>() ?? FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
            if (phone == null && os != null)
                phone = os.transform;
            if (dashPrompt == null)
                dashPrompt = FindAnyObjectByType<TutorialDashPrompt>(FindObjectsInactive.Include);
            if (wheelGrab == null)
                wheelGrab = FindAnyObjectByType<SteeringWheelGrab>(FindObjectsInactive.Include);
            if (wheelArrowTarget == null && wheelGrab != null)
            {
                var wheel = wheelGrab.transform.Find("Car_Steering_Wheel")
                            ?? wheelGrab.transform.Find("SteeringWheel");
                wheelArrowTarget = wheel != null ? wheel : wheelGrab.transform;
            }
            if (gaugesArrowTarget == null)
            {
                var gauges = FindAnyObjectByType<DashboardGauges>(FindObjectsInactive.Include);
                if (gauges != null)
                {
                    var speedo = gauges.transform.Find("Speedometer");
                    gaugesArrowTarget = speedo != null ? speedo : gauges.transform;
                }
            }
            if (shiftLever == null)
                shiftLever = FindAnyObjectByType<ShiftLever>(FindObjectsInactive.Include);
            if (shiftArrowTarget == null && shiftLever != null)
                shiftArrowTarget = shiftLever.transform;
            if (lightStalk == null)
                lightStalk = FindAnyObjectByType<LightStalk>(FindObjectsInactive.Include);
            if (lightsArrowTarget == null && lightStalk != null)
                lightsArrowTarget = lightStalk.transform;
            if (horn == null)
                horn = FindAnyObjectByType<SteeringHorn>(FindObjectsInactive.Include);
            if (hornArrowTarget == null && horn != null)
                hornArrowTarget = horn.transform;
        }

        void OnDisable()
        {
            shown = null;
            arrowOn = false;
            arrowTarget = null;
            GuidanceSystem.Hide();
            if (dashPrompt != null)
                dashPrompt.Clear();
        }
    }
}
