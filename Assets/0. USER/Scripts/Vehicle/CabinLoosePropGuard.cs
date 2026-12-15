using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Cabin props (phone / can / Rubik) stay glued to one car-local seat while parked.
    ///
    /// Parked = pure Transform child of the car (no Rigidbody). Nested RBs under the drive
    /// body are what made props crawl backward while driving. Colliders become triggers
    /// before the RB is removed so they never merge into the car compound (that flipped the car).
    ///
    /// Throw → free RB → when settled, re-park at the landed car-local pose.
    /// Lost far away → original rest seat.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HandGrabbable))]
    public class CabinLoosePropGuard : MonoBehaviour
    {
        [SerializeField] HandGrabbable grab;
        [SerializeField] Transform car;

        [Header("Cabin box (car-local)")]
        [SerializeField] Vector3 cabinCenter = new Vector3(0f, 0.85f, 0.25f);
        [SerializeField] Vector3 cabinSize = new Vector3(1.6f, 1.3f, 2.2f);

        [Header("Settle / recover")]
        [SerializeField] float settleSpeed = 0.55f;
        [SerializeField] float settleAngularSpeed = 2.5f;
        [SerializeField] float maxDistance = 4f;
        [SerializeField] float belowCarY = 1.2f;
        [SerializeField] float releaseGrace = 0.2f;
        [SerializeField] float freeTimeout = 1.25f;

        [Header("On-car rest pose (car local) — emergency only")]
        [SerializeField] Vector3 restLocalPosition = new Vector3(0.25f, 0.85f, 0.55f);
        [SerializeField] Vector3 restLocalEuler = new Vector3(75f, 0f, 0f);
        [SerializeField] bool captureRestOnAwake = true;

        Rigidbody rb;
        Rigidbody carRb;
        bool restCaptured;
        bool parked;
        float releasedAt = -999f;
        float grabStartedAt = -999f;

        Vector3 followLocalPos;
        Quaternion followLocalRot = Quaternion.identity;
        Quaternion restLocalRot = Quaternion.identity;

        Collider[] propColliders;
        bool[] colliderWasTrigger;

        void Awake()
        {
            if (grab == null)
                grab = GetComponent<HandGrabbable>();
            rb = GetComponent<Rigidbody>();
            CacheColliders();

            ResolveCar();
            restLocalRot = Quaternion.Euler(restLocalEuler);
            if (captureRestOnAwake)
                CaptureOnCarRest();
            followLocalPos = restLocalPosition;
            followLocalRot = restLocalRot;
        }

        void Start()
        {
            ResolveCar();
            if (captureRestOnAwake && !restCaptured)
                CaptureOnCarRest();
            followLocalPos = restLocalPosition;
            followLocalRot = restLocalRot;

            if (grab == null || !grab.IsHeld)
                ReseatOnCar();
        }

        void CacheColliders()
        {
            propColliders = GetComponentsInChildren<Collider>(true);
            colliderWasTrigger = new bool[propColliders.Length];
            for (int i = 0; i < propColliders.Length; i++)
            {
                if (propColliders[i] != null)
                    colliderWasTrigger[i] = propColliders[i].isTrigger;
            }
        }

        void ResolveCar()
        {
            if (car == null)
            {
                var tire = GetComponentInParent<TireFrictionCar>()
                           ?? FindAnyObjectByType<TireFrictionCar>(FindObjectsInactive.Include);
                if (tire != null)
                    car = tire.transform;
                else if (transform.parent != null && transform.parent.name == "Car")
                    car = transform.parent;
                else
                {
                    var go = GameObject.Find("Car");
                    if (go != null)
                        car = go.transform;
                }
            }
            if (car != null && carRb == null)
                carRb = car.GetComponent<Rigidbody>();
        }

        public void CaptureOnCarRest()
        {
            ResolveCar();
            if (car == null)
                return;

            if (transform.parent == car)
            {
                restLocalPosition = transform.localPosition;
                restLocalRot = transform.localRotation;
            }
            else
            {
                restLocalPosition = car.InverseTransformPoint(transform.position);
                restLocalRot = Quaternion.Inverse(car.rotation) * transform.rotation;
            }
            restLocalEuler = restLocalRot.eulerAngles;
            restCaptured = true;
            followLocalPos = restLocalPosition;
            followLocalRot = restLocalRot;
        }

        public void GetSeatWorldPose(out Vector3 worldPos, out Quaternion worldRot)
        {
            worldPos = transform.position;
            worldRot = transform.rotation;
        }

        /// <summary>Unparent at the visual pose and restore a Rigidbody for hand drive / throw.</summary>
        public Rigidbody EnsurePhysicsBody()
        {
            parked = false;
            grabStartedAt = Time.time;
            releasedAt = -999f;

            Vector3 worldPos = transform.position;
            Quaternion worldRot = transform.rotation;
            if (transform.parent != null)
                transform.SetParent(null, true);
            transform.SetPositionAndRotation(worldPos, worldRot);

            RestoreColliderTriggers();

            rb = GetComponent<Rigidbody>();
            if (rb == null)
                rb = gameObject.AddComponent<Rigidbody>();

            rb.isKinematic = true;
            rb.detectCollisions = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.position = worldPos;
            rb.rotation = worldRot;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            return rb;
        }

        void FixedUpdate()
        {
            if (grab != null && grab.IsHeld)
            {
                parked = false;
                releasedAt = -999f;
                return;
            }

            ResolveCar();
            if (car == null)
                return;

            // Parked furniture: only lock local seat. No Rigidbody → no slide-back.
            if (parked)
            {
                if (transform.parent != car)
                    AttachSeat(followLocalPos, followLocalRot);
                else
                {
                    transform.localPosition = followLocalPos;
                    transform.localRotation = followLocalRot;
                }
                return;
            }

            rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                // Free without RB should not happen — park where we are / rest.
                ParkWhereSettled();
                return;
            }

            if (releasedAt < 0f)
                releasedAt = Time.time;
            bool grace = Time.time - releasedAt < releaseGrace;
            bool grabImmunity = Time.time - grabStartedAt < 0.45f;
            float freeFor = Time.time - releasedAt;

            Vector3 carPos = car.position;
            Vector3 pos = rb.position;
            Vector3 up = car.up;
            float planar = Vector3.ProjectOnPlane(pos - carPos, up).magnitude;
            float below = Vector3.Dot(carPos - pos, up);
            Vector3 local = car.InverseTransformPoint(pos);
            Bounds cabin = new Bounds(cabinCenter, cabinSize);

            bool far = planar > maxDistance || below > belowCarY || pos.y < carPos.y - belowCarY;
            if (far && !grabImmunity)
            {
                ReseatOnCar();
                return;
            }

            if (grace || grabImmunity)
                return;

            if (!cabin.Contains(local))
            {
                if (planar < maxDistance * 0.85f && below < belowCarY)
                    ParkWhereSettled();
                else
                    ReseatOnCar();
                return;
            }

            Vector3 pointVel = carRb != null ? carRb.GetPointVelocity(pos) : Vector3.zero;
            float relSpeed = (rb.linearVelocity - pointVel).magnitude;
            bool settled = relSpeed <= settleSpeed && rb.angularVelocity.magnitude <= settleAngularSpeed;
            if (settled || freeFor >= freeTimeout)
                ParkWhereSettled();
        }

        void AttachSeat(Vector3 localPos, Quaternion localRot)
        {
            ResolveCar();
            if (car == null)
                return;

            followLocalPos = localPos;
            followLocalRot = localRot;

            // 1) Triggers first so Destroy(RB) cannot merge solid colliders into the car.
            MakeCollidersTriggersForPark();

            // 2) Drop the independent body — hierarchy alone keeps the seat glued.
            rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                Destroy(rb);
                rb = null;
            }

            // 3) Pin as a normal child at the seat local pose.
            transform.SetParent(car, false);
            transform.localPosition = localPos;
            transform.localRotation = localRot;

            parked = true;
            releasedAt = -999f;
        }

        void MakeCollidersTriggersForPark()
        {
            if (propColliders == null || propColliders.Length == 0)
                CacheColliders();

            for (int i = 0; i < propColliders.Length; i++)
            {
                Collider c = propColliders[i];
                if (c == null)
                    continue;
                c.isTrigger = true;
            }
        }

        void RestoreColliderTriggers()
        {
            if (propColliders == null || propColliders.Length == 0)
                CacheColliders();

            for (int i = 0; i < propColliders.Length; i++)
            {
                Collider c = propColliders[i];
                if (c == null)
                    continue;
                bool wasTrigger = colliderWasTrigger != null && i < colliderWasTrigger.Length && colliderWasTrigger[i];
                c.isTrigger = wasTrigger;
            }
        }

        public void ParkWhereSettled()
        {
            if (car == null)
                return;

            Vector3 worldPos = transform.position;
            Quaternion worldRot = transform.rotation;
            rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                worldPos = rb.position;
                worldRot = rb.rotation;
            }

            Vector3 localPos = car.InverseTransformPoint(worldPos);
            Quaternion localRot = Quaternion.Inverse(car.rotation) * worldRot;
            AttachSeat(localPos, localRot);
        }

        public void ReseatOnCar()
        {
            if (car == null)
                return;

            if (!restCaptured)
                CaptureOnCarRest();

            AttachSeat(restLocalPosition, restLocalRot);
        }

        public void Reseat() => ReseatOnCar();

        public void PrepareForGrab() => EnsurePhysicsBody();

        public void NotifyReleased()
        {
            parked = false;
            releasedAt = Time.time;
            rb = GetComponent<Rigidbody>();
            RestoreColliderTriggers();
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
