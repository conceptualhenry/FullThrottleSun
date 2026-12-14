using UnityEngine;
using UnityEngine.UI;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Pins the Dorisline HUD (<c>EventSystem/Canvas</c>) to the VR / driver camera:
    /// very close and slightly low so cabin meshes don't cover it.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class VrHudCanvas : MonoBehaviour
    {
        [SerializeField] Canvas hud;
        [SerializeField] Transform view;
        [Tooltip("Local to the camera. Z is distance (metres); negative Y = lower in view.")]
        [SerializeField] Vector3 viewLocalPosition = new Vector3(0f, -0.18f, 0.38f);
        [SerializeField] Vector2 panelSizeMeters = new Vector2(0.55f, 0.32f);
        [SerializeField] int sortingOrder = 5000;

        RectTransform root;
        bool bound;

        void Awake()
        {
            Resolve();
            Bind();
        }

        void LateUpdate()
        {
            if (!bound)
            {
                Resolve();
                Bind();
            }

            if (view == null)
                ResolveView();
            if (!bound || view == null || root == null)
                return;

            // Keep as a child of the camera so nothing in the cabin can sit between eye and HUD.
            if (root.parent != view)
                root.SetParent(view, false);

            root.localPosition = viewLocalPosition;
            root.localRotation = Quaternion.identity;
            ApplyScale();
        }

        void Resolve()
        {
            if (hud == null)
            {
                var es = GameObject.Find("EventSystem");
                if (es != null)
                {
                    var t = es.transform.Find("Canvas");
                    if (t != null)
                        hud = t.GetComponent<Canvas>();
                }
            }

            if (hud == null)
            {
                var all = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == "Canvas"
                        && all[i].transform.Find("EndScreen") != null)
                    {
                        hud = all[i];
                        break;
                    }
                }
            }

            ResolveView();
        }

        void ResolveView()
        {
            if (view != null)
                return;
            var follow = FindAnyObjectByType<CarFollowCamera>();
            if (follow != null)
                view = follow.transform;
            else if (Camera.main != null)
                view = Camera.main.transform;
        }

        void Bind()
        {
            if (bound || hud == null || view == null)
                return;

            root = hud.transform as RectTransform;
            if (root == null)
                root = hud.gameObject.AddComponent<RectTransform>();

            var cam = view.GetComponent<Camera>();
            hud.renderMode = RenderMode.WorldSpace;
            hud.worldCamera = cam;
            hud.overrideSorting = true;
            hud.sortingOrder = sortingOrder;
            if (cam != null && cam.nearClipPlane > 0.04f)
                cam.nearClipPlane = 0.04f;

            root.SetParent(view, false);
            root.localPosition = viewLocalPosition;
            root.localRotation = Quaternion.identity;
            root.sizeDelta = new Vector2(800f, 450f);
            ApplyScale();

            var scaler = hud.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1f;
                scaler.referencePixelsPerUnit = 100f;
            }

            // Push UI draw after opaque cabin so it wins depth when nearly coplanar.
            var graphics = hud.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i] != null)
                    graphics[i].raycastTarget = graphics[i].raycastTarget;
            }

            bound = true;
        }

        void ApplyScale()
        {
            if (root == null)
                return;
            float sx = panelSizeMeters.x / 800f;
            float sy = panelSizeMeters.y / 450f;
            root.localScale = new Vector3(sx, sy, sx);
        }
    }
}
