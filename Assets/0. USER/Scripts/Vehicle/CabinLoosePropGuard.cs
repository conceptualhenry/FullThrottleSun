using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Keeps free grabbable props from vanishing when they tunnel out of the cabin
    /// while the car is moving. If too far from the car / below it, snap back to a
    /// rest pose on the dash and go kinematic until grabbed again.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HandGrabbable))]
    public class CabinLoosePropGuard : MonoBehaviour
    {
        [SerializeField] HandGrabbable grab;
        [SerializeField] Transform car;
        [SerializeField] float maxDistance = 4f;
        [SerializeField] float belowCarY = 1.2f;
        [SerializeField] Vector3 restLocalPosition = new Vector3(0.25f, 0.85f, 0.55f);
        [SerializeField] Vector3 restLocalEuler = new Vector3(75f, 0f, 0f);
        [SerializeField] bool captureRestOnAwake = true;

        Rigidbody rb;
        bool restCaptured;

        void Awake()
        {
            if (grab == null)
                grab = GetComponent<HandGrabbable>();
            rb = GetComponent<Rigidbody>();

            if (car == null)
            {
                var tire = GetComponentInParent<TireFrictionCar>();
                if (tire != null)
                    car = tire.transform;
                else if (transform.parent != null)
                    car = transform.parent;
            }

            if (captureRestOnAwake && car != null && transform.parent == car)
            {
                restLocalPosition = transform.localPosition;
                restLocalEuler = transform.localEulerAngles;
                restCaptured = true;
            }
        }

        void FixedUpdate()
        {
            if (grab != null && grab.IsHeld)
                return;
            if (car == null || rb == null)
                return;
            // Still parked on the car — fine.
            if (transform.parent == car)
                return;

            Vector3 carPos = car.position;
            Vector3 pos = transform.position;
            float planar = Vector3.ProjectOnPlane(pos - carPos, car.up).magnitude;
            float below = Vector3.Dot(carPos - pos, car.up);

            bool lost = planar > maxDistance || below > belowCarY || pos.y < carPos.y - belowCarY;
            if (!lost)
                return;

            Reseat();
        }

        public void Reseat()
        {
            if (car == null)
                return;

            if (!restCaptured)
            {
                restLocalPosition = new Vector3(0.25f, 0.85f, 0.55f);
                restLocalEuler = new Vector3(75f, 0f, 0f);
            }

            transform.SetParent(car, false);
            transform.localPosition = restLocalPosition;
            transform.localRotation = Quaternion.Euler(restLocalEuler);

            if (rb != null)
            {
                rb.isKinematic = true;
                rb.detectCollisions = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            Debug.Log("[CabinLoosePropGuard] Reseated " + name + " on car (was lost).", this);
        }
    }
}
