using FullThrottleSun.Vehicle.Phone;
using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Drives <see cref="GuidanceSystem"/> for the phone: pickup, then incoming call.
    /// </summary>
    [DefaultExecutionOrder(25)]
    public class PhoneGuidanceHints : MonoBehaviour
    {
        [SerializeField] PhoneOS os;
        [SerializeField] Transform phone;
        [SerializeField] string pickupPrompt = "Should I pick up the phone now?";
        [SerializeField] string incomingPrompt = "The phone is ringing — grab it. B answer, A hang up.";
        [SerializeField] Vector3 phoneArrowOffset = new Vector3(0.12f, 0.16f, 0.03f);

        string shown;

        void Awake()
        {
            if (os == null)
                os = GetComponent<PhoneOS>() ?? FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
            if (phone == null && os != null)
                phone = os.transform;
        }

        void Update()
        {
            if (os == null || phone == null)
                return;

            string next = null;
            if (!os.IsHeld && os.Mode == PhoneMode.Tutorial && !os.TutorialFinished)
                next = pickupPrompt;
            else if (os.Mode == PhoneMode.IncomingCall)
                next = incomingPrompt;

            if (next == shown)
                return;

            shown = next;
            if (string.IsNullOrEmpty(next))
                GuidanceSystem.Hide();
            else
                GuidanceSystem.Show(next, phone, phoneArrowOffset);
        }

        void OnDisable()
        {
            if (shown != null)
            {
                shown = null;
                GuidanceSystem.Hide();
            }
        }
    }
}
