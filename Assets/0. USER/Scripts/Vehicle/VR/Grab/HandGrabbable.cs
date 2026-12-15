using FullThrottleSun.Controller;
using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Free prop grab (soda can, phone, etc.): overlap the hand sphere, then press Grip.
    /// While held the prop is kinematic and non-colliding so it cannot shove the car.
    /// On release it becomes a free rigidbody and only rests on cabin kit colliders
    /// (chassis contacts are ignored — those would yeet the drive Rigidbody).
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public class HandGrabbable : MonoBehaviour, IHandPinProvider
    {
        [Tooltip("Colliders the hand sphere must touch. Empty = colliders on this object / children.")]
        [SerializeField] Collider[] grabColliders;
        [Tooltip("Tie-break only among free props at the same distance. Higher wins.")]
        [SerializeField] int priority;
        [SerializeField] bool allowLeft = true;
        [SerializeField] bool allowRight = true;
        [Tooltip("Keep world scale while the hand drives the pose.")]
        [SerializeField] bool keepWorldScale = true;
        [Tooltip("Unparent on grab and enable Rigidbody physics on release.")]
        [SerializeField] bool physicsOnRelease = true;
        [Tooltip("Scales hand motion into release linear velocity.")]
        [SerializeField] float throwVelocityScale = 1.25f;
        [SerializeField] float throwAngularScale = 1f;
        [SerializeField] float maxThrowSpeed = 12f;

        [Header("Debug")]
        [SerializeField] bool held;
        [SerializeField] ControllerHand heldHand;

        Rigidbody rb;
        Vector3 localPos;
        Quaternion localRot = Quaternion.identity;
        Vector3 pinLocalPos;
        Quaternion pinLocalRot = Quaternion.identity;
        Vector3 cachedScale;
        Vector3 prevWorldPos;
        Quaternion prevWorldRot = Quaternion.identity;
        Vector3 throwVelocity;
        Vector3 throwAngularVelocity;
        bool hasMotionSample;

        public bool IsHeld => held;
        public ControllerHand HeldHand => heldHand;
        public int Priority => priority;

        public bool IsEligibleToGrab(ControllerHand hand)
        {
            if (held)
                return false;
            if (hand == ControllerHand.Left && !allowLeft)
                return false;
            if (hand == ControllerHand.Right && !allowRight)
                return false;
            return isActiveAndEnabled;
        }

        public bool TouchesHand(Vector3 handPosition, Quaternion handRotation, SphereCollider handCollider)
            => GrabOverlap.TouchesAny(handCollider, handPosition, handRotation, grabColliders);

        public float DistanceToHand(Vector3 handPosition)
        {
            float best = float.MaxValue;
            if (grabColliders == null)
                return best;
            for (int i = 0; i < grabColliders.Length; i++)
            {
                float d = GrabOverlap.DistanceToCollider(grabColliders[i], handPosition);
                if (d < best)
                    best = d;
            }
            return best;
        }

        void Awake()
        {
            if (grabColliders == null || grabColliders.Length == 0)
                grabColliders = GetComponentsInChildren<Collider>();
            cachedScale = transform.lossyScale;

            rb = GetComponent<Rigidbody>();
            if (physicsOnRelease && rb == null)
                rb = gameObject.AddComponent<Rigidbody>();
            if (rb != null)
            {
                // Parked / held: no contacts. Release turns detection back on.
                // None while parked — Interpolate on a child RB under the moving car causes seat drift.
                rb.isKinematic = true;
                rb.detectCollisions = false;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            IgnoreDriveChassisContacts();
        }

        /// <summary>
        /// Props may rest on <see cref="CarCabinCollisionAnchor"/> boxes, but must never
        /// generate contacts against the car's drive Rigidbody compound (hundreds of mesh
        /// colliders) — that is what launches the whole vehicle when a phone is jammed in.
        /// </summary>
        void IgnoreDriveChassisContacts()
        {
            var car = GetComponentInParent<TireFrictionCar>();
            if (car == null)
                return;

            Rigidbody driveRb = car.GetComponent<Rigidbody>();
            // Cabin unparents at runtime for MovePosition follow — Find under car may miss it.
            Transform cabin = null;
            var cabinAnchor = car.GetComponentInChildren<CarCabinCollisionAnchor>(true);
            if (cabinAnchor == null)
            {
                var all = Object.FindObjectsByType<CarCabinCollisionAnchor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].FollowTarget == car.transform)
                    {
                        cabinAnchor = all[i];
                        break;
                    }
                }
            }
            if (cabinAnchor != null)
                cabin = cabinAnchor.transform;
            else
                cabin = car.transform.Find(CarCabinCollisionAnchor.RootName);

            var mine = GetComponentsInChildren<Collider>(true);
            var others = car.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < mine.Length; i++)
            {
                Collider a = mine[i];
                if (a == null)
                    continue;
                for (int j = 0; j < others.Length; j++)
                {
                    Collider b = others[j];
                    if (b == null || b == a)
                        continue;
                    // Keep colliding with cabin kit so the prop can sit on the dash/seat.
                    if (cabin != null && (b.transform == cabin || b.transform.IsChildOf(cabin)))
                        continue;
                    Rigidbody owner = b.attachedRigidbody;
                    if (owner != null && owner != driveRb)
                        continue;
                    Physics.IgnoreCollision(a, b, true);
                }
            }
        }

        void OnEnable()
        {
            VrGrabBroker.Register(this);
            HandPinHub.Register(this);
        }

        void OnDisable()
        {
            if (held)
                Release();
            VrGrabBroker.Unregister(this);
            HandPinHub.Unregister(this);
            VrHandClaim.ReleaseAll(this);
        }

        void Update()
        {
            if (held)
            {
                if (!VrGrip.IsHeld(heldHand) || !VrGrip.TryGetWorldPose(heldHand, out Vector3 pos, out Quaternion rot))
                {
                    Release();
                    return;
                }

                Vector3 worldPos = pos + rot * localPos;
                Quaternion worldRot = rot * localRot;
                SampleThrowMotion(worldPos, worldRot);

                if (rb != null)
                {
                    rb.MovePosition(worldPos);
                    rb.MoveRotation(worldRot);
                }
                else
                {
                    transform.SetPositionAndRotation(worldPos, worldRot);
                }

                if (keepWorldScale)
                    SetLossyScale(cachedScale);
                return;
            }

            TryBeginIfSelected(ControllerHand.Left);
            if (!held)
                TryBeginIfSelected(ControllerHand.Right);
        }

        void TryBeginIfSelected(ControllerHand hand)
        {
            if (!VrGrabBroker.ShouldFreeGrabBegin(this, hand))
                return;
            BeginGrab(hand, requireClaim: true);
        }

        /// <summary>
        /// Force-grab for hand-off (e.g. Rubik's cube transfers hold to the other hand).
        /// Skips broker arbitration; still requires a free claim unless already owned by us.
        /// </summary>
        public bool TryForceGrab(ControllerHand hand)
        {
            if (held && heldHand == hand)
                return true;
            if (held)
                ReleaseInternal(dropPhysics: false);
            return BeginGrab(hand, requireClaim: true);
        }

        bool BeginGrab(ControllerHand hand, bool requireClaim)
        {
            if (!VrGrip.TryGetWorldPose(hand, out Vector3 pos, out Quaternion rot))
                return false;
            if (requireClaim && !VrHandClaim.TryClaim(hand, this) && !VrHandClaim.IsOwnedBy(hand, this))
                return false;
            if (!VrHandClaim.IsOwnedBy(hand, this))
                VrHandClaim.TryClaim(hand, this);

            held = true;
            heldHand = hand;
            cachedScale = transform.lossyScale;

            // Capture the pose the player sees (parented cabin child), then free the body.
            // Do not re-snap from a car-local slot — that is what twitched at high speed.
            var seat = GetComponent<CabinLoosePropGuard>();
            if (seat != null)
            {
                rb = seat.EnsurePhysicsBody();
            }
            else
            {
                Vector3 worldPos = transform.position;
                Quaternion worldRot = transform.rotation;
                if (physicsOnRelease && transform.parent != null)
                    transform.SetParent(null, true);
                transform.SetPositionAndRotation(worldPos, worldRot);
                rb = GetComponent<Rigidbody>();
                if (physicsOnRelease && rb == null)
                    rb = gameObject.AddComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.detectCollisions = false;
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    rb.position = worldPos;
                    rb.rotation = worldRot;
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }

            Vector3 grabPos = transform.position;
            Quaternion grabRot = transform.rotation;
            if (rb != null)
            {
                rb.isKinematic = true;
                // Must stay false while held — MovePosition into chassis would torque the car.
                rb.detectCollisions = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                grabPos = rb.position;
                grabRot = rb.rotation;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            IgnoreDriveChassisContacts();

            localPos = Quaternion.Inverse(rot) * (grabPos - pos);
            localRot = Quaternion.Inverse(rot) * grabRot;
            pinLocalPos = Quaternion.Inverse(grabRot) * (pos - grabPos);
            pinLocalRot = Quaternion.Inverse(grabRot) * rot;

            prevWorldPos = grabPos;
            prevWorldRot = grabRot;
            throwVelocity = Vector3.zero;
            throwAngularVelocity = Vector3.zero;
            hasMotionSample = false;
            return true;
        }

        void Release() => ReleaseInternal(dropPhysics: true);

        void ReleaseInternal(bool dropPhysics)
        {
            if (!held)
                return;

            ControllerHand hand = heldHand;
            held = false;
            VrHandClaim.Release(hand, this);

            var seat = GetComponent<CabinLoosePropGuard>();
            if (seat != null)
                seat.NotifyReleased();

            if (!dropPhysics || !physicsOnRelease)
                return;

            rb = GetComponent<Rigidbody>();
            if (rb == null)
                rb = gameObject.AddComponent<Rigidbody>();

            if (transform.parent != null)
                transform.SetParent(null, true);

            rb.isKinematic = false;
            rb.detectCollisions = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            IgnoreDriveChassisContacts();
            Vector3 v = Vector3.ClampMagnitude(throwVelocity * throwVelocityScale, maxThrowSpeed);
            // Match car motion when releasing in/near the cabin so the prop does not
            // inherit only hand jitter and slam through the floor relative to the car.
            var car = Object.FindFirstObjectByType<TireFrictionCar>();
            if (car != null)
            {
                Rigidbody carRb = car.GetComponent<Rigidbody>();
                if (carRb != null)
                {
                    Vector3 carVel = carRb.linearVelocity;
                    Vector3 toCar = transform.position - car.transform.position;
                    if (toCar.sqrMagnitude < 4f * 4f)
                    {
                        Vector3 relative = v - carVel;
                        if (relative.sqrMagnitude < 1.5f * 1.5f)
                            v = carVel + relative * 0.35f;
                        else
                            v = carVel + relative;
                    }
                }
            }
            rb.linearVelocity = v;
            rb.angularVelocity = throwAngularVelocity * throwAngularScale;
        }

        void SampleThrowMotion(Vector3 worldPos, Quaternion worldRot)
        {
            float dt = Time.deltaTime;
            if (dt < 1e-5f)
                return;

            if (hasMotionSample)
            {
                throwVelocity = (worldPos - prevWorldPos) / dt;
                Quaternion delta = worldRot * Quaternion.Inverse(prevWorldRot);
                delta.ToAngleAxis(out float angleDeg, out Vector3 axis);
                if (angleDeg > 180f)
                    angleDeg -= 360f;
                if (axis.sqrMagnitude > 1e-8f)
                    throwAngularVelocity = axis.normalized * (angleDeg * Mathf.Deg2Rad / dt);
                else
                    throwAngularVelocity = Vector3.zero;
            }

            prevWorldPos = worldPos;
            prevWorldRot = worldRot;
            hasMotionSample = true;
        }

        public bool TryGetPinnedPose(ControllerHand hand, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.identity;
            if (!held || hand != heldHand)
                return false;
            position = transform.TransformPoint(pinLocalPos);
            rotation = transform.rotation * pinLocalRot;
            return true;
        }

        void SetLossyScale(Vector3 worldScale)
        {
            Transform parent = transform.parent;
            Vector3 parentScale = parent != null ? parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(
                ApproxDiv(worldScale.x, parentScale.x),
                ApproxDiv(worldScale.y, parentScale.y),
                ApproxDiv(worldScale.z, parentScale.z));
        }

        static float ApproxDiv(float a, float b) => Mathf.Abs(b) < 1e-5f ? a : a / b;
    }
}
