using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Keeps free grabbable cabin props (phone / can / Rubik) from sliding out while driving.
    /// Out of cabin → snap back to each prop's <b>on-car</b> rest pose (car-local spawn),
    /// not a world-space origin. Settled free props re-parent onto the car.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HandGrabbable))]
    public class CabinLoosePropGuard : MonoBehaviour
    {
        [SerializeField] HandGrabbable grab;
        [SerializeField] Transform car;

        [Header("Cabin box (car-local)")]
        [Tooltip("Center of the keep-inside volume in car local space.")]
        [SerializeField] Vector3 cabinCenter = new Vector3(0f, 0.85f, 0.25f);
        [Tooltip("Full size of the keep-inside volume in car local space.")]
        [SerializeField] Vector3 cabinSize = new Vector3(1.5f, 1.1f, 2.0f);

        [Header("Settle / recover")]
        [Tooltip("Relative speed (m/s) below which a free prop re-parents onto the car.")]
        [SerializeField] float settleSpeed = 0.55f;
        [SerializeField] float settleAngularSpeed = 2.5f;
        [Tooltip("If farther than this from the car origin (m), hard-reseating.")]
        [SerializeField] float maxDistance = 2.2f;
        [SerializeField] float belowCarY = 0.85f;

        [Header("On-car rest pose (car local)")]
        [SerializeField] Vector3 restLocalPosition = new Vector3(0.25f, 0.85f, 0.55f);
        [SerializeField] Vector3 restLocalEuler = new Vector3(75f, 0f, 0f);
        [SerializeField] bool captureRestOnAwake = true;

        Rigidbody rb;
        Rigidbody carRb;
        bool restCaptured;
        float releasedAt = -999f;

        void Awake()
        {
            if (grab == null)
                grab = GetComponent<HandGrabbable>();
            rb = GetComponent<Rigidbody>();
            ResolveCar();
            if (captureRestOnAwake)
                CaptureOnCarRest();
        }

        void Start()
        {
            // Late capture if car / parent finished wiring after Awake.
            if (captureRestOnAwake && !restCaptured)
                CaptureOnCarRest();
        }

        void ResolveCar()
        {
            if (car == null)
            {
                var tire = GetComponentInParent<TireFrictionCar>()
                           ?? FindAnyObjectByType<TireFrictionCar>(FindObjectsInactive.Include);
                if (tire != null)
                    car = tire.transform;
                else if (transform.parent != null)
                    car = transform.parent;
            }
            if (car != null && carRb == null)
                carRb = car.GetComponent<Rigidbody>();
        }

        /// <summary>
        /// Store this prop's starting seat as car-local position/rotation (follows the car).
        /// </summary>
        public void CaptureOnCarRest()
        {
            ResolveCar();
            if (car == null)
                return;

            if (transform.parent == car)
            {
                restLocalPosition = transform.localPosition;
                restLocalEuler = transform.localEulerAngles;
            }
            else
            {
                restLocalPosition = car.InverseTransformPoint(transform.position);
                restLocalEuler = (Quaternion.Inverse(car.rotation) * transform.rotation).eulerAngles;
            }
            restCaptured = true;
        }

        void FixedUpdate()
        {
            if (grab != null && grab.IsHeld)
            {
                releasedAt = -999f;
                return;
            }

            ResolveCar();
            if (car == null || rb == null)
                return;

            // Already parked on the car (kinematic child) — leave it.
            if (transform.parent == car && rb.isKinematic)
                return;

            // Just released: give physics a short beat before auto-park.
            if (releasedAt < 0f)
                releasedAt = Time.time;
            bool grace = Time.time - releasedAt < 0.12f;

            Vector3 carPos = car.position;
            Vector3 pos = transform.position;
            float planar = Vector3.ProjectOnPlane(pos - carPos, car.up).magnitude;
            float below = Vector3.Dot(carPos - pos, car.up);
            Vector3 local = car.InverseTransformPoint(pos);
            Bounds cabin = new Bounds(cabinCenter, cabinSize);

            bool far = planar > maxDistance || below > belowCarY || pos.y < carPos.y - belowCarY;
            // Left the cabin → back to this prop's on-car rest slot.
            if (far || !cabin.Contains(local))
            {
                ReseatOnCar();
                return;
            }

            if (grace)
                return;

            Vector3 pointVel = carRb != null ? carRb.GetPointVelocity(pos) : Vector3.zero;
            float relSpeed = (rb.linearVelocity - pointVel).magnitude;
            if (relSpeed <= settleSpeed && rb.angularVelocity.magnitude <= settleAngularSpeed)
                ParkWhereSettled();
        }

        /// <summary>Stay where it landed, but ride as a kinematic child of the car.</summary>
        public void ParkWhereSettled()
        {
            if (car == null)
                return;

            Vector3 localPos = car.InverseTransformPoint(transform.position);
            Quaternion localRot = Quaternion.Inverse(car.rotation) * transform.rotation;

            transform.SetParent(car, false);
            transform.localPosition = localPos;
            transform.localRotation = localRot;

            FreezeAsKinematicChild();
        }

        /// <summary>Snap to the prop's original seat on the car (car-local rest).</summary>
        public void ReseatOnCar()
        {
            if (car == null)
                return;

            if (!restCaptured)
                CaptureOnCarRest();

            transform.SetParent(car, false);
            transform.localPosition = restLocalPosition;
            transform.localRotation = Quaternion.Euler(restLocalEuler);

            FreezeAsKinematicChild();
        }

        // Keep old name for any external callers / scene refs.
        public void Reseat() => ReseatOnCar();

        void FreezeAsKinematicChild()
        {
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.detectCollisions = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            releasedAt = -999f;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Transform root = car;
            if (root == null)
            {
                var tire = GetComponentInParent<TireFrictionCar>();
                if (tire != null)
                    root = tire.transform;
            }
            if (root == null)
                return;

            Gizmos.matrix = root.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.25f);
            Gizmos.DrawCube(cabinCenter, cabinSize);
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.9f);
            Gizmos.DrawWireCube(cabinCenter, cabinSize);

            Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(restLocalPosition, 0.04f);
        }
#endif
    }
}
