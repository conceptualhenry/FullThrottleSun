using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Puts <c>CarCollisionBoxes</c> on its own kinematic Rigidbody so cabin contacts
    /// never shove <see cref="TireFrictionCar"/>'s body. Pose still follows the Car parent.
    /// Ignores cabin vs chassis so the kit cannot self-collide and bury the car.
    /// </summary>
    [DisallowMultipleComponent]
    public class CarCabinCollisionAnchor : MonoBehaviour
    {
        public const string RootName = "CarCollisionBoxes";

        Rigidbody cabinRb;

        public Rigidbody CabinBody => cabinRb;

        void Awake() => Apply();

        void OnValidate()
        {
            if (!Application.isPlaying)
                Apply();
        }

        public void Apply()
        {
            cabinRb = GetComponent<Rigidbody>();
            if (cabinRb == null)
                cabinRb = gameObject.AddComponent<Rigidbody>();

            cabinRb.isKinematic = true;
            cabinRb.useGravity = false;
            cabinRb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            cabinRb.interpolation = RigidbodyInterpolation.None;
            cabinRb.detectCollisions = true;

            IgnoreCabinVsChassis();
        }

        /// <summary>
        /// Cabin used to be compound colliders on the drive RB (no self-hit).
        /// Splitting it off without this ignore makes PhysX shove the car into the ground.
        /// Free props (phone / can / cube) keep colliding with the cabin.
        /// </summary>
        void IgnoreCabinVsChassis()
        {
            Transform car = transform.parent;
            if (car == null)
                return;

            Rigidbody driveRb = car.GetComponent<Rigidbody>();
            var cabinCols = GetComponentsInChildren<Collider>(true);
            var carCols = car.GetComponentsInChildren<Collider>(true);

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
                    // Chassis only: drive RB compound (or null under the car before a child RB exists).
                    if (owner != null && owner != driveRb)
                        continue;

                    Physics.IgnoreCollision(cabin, other, true);
                }
            }
        }

        /// <summary>Ensure Car/CarCollisionBoxes is a kinematic cabin body (runtime + editor repair).</summary>
        public static CarCabinCollisionAnchor EnsureOn(Transform car)
        {
            if (car == null)
                return null;

            Transform root = car.Find(RootName);
            if (root == null)
                return null;

            var anchor = root.GetComponent<CarCabinCollisionAnchor>();
            if (anchor == null)
                anchor = root.gameObject.AddComponent<CarCabinCollisionAnchor>();
            anchor.Apply();
            return anchor;
        }
    }
}
