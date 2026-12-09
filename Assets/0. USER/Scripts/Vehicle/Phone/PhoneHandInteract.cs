using FullThrottleSun.Controller;
using FullThrottleSun.Vehicle;
using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// Grip grab is handled by <see cref="HandGrabbable"/>.
    /// Call controls (while held): A/Primary answer, B/Secondary decline or hang up.
    /// Tutorial pages advance from <see cref="PhoneTutorialDirector"/>, not from a button.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(PhoneOS))]
    [RequireComponent(typeof(HandGrabbable))]
    public class PhoneHandInteract : MonoBehaviour
    {
        [SerializeField] PhoneOS os;
        [SerializeField] HandGrabbable grab;
        [SerializeField] ControllerButton answerButton = ControllerButton.Primary;
        [SerializeField] ControllerButton hangUpButton = ControllerButton.Secondary;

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
            bool answer = ButtonDown(answerButton, hand);
            bool hang = ButtonDown(hangUpButton, hand);

            if (os.Mode == PhoneMode.IncomingCall)
            {
                if (answer)
                    os.AnswerCall();
                else if (hang)
                    os.DeclineOrHangUp();
                return;
            }

            if (os.Mode == PhoneMode.InCall && hang)
                os.DeclineOrHangUp();
        }

        bool ButtonDown(ControllerButton button, ControllerHand heldHand)
        {
            if (VirtualController.GetButtonDown(button, heldHand)
                || VirtualController.GetButtonDown(button, Opposite(heldHand)))
                return true;

            // Keyboard fallbacks while held.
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
