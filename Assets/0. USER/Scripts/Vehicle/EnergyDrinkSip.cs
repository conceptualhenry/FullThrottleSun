using FullThrottleSun.Vehicle.Phone;
using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// While the energy drink can is held near the head camera, refill sleep energy
    /// (<see cref="SleepTimer"/> and/or Dorisline <see cref="TimerManager"/>).
    /// Sleep drain / sip only matter after the phone tutorial is finished.
    /// </summary>
    [RequireComponent(typeof(HandGrabbable))]
    public class EnergyDrinkSip : MonoBehaviour
    {
        [SerializeField] SleepTimer sleepTimer;
        [SerializeField] TimerManager timerManager;
        [SerializeField] HandGrabbable grab;
        [SerializeField] Transform head;
        [SerializeField] PhoneOS phone;
        [SerializeField] float sipRadius = 0.28f;
        [SerializeField] float cooldown = 1.5f;

        float nextSipTime;

        void Awake()
        {
            if (grab == null)
                grab = GetComponent<HandGrabbable>();
            ResolveSleepSystems();
            ResolveHead();
            if (phone == null)
                phone = FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
        }

        void ResolveSleepSystems()
        {
            if (sleepTimer == null)
                sleepTimer = FindAnyObjectByType<SleepTimer>(FindObjectsInactive.Include);
            if (timerManager == null)
                timerManager = FindAnyObjectByType<TimerManager>(FindObjectsInactive.Include);
        }

        void ResolveHead()
        {
            if (head != null)
                return;

            var cam = FindAnyObjectByType<CarFollowCamera>();
            if (cam != null)
            {
                head = cam.transform;
                return;
            }

            var tagged = GameObject.FindWithTag("PlayerHead");
            if (tagged != null)
                head = tagged.transform;
        }

        void Update()
        {
            if (grab == null || !grab.IsHeld)
                return;
            if (Time.time < nextSipTime)
                return;
            if (phone == null)
                phone = FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
            if (phone != null && !phone.TutorialFinished && !phone.SkipTutorial)
                return;

            if (head == null)
                ResolveHead();
            if (head == null)
                return;

            float reach = sipRadius;
            var sphere = head.GetComponent<SphereCollider>();
            if (sphere != null && sphere.enabled)
                reach = Mathf.Max(reach, sphere.radius * MaxAbsScale(head) + 0.05f);

            if ((transform.position - head.position).sqrMagnitude > reach * reach)
                return;

            ResolveSleepSystems();
            if (sleepTimer == null && timerManager == null)
                return;

            if (sleepTimer != null)
                sleepTimer.RestartTimer();
            if (timerManager != null)
                timerManager.RestartSleepTimer();

            nextSipTime = Time.time + Mathf.Max(0.1f, cooldown);
        }

        static float MaxAbsScale(Transform t)
        {
            Vector3 s = t.lossyScale;
            return Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }
    }
}