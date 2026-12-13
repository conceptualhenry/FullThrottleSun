using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Cabin kit on its own kinematic Rigidbody so contacts never shove the drive body.
    /// Unparents and <see cref="Rigidbody.MovePosition"/>-follows the car each FixedUpdate —
    /// parenting alone teleports colliders and lets small props tunnel out while driving.
    /// </summary>
    [DisallowMultipleComponent]
    public class CarCabinCollisionAnchor : MonoBehaviour
    {
        public const string RootName = "CarCollisionBoxes";

        [SerializeField] Transform followTarget;
        [SerializeField] Vector3 localPosition;
        [SerializeField] Quaternion localRotation = Quaternion.identity;

        Rigidbody cabinRb;

        public Rigidbody CabinBody => cabinRb;
        public Transform FollowTarget => followTarget;

        void Awake() => Apply();

        public void Apply()
        {
            if (followTarget == null && transform.parent != null)
                followTarget = transform.parent;

            if (followTarget != null && transform.parent == followTarget)
            {
                localPosition = transform.localPosition;
                localRotation = transform.localRotation;
                // Only unparent at runtime — editor hierarchy stays under the car.
                if (Application.isPlaying)
                    transform.SetParent(null, true);
            }

            cabinRb = GetComponent<Rigidbody>();
            if (cabinRb == null)
                cabinRb = gameObject.AddComponent<Rigidbody>();

            cabinRb.isKinematic = true;
            cabinRb.useGravity = false;
            cabinRb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            cabinRb.interpolation = RigidbodyInterpolation.Interpolate;
            cabinRb.detectCollisions = true;

            SyncPose(immediate: true);
            IgnoreCabinVsChassis();
        }

        void FixedUpdate()
        {
            SyncPose(immediate: false);
        }

        void SyncPose(bool immediate)
        {
            if (followTarget == null || cabinRb == null)
                return;

            Vector3 worldPos = followTarget.TransformPoint(localPosition);
            Quaternion worldRot = followTarget.rotation * localRotation;
            if (immediate)
            {
                transform.SetPositionAndRotation(worldPos, worldRot);
                cabinRb.position = worldPos;
                cabinRb.rotation = worldRot;
            }
            else
            {
                cabinRb.MovePosition(worldPos);
                cabinRb.MoveRotation(worldRot);
            }
        }

        void IgnoreCabinVsChassis()
        {
            if (followTarget == null)
                return;

            Rigidbody driveRb = followTarget.GetComponent<Rigidbody>();
            var cabinCols = GetComponentsInChildren<Collider>(true);
            var carCols = followTarget.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < cabinCols.Length; i++)
            {
                Collider cabin = cabinCols[i];
                if (cabin == null)
                    continue;

                for (int j = 0; j < carCols.Length; j++)
                {
                    Collider other = carCols[j];
                    if (other == null || other == cabin)
                        continue;
                    if (other.transform == transform || other.transform.IsChildOf(transform))
                        continue;

                    Rigidbody owner = other.attachedRigidbody;
                    if (owner != null && owner != driveRb)
                        continue;

                    Physics.IgnoreCollision(cabin, other, true);
                }
            }
        }

        public static CarCabinCollisionAnchor EnsureOn(Transform car)
        {
            if (car == null)
                return null;

            // May already be unparented from a previous Play session in edit mode — search both.
            Transform root = car.Find(RootName);
            CarCabinCollisionAnchor anchor = null;
            if (root != null)
                anchor = root.GetComponent<CarCabinCollisionAnchor>();
            if (anchor == null)
            {
                var all = Object.FindObjectsByType<CarCabinCollisionAnchor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].followTarget == car)
                    {
                        anchor = all[i];
                        break;
                    }
                    if (all[i] != null && all[i].name == RootName && anchor == null)
                        anchor = all[i];
                }
            }

            if (anchor == null && root != null)
                anchor = root.gameObject.AddComponent<CarCabinCollisionAnchor>();
            if (anchor == null)
                return null;

            if (anchor.followTarget == null)
                anchor.followTarget = car;
            anchor.Apply();
            return anchor;
        }
    }
}
