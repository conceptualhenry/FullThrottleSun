using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Keeps the sun far on world +Z ("west") relative to the car.
    /// Translates with the car only — does not yaw/pitch/roll with it.
    /// Aims the directional light from the sun toward the car each frame.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class SunCarAnchor : MonoBehaviour
    {
        [SerializeField] Transform car;
        [SerializeField] Light directionalLight;

        [Tooltip("World-space offset from the car. Default keeps the sun far on +Z.")]
        [SerializeField] Vector3 worldOffset = new Vector3(0f, 247f, 923f);

        [Tooltip("Aim the light slightly above the car origin (driver eye height).")]
        [SerializeField] float aimHeight = 1.2f;

        void Awake()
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

            // Stay discoverable as Car/Sun_ for VLS, but drive world pose ourselves.
            if (car != null && transform.parent != car)
                transform.SetParent(car, true);
        }

        void LateUpdate()
        {
            if (car == null)
                return;

            Vector3 worldPos = car.position + worldOffset;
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

#if UNITY_EDITOR
        void OnValidate()
        {
            if (worldOffset.sqrMagnitude < 1f)
                worldOffset = new Vector3(0f, 247f, 923f);
        }
#endif
    }
}
