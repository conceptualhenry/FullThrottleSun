using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Keeps the sun disc far ahead of the car (no pitch/roll with the body).
    /// Aims the directional light from the sun toward the car each frame.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class SunCarAnchor : MonoBehaviour
    {
        [SerializeField] Transform car;
        [SerializeField] Light directionalLight;

        [Tooltip("Offset from the car. X=right, Y=up, Z=forward (flat yaw).")]
        [SerializeField] Vector3 worldOffset = new Vector3(0f, 247f, 923f);

        [Tooltip("If on, offset uses fixed world axes (+Z) instead of car forward.")]
        [SerializeField] bool lockWorldAxes;

        [Tooltip("Aim the light slightly above the car origin (driver eye height).")]
        [SerializeField] float aimHeight = 1.2f;

        void Awake()
        {
            ResolveRefs();

            // Stay discoverable as Car/Sun_ for VLS, but drive world pose ourselves.
            if (car != null && transform.parent != car)
                transform.SetParent(car, true);
        }

        void ResolveRefs()
        {
            if (car == null)
            {
                var parent = transform.parent;
                if (parent != null && parent.name == "Car")
                    car = parent;
                else
                {
                    var go = GameObject.Find("Car");
                    if (go != null)
                        car = go.transform;
                }
            }

            if (directionalLight == null)
            {
                if (RenderSettings.sun != null && RenderSettings.sun.type == LightType.Directional)
                    directionalLight = RenderSettings.sun;
                else
                {
                    var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                    for (int i = 0; i < lights.Length; i++)
                    {
                        if (lights[i] != null && lights[i].type == LightType.Directional)
                        {
                            directionalLight = lights[i];
                            break;
                        }
                    }
                }
            }
        }

        void LateUpdate()
        {
            if (car == null)
                ResolveRefs();
            if (car == null)
                return;

            Vector3 worldPos = car.position + ResolveOffset();
            transform.position = worldPos;
            transform.rotation = Quaternion.identity;

            if (directionalLight != null)
            {
                Vector3 aim = car.position + Vector3.up * aimHeight;
                Vector3 toCar = aim - worldPos;
                if (toCar.sqrMagnitude > 1e-6f)
                    directionalLight.transform.rotation = Quaternion.LookRotation(toCar.normalized);
            }
        }

        Vector3 ResolveOffset()
        {
            if (lockWorldAxes)
                return worldOffset;

            // Flat yaw only: sun stays ahead when the car turns, without banking with pitch/roll.
            Vector3 forward = car.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f)
                forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            return right * worldOffset.x + Vector3.up * worldOffset.y + forward * worldOffset.z;
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (worldOffset.sqrMagnitude < 1f)
                worldOffset = new Vector3(0f, 247f, 923f);
        }
#endif
    }
}
