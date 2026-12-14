using FullThrottleSun.Controller;
using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Lever2 stalk for lights only. Grab Lever2, then that hand's stick —
    /// forward/back = high/low beam (hold to flash-toggle), right/left = turn signals.
    /// Wipers are on Lever1 / <see cref="WiperStalk"/>.
    /// </summary>
    [DefaultExecutionOrder(-45)]
    public class LightStalk : MonoBehaviour, IHandPinProvider
    {
        [SerializeField] CarLights lights;
        [SerializeField] CarFollowCamera viewCamera;
        [SerializeField] SteeringWheelGrab wheelGrab;
        [SerializeField] WiperStalk wiperStalk;
        [SerializeField] Transform carRoot;

        [Header("Grab")]
        [SerializeField] float touchRadius = 0.055f;

        [Header("Stick")]
        [Tooltip("Deadzone for turn (X) and beam (Y) flicks.")]
        [SerializeField] float stickThreshold = 0.65f;

        [Header("Hand — beam")]
        [Tooltip("How far (m) to push/pull the hand along the car to flick high/low.")]
        [SerializeField] float beamPushMeters = 0.04f;
        [Tooltip("Seconds after a beam flick before holding that pose starts high↔low toggling.")]
        [SerializeField] float beamHoldDelay = 0.2f;
        [SerializeField] float beamToggleInterval = 0.25f;

        [Header("Stalk pose (visual)")]
        [SerializeField] float turnTiltDegrees = 18f;
        [SerializeField] float beamTiltDegrees = 12f;
        [SerializeField] float poseLerp = 12f;

        [Header("Debug")]
        [SerializeField] bool held;
        [SerializeField] ControllerHand heldHand;

        Collider leverCollider;
        Quaternion restLocalRotation;
        bool stickWasUp, stickWasDown;
        Vector3 grabHandLocal;
        Vector3 pinLocalPosition;
        Quaternion pinLocalRotation = Quaternion.identity;
        bool beamWasFwd, beamWasBack;
        float beamHoldTimer = -1f;
        int beamHoldDir;
        float beamToggleTimer;

        public static bool IsHeld { get; private set; }
        public static LightStalk Active { get; private set; }

        public bool IsHolding(ControllerHand hand) => held && heldHand == hand;

        public float DistanceTo(Vector3 worldPosition)
        {
            if (leverCollider != null)
                return Vector3.Distance(leverCollider.ClosestPoint(worldPosition), worldPosition);
            return Vector3.Distance(transform.position, worldPosition);
        }

        public bool Touches(Vector3 worldPosition) => Touches(worldPosition, Quaternion.identity, null);

        public bool Touches(Vector3 worldPosition, Quaternion worldRotation, SphereCollider handCollider)
        {
            float maxDist = touchRadius;
            if (leverCollider != null)
            {
                if ((leverCollider.ClosestPoint(worldPosition) - worldPosition).sqrMagnitude <= maxDist * maxDist)
                    return true;
                if (handCollider != null
                    && Physics.ComputePenetration(
                        handCollider, worldPosition, worldRotation,
                        leverCollider, leverCollider.transform.position, leverCollider.transform.rotation,
                        out _, out _))
                    return true;
            }
            return (transform.position - worldPosition).sqrMagnitude <= maxDist * maxDist;
        }

        /// <summary>World pose the hand should freeze at while gripping the stalk.</summary>
        public bool TryGetPinnedPose(ControllerHand hand, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.identity;
            if (!held || hand != heldHand)
                return false;
            position = transform.TransformPoint(pinLocalPosition);
            rotation = transform.rotation * pinLocalRotation;
            return true;
        }

        void Awake()
        {
            if (lights == null)
                lights = GetComponentInParent<CarLights>();
            if (carRoot == null)
                carRoot = GetComponentInParent<TireFrictionCar>()?.transform ?? transform.root;
            if (viewCamera == null)
                viewCamera = FindAnyObjectByType<CarFollowCamera>();
            if (wheelGrab == null)
                wheelGrab = GetComponentInParent<SteeringWheelGrab>()
                            ?? FindAnyObjectByType<SteeringWheelGrab>();
            if (wiperStalk == null)
                wiperStalk = FindAnyObjectByType<WiperStalk>();

            restLocalRotation = transform.localRotation;
            ResolveCollider();
            HandPinHub.Register(this);
        }

        void ResolveCollider()
        {
            leverCollider = GetComponent<Collider>();
            if (leverCollider == null)
                Debug.LogWarning("[LightStalk] No Collider on Lever2 — add one in the editor (trigger recommended).", this);
        }

        void OnDisable()
        {
            if (held)
                VrHandClaim.Release(heldHand, this);
            held = false;
            IsHeld = false;
            if (Active == this)
                Active = null;
            HandPinHub.Unregister(this);
            VrHandClaim.ReleaseAll(this);
        }

        void Update()
        {
            if (lights == null)
                return;

            float turnPose = 0f;
            float beamPose = 0f;
            bool lightsAllowed = TutorialActionGate.CanUseLights;

            if (lightsAllowed)
                UpdateGrab();
            else if (held)
            {
                VrHandClaim.Release(heldHand, this);
                held = false;
            }

            IsHeld = held;
            Active = held ? this : (Active == this ? null : Active);

            if (lightsAllowed && held)
            {
                Vector2 stick = VirtualController.GetThumbstick(heldHand);
                HandleTurn(stick.x);
                HandleBeam(stick.y);
                turnPose = Mathf.Abs(stick.x) > stickThreshold ? Mathf.Sign(stick.x) : 0f;
                beamPose = Mathf.Abs(stick.y) > stickThreshold ? Mathf.Sign(stick.y) : 0f;
            }
            else
            {
                stickWasUp = stickWasDown = false;
                beamWasFwd = beamWasBack = false;
                beamHoldTimer = -1f;
                beamHoldDir = 0;
            }

            Quaternion target = restLocalRotation
                                * Quaternion.Euler(beamPose * beamTiltDegrees, 0f, -turnPose * turnTiltDegrees);
            transform.localRotation = Quaternion.Slerp(
                transform.localRotation, target, 1f - Mathf.Exp(-poseLerp * Time.deltaTime));
        }

        void UpdateGrab()
        {
            if (!VirtualController.IsTrackedController)
            {
                held = false;
                return;
            }

            if (held)
            {
                if (!VrGrip.IsHeld(heldHand)
                    || !VirtualController.GetState(heldHand).isTracked)
                {
                    VrHandClaim.Release(heldHand, this);
                    held = false;
                }
                return;
            }

            TryGrab(ControllerHand.Left);
            if (!held)
                TryGrab(ControllerHand.Right);
        }

        void TryGrab(ControllerHand hand)
        {
            if (!VrGrip.IsDown(hand))
                return;
            if (!VrHandClaim.IsFree(hand) && !VrHandClaim.IsOwnedBy(hand, this))
                return;
            if (wheelGrab != null
                && ((hand == ControllerHand.Left && wheelGrab.LeftHolding)
                    || (hand == ControllerHand.Right && wheelGrab.RightHolding)))
                return;
            if (!TryGetHandWorld(hand, out Vector3 worldPos, out Quaternion worldRot))
                return;

            SphereCollider handCol = null;
            if (VrGrip.TryGetHand(hand, out VRHand vrHand))
                handCol = vrHand.GrabCollider;

            if (!Touches(worldPos, worldRot, handCol))
                return;

            // Prefer whichever surface is closer to the hand centre (hands are large and overlap both).
            float leverDist = DistanceTo(worldPos);
            float wheelDist = wheelGrab != null ? wheelGrab.DistanceToWheel(worldPos) : float.MaxValue;
            bool wheelTouch = wheelGrab != null && handCol != null
                              && wheelGrab.TouchesWheelWorld(worldPos, worldRot, handCol);
            if (wheelTouch && wheelDist + 0.01f < leverDist)
                return;

            // Lever1 (wipers) often overlaps — only yield if that stalk is clearly closer.
            if (wiperStalk != null
                && wiperStalk.Touches(worldPos, worldRot, handCol)
                && wiperStalk.DistanceTo(worldPos) + 0.025f < leverDist)
                return;

            if (VrGrabBroker.PreferFreeOverCockpit(hand, worldPos, worldRot, handCol, leverDist))
                return;

            if (!VrHandClaim.TryClaim(hand, this))
                return;

            held = true;
            heldHand = hand;
            grabHandLocal = carRoot.InverseTransformPoint(worldPos);
            pinLocalPosition = transform.InverseTransformPoint(worldPos);
            pinLocalRotation = Quaternion.Inverse(transform.rotation) * worldRot;
            beamHoldTimer = -1f;
            beamHoldDir = 0;
        }

        bool TryGetHandWorld(ControllerHand hand, out Vector3 worldPos, out Quaternion worldRot)
        {
            worldPos = default;
            worldRot = Quaternion.identity;
            if (viewCamera == null || !viewCamera.IsHeadTracked || viewCamera.Target == null)
                return false;
            var state = VirtualController.GetState(hand);
            if (!state.isTracked)
                return false;
            if (!viewCamera.TryTrackedToTarget(state.position, state.rotation, out Vector3 localPos, out Quaternion localRot))
                return false;
            worldPos = viewCamera.Target.TransformPoint(localPos);
            worldRot = viewCamera.Target.rotation * localRot;
            return true;
        }

        void HandleTurn(float stickY)
        {
            bool up = stickY > stickThreshold;
            bool down = stickY < -stickThreshold;
            if (up && !stickWasUp)
                lights.PulseTurn(CarLights.TurnSignal.Right);
            if (down && !stickWasDown)
                lights.PulseTurn(CarLights.TurnSignal.Left);
            stickWasUp = up;
            stickWasDown = down;
        }

        void HandleBeam(float axis)
        {
            // + = 前 / 远光, − = 后 / 近光
            bool fwd = axis > stickThreshold;
            bool back = axis < -stickThreshold;

            if (fwd && !beamWasFwd)
            {
                lights.SetBeam(CarLights.BeamMode.High);
                beamHoldDir = 1;
                beamHoldTimer = beamHoldDelay;
                beamToggleTimer = 0f;
            }
            if (back && !beamWasBack)
            {
                lights.SetBeam(CarLights.BeamMode.Low);
                beamHoldDir = -1;
                beamHoldTimer = beamHoldDelay;
                beamToggleTimer = 0f;
            }

            bool holding = (beamHoldDir > 0 && fwd) || (beamHoldDir < 0 && back);
            if (!holding)
            {
                beamHoldTimer = -1f;
            }
            else if (beamHoldTimer >= 0f)
            {
                beamHoldTimer -= Time.deltaTime;
                if (beamHoldTimer <= 0f)
                {
                    beamToggleTimer -= Time.deltaTime;
                    if (beamToggleTimer <= 0f)
                    {
                        lights.ToggleBeamHighLow();
                        beamToggleTimer = beamToggleInterval;
                    }
                }
            }

            beamWasFwd = fwd;
            beamWasBack = back;
        }
    }
}
