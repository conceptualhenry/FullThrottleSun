using FullThrottleSun.Controller;
using FullThrottleSun.Vehicle;
using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// While held:
    /// Tutorial — A next, B previous.
    /// Incoming — B answer, A hang up / decline.
    /// In call — A hang up.
    /// Ready — A/B do nothing.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(PhoneOS))]
    [RequireComponent(typeof(HandGrabbable))]
    public class PhoneHandInteract : MonoBehaviour
    {
        [SerializeField] PhoneOS os;
        [SerializeField] HandGrabbable grab;
        [SerializeField] ControllerButton buttonA = ControllerButton.Primary;
        [SerializeField] ControllerButton buttonB = ControllerButton.Secondary;

        void Awake()
        {
            if (os == null)
                os = GetComponent<PhoneOS>();
            if (grab == null)
                grab = GetComponent<HandGrabbable>();
        }

        void Update()
        {
            if (os == null || grab == null || !grab.IsHeld)
                return;

            ControllerHand hand = grab.HeldHand;
            bool a = ButtonDown(buttonA, hand);
            bool b = ButtonDown(buttonB, hand);
            if (!a && !b)
                return;

            switch (os.Mode)
            {
                case PhoneMode.Tutorial:
                    if (a)
                        os.TutorialNext();
                    else if (b)
                        os.TutorialPrevious();
                    break;

                case PhoneMode.IncomingCall:
                    // Spec: A hang up / decline, B answer.
                    if (b)
                        os.AnswerCall();
                    else if (a)
                        os.DeclineOrHangUp();
                    break;

                case PhoneMode.InCall:
                    if (a)
                        os.DeclineOrHangUp();
                    break;

                case PhoneMode.Ready:
                default:
                    // After tutorial, A/B idle until a call comes in.
                    break;
            }
        }

        bool ButtonDown(ControllerButton button, ControllerHand heldHand)
        {
            if (VirtualController.GetButtonDown(button, heldHand)
                || VirtualController.GetButtonDown(button, Opposite(heldHand)))
                return true;

            if (SettingsMenu.IsOpen || KeyboardBindings.IsListening)
                return false;
            if (button == ControllerButton.Primary)
                return KeyboardBindings.WasPressedThisFrame(KeyboardAction.Handbrake);
            if (button == ControllerButton.Secondary)
                return KeyboardBindings.WasPressedThisFrame(KeyboardAction.Secondary);
            return false;
        }

        static ControllerHand Opposite(ControllerHand hand)
            => hand == ControllerHand.Left ? ControllerHand.Right : ControllerHand.Left;
    }
}
