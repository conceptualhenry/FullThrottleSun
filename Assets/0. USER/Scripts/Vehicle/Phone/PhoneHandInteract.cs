using FullThrottleSun.Controller;
using FullThrottleSun.Vehicle;
using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// Grab hand-off like <see cref="RubiksCubeInteract"/>: either hand can take the phone,
    /// and releasing one hand while the other is gripping + touching transfers the hold.
    /// While held: Tutorial A/B pages; Incoming B answer / A hang up; InCall A hang up.
    /// </summary>
    [RequireComponent(typeof(PhoneOS))]
    [RequireComponent(typeof(HandGrabbable))]
    // Before HandGrabbable (-30) so hold can transfer before a physics drop.
    [DefaultExecutionOrder(-40)]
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
            if (grab == null)
                return;

            TryHandOff();
            TickButtons();
        }

        /// <summary>
        /// 1) Holding hand released Grip, other still Grip + touching → transfer.
        /// 2) Other hand Grip-down while touching while held → steal / alternate hand.
        /// </summary>
        void TryHandOff()
        {
            if (!grab.IsHeld)
                return;

            ControllerHand hold = grab.HeldHand;
            ControllerHand other = Opposite(hold);

            // Release-transfer (same as Rubik).
            if (!VrGrip.IsHeld(hold))
            {
                if (VrGrip.IsHeld(other) && HandTouchesPhone(other))
                    grab.TryForceGrab(other);
                return;
            }

            // Alternate: other hand presses Grip while overlapping the phone.
            if (VrGrip.IsDown(other) && HandTouchesPhone(other))
                grab.TryForceGrab(other);
        }

        void TickButtons()
        {
            if (os == null || !grab.IsHeld)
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
                    {
                        if (TutorialActionGate.CanAdvancePhonePage())
                            os.TutorialNext();
                        else
                        {
                            var hints = PhoneGuidanceHints.Instance
                                        ?? GetComponent<PhoneGuidanceHints>()
                                        ?? FindAnyObjectByType<PhoneGuidanceHints>();
                            if (hints != null)
                                hints.NotifyAdvanceBlocked();
                        }
                    }
                    else if (b)
                        os.TutorialPrevious();
                    break;

                case PhoneMode.IncomingCall:
                    if (b)
                        os.AnswerCall();
                    else if (a)
                        os.DeclineOrHangUp();
                    break;

                case PhoneMode.InCall:
                    if (a)
                        os.DeclineOrHangUp();
                    break;
            }
        }

        bool HandTouchesPhone(ControllerHand hand)
        {
            if (!VrGrip.TryGetHand(hand, out VRHand vrHand) || vrHand.GrabCollider == null)
                return false;
            if (!VrGrip.TryGetWorldPose(hand, out Vector3 pos, out Quaternion rot))
                return false;
            return grab.TouchesHand(pos, rot, vrHand.GrabCollider);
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
