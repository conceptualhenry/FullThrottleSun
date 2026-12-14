using FullThrottleSun.Vehicle;
using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// Startup ring until the phone is grabbed. After all tutorial slides are finished
    /// (<see cref="PhoneOS.TutorialFinished"/>), queues the first EventManager phone call.
    /// Random events are gated in <see cref="EventManager"/> the same way.
    /// </summary>
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(PhoneOS))]
    public class PhoneTutorialDirector : MonoBehaviour
    {
        [SerializeField] PhoneOS os;
        [SerializeField] PhoneAttentionRinger ringer;
        [SerializeField] TireFrictionCar car;
        [SerializeField] EventManager eventManager;
        [SerializeField] float firstCallDelay = 20f;
        [SerializeField] float minSpeedForCallKmh = 15f;

        bool firstCallQueued;
        bool firstCallStarted;
        float readyAt = -1f;

        public static PhoneTutorialDirector Active { get; private set; }

        public bool TutorialComplete => os != null && os.TutorialFinished;

        /// <summary>No longer locks drive mid-tutorial — image slides only.</summary>
        public bool DriveLocked => false;

        void Awake()
        {
            if (os == null)
                os = GetComponent<PhoneOS>();
            if (ringer == null)
                ringer = GetComponent<PhoneAttentionRinger>();
        }

        void OnEnable()
        {
            Active = this;
            if (os != null)
                os.TutorialCompleted += OnTutorialCompleted;
        }

        void OnDisable()
        {
            if (os != null)
                os.TutorialCompleted -= OnTutorialCompleted;
            if (Active == this)
                Active = null;
        }

        void Start()
        {
            ResolveRefs();
            if (os != null && os.SkipTutorial)
            {
                if (ringer != null)
                    ringer.enabled = false;
                QueueFirstCall();
            }
        }

        void Update()
        {
            if (os == null)
                return;
            ResolveRefs();
            TickReadyCalls();
        }

        void OnTutorialCompleted()
        {
            QueueFirstCall();
        }

        void QueueFirstCall()
        {
            firstCallQueued = true;
            readyAt = Time.time;
        }

        void TickReadyCalls()
        {
            if (firstCallStarted || !firstCallQueued)
                return;
            if (os == null || !os.TutorialFinished)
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

        void ResolveRefs()
        {
            if (car == null)
                car = FindAnyObjectByType<TireFrictionCar>();
            if (eventManager == null)
                eventManager = FindAnyObjectByType<EventManager>();
            if (ringer == null)
                ringer = GetComponent<PhoneAttentionRinger>();
        }
    }
}
