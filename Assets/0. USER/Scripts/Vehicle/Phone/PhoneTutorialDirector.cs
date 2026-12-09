using FullThrottleSun.Vehicle;
using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// Startup: phone rings until picked up, then tutorial pages auto-advance.
    /// Car stays in Neutral until the shifter lesson (and starts in N).
    /// After tutorial, schedules an incoming call through EventManager.
    /// </summary>
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(PhoneOS))]
    public class PhoneTutorialDirector : MonoBehaviour
    {
        enum Step
        {
            WelcomePickup = 0,
            GrabWheel = 1,
            Throttle = 2,
            Brake = 3,
            Shifter = 4,
            TurnSignal = 5,
            Ready = 6
        }

        [SerializeField] PhoneOS os;
        [SerializeField] PhoneAttentionRinger ringer;
        [SerializeField] TireFrictionCar car;
        [SerializeField] SteeringWheelGrab wheel;
        [SerializeField] ShiftLever shifter;
        [SerializeField] CarLights lights;
        [SerializeField] float throttleThreshold = 0.35f;
        [SerializeField] float brakeThreshold = 0.35f;
        [SerializeField] EventManager eventManager;
        [SerializeField] float firstCallDelay = 12f;
        [SerializeField] float minSpeedForCallKmh = 8f;

        TireFrictionCar.AutoGear startGear;
        bool startGearCaptured;
        bool firstCallQueued;
        bool firstCallStarted;
        float readyAt = -1f;

        /// <summary>True until tutorial is fully finished — other systems can gate on this.</summary>
        public bool TutorialComplete => os != null && os.TutorialFinished;

        /// <summary>Blocks Drive/Reverse propulsion until the shifter lesson unlocks movement.</summary>
        public bool DriveLocked
            => os != null
               && os.Mode == PhoneMode.Tutorial
               && os.TutorialIndex < (int)Step.Shifter;

        void Awake()
        {
            if (os == null)
                os = GetComponent<PhoneOS>();
            if (ringer == null)
                ringer = GetComponent<PhoneAttentionRinger>();
        }

        void Start()
        {
            ResolveRefs();
            ForceNeutralStart();
            if (shifter != null)
            {
                startGear = shifter.Gear;
                startGearCaptured = true;
            }
        }

        void Update()
        {
            if (os == null)
                return;

            ResolveRefs();
            ApplyDriveLock();

            if (os.Mode == PhoneMode.Tutorial)
                TickTutorial();
            else if (os.Mode == PhoneMode.Ready)
                TickReadyCalls();
        }

        void TickTutorial()
        {
            var step = (Step)Mathf.Clamp(os.TutorialIndex, 0, (int)Step.Ready);
            bool done = false;

            switch (step)
            {
                case Step.WelcomePickup:
                    // Must pick up the buzzing phone before anything else.
                    done = os.IsHeld;
                    break;
                case Step.GrabWheel:
                    done = wheel != null && (wheel.LeftHolding || wheel.RightHolding);
                    break;
                case Step.Throttle:
                    done = car != null && car.ThrottleInput >= throttleThreshold;
                    break;
                case Step.Brake:
                    done = car != null && car.BrakeInput >= brakeThreshold;
                    break;
                case Step.Shifter:
                    done = shifter != null && startGearCaptured && shifter.Gear != startGear;
                    break;
                case Step.TurnSignal:
                    done = lights != null && lights.Turn != CarLights.TurnSignal.Off;
                    break;
                case Step.Ready:
                    if (readyAt < 0f)
                        readyAt = Time.time;
                    done = Time.time - readyAt >= 2.5f;
                    break;
            }

            if (!done)
                return;

            if (step == Step.Ready)
            {
                os.SetMode(PhoneMode.Ready);
                firstCallQueued = true;
                readyAt = Time.time;
            }
            else
            {
                os.CompleteCurrentTutorialStep();
                readyAt = -1f;
                if (step == Step.WelcomePickup)
                    RecaptureStartGear();
            }
        }

        void TickReadyCalls()
        {
            if (firstCallStarted || !firstCallQueued)
                return;
            if (car == null)
                return;
            if (Time.time - readyAt < firstCallDelay)
                return;
            if (car.SpeedKmh < minSpeedForCallKmh)
                return;

            ResolveRefs();
            if (eventManager == null)
                return;

            if (eventManager.TriggerPhoneEvent())
                firstCallStarted = true;
        }

        void ApplyDriveLock()
        {
            if (!DriveLocked)
                return;
            // Keep the car parked in N until the player reaches the shifter lesson.
            if (car != null && car.Gear != TireFrictionCar.AutoGear.Neutral)
                car.SetGear(TireFrictionCar.AutoGear.Neutral);
            if (shifter != null && shifter.Gear != TireFrictionCar.AutoGear.Neutral)
                shifter.SetGear(TireFrictionCar.AutoGear.Neutral);
        }

        void ForceNeutralStart()
        {
            if (shifter != null)
                shifter.SetGear(TireFrictionCar.AutoGear.Neutral);
            if (car != null)
                car.SetGear(TireFrictionCar.AutoGear.Neutral);
        }

        void RecaptureStartGear()
        {
            if (shifter == null)
                return;
            startGear = shifter.Gear;
            startGearCaptured = true;
        }

        void ResolveRefs()
        {
            if (car == null)
                car = FindAnyObjectByType<TireFrictionCar>();
            if (wheel == null)
                wheel = FindAnyObjectByType<SteeringWheelGrab>();
            if (shifter == null)
                shifter = FindAnyObjectByType<ShiftLever>();
            if (lights == null)
                lights = FindAnyObjectByType<CarLights>();
            if (eventManager == null)
                eventManager = FindAnyObjectByType<EventManager>();
            if (ringer == null)
                ringer = GetComponent<PhoneAttentionRinger>();

            if (!startGearCaptured && shifter != null)
            {
                startGear = shifter.Gear;
                startGearCaptured = true;
            }
        }
    }
}
