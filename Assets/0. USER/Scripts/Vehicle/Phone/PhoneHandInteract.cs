using FullThrottleSun.Controller;
using FullThrottleSun.Vehicle;
using UnityEngine;

namespace FullThrottleSun.Vehicle.Phone
{
    /// <summary>
    /// While the phone is held: Interact (Secondary / B-Y, or keyboard Secondary) advances to the next page.
    /// Grab stays on Grip via <see cref="HandGrabbable"/>.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(PhoneOS))]
    [RequireComponent(typeof(HandGrabbable))]
    public class PhoneHandInteract : MonoBehaviour
    {
        [SerializeField] PhoneOS os;
        [SerializeField] HandGrabbable grab;
        [SerializeField] ControllerButton interactButton = ControllerButton.Secondary;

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
            bool pressed = VirtualController.GetButtonDown(interactButton, hand)
                           || VirtualController.GetButtonDown(interactButton, Opposite(hand));

            // Keyboard Secondary also counts while held (Left Shift by default).
            if (!pressed && !SettingsMenu.IsOpen && !KeyboardBindings.IsListening)
                pressed = KeyboardBindings.WasPressedThisFrame(KeyboardAction.Secondary);

            if (pressed)
                os.NextPage();
        }

        static ControllerHand Opposite(ControllerHand hand)
            => hand == ControllerHand.Left ? ControllerHand.Right : ControllerHand.Left;
    }
}
