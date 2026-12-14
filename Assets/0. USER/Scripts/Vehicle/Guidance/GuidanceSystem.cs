using TMPro;
using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// Driver prompt + a 3D arrow next to a world target (phone, can, …).
    /// Call <see cref="Show"/> / <see cref="Hide"/>. One active cue at a time.
    /// </summary>
    [DefaultExecutionOrder(-5)]
    public class GuidanceSystem : MonoBehaviour
    {
        public static GuidanceSystem Instance { get; private set; }

        [SerializeField] TextMeshPro prompt;
        [SerializeField] Transform arrowRoot;
        [SerializeField] Transform arrowHead;
        [SerializeField] Transform view;
        [SerializeField] Vector3 promptViewLocal = new Vector3(0f, -0.14f, 0.62f);
        [SerializeField] Vector3 targetWorldOffset = new Vector3(0.12f, 0.16f, 0.03f);
        [SerializeField] float arrowStandoff = 0.04f;
        [SerializeField] float promptFontSize = 0.28f;
        [SerializeField] float bobMeters = 0.025f;
        [SerializeField] float bobSpeed = 3.2f;
        [SerializeField] Color arrowColor = new Color(1f, 0.85f, 0.15f, 1f);

        Transform target;
        bool visible;
        string currentText;

        public bool IsShowing => visible;
        public string CurrentText => currentText;

        void Awake()
        {
            Instance = this;
            EnsureBuilt();
            SetVisible(false);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static GuidanceSystem Ensure()
        {
            if (Instance != null)
                return Instance;
            var existing = FindAnyObjectByType<GuidanceSystem>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("GuidanceSystem");
            return go.AddComponent<GuidanceSystem>();
        }

        public static void Show(string text, Transform worldTarget, Vector3? worldOffset = null)
        {
            var sys = Ensure();
            sys.ShowInternal(text, worldTarget, worldOffset);
        }

        public static void Hide()
        {
            if (Instance != null)
                Instance.HideInternal();
        }

        void ShowInternal(string text, Transform worldTarget, Vector3? worldOffset)
        {
            EnsureBuilt();
            currentText = text ?? "";
            target = worldTarget;
            if (worldOffset.HasValue)
                targetWorldOffset = worldOffset.Value;
            if (prompt != null)
                prompt.text = currentText;
            SetVisible(true);
        }

        void HideInternal()
        {
            target = null;
            currentText = null;
            SetVisible(false);
        }

        void LateUpdate()
        {
            if (!visible)
                return;

            ResolveView();
            UpdatePromptPose();
            UpdateArrowPose();
        }

        void UpdatePromptPose()
        {
            if (prompt == null)
                return;
            if (view != null)
            {
                prompt.transform.position = view.TransformPoint(promptViewLocal);
                prompt.transform.rotation = Quaternion.LookRotation(prompt.transform.position - view.position, view.up);
            }
            else
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    prompt.transform.position = cam.transform.TransformPoint(promptViewLocal);
                    prompt.transform.rotation = Quaternion.LookRotation(
                        prompt.transform.position - cam.transform.position, cam.transform.up);
                }
            }
        }

        void UpdateArrowPose()
        {
            if (arrowRoot == null || target == null)
            {
                if (arrowRoot != null)
                    arrowRoot.gameObject.SetActive(false);
                return;
            }

            arrowRoot.gameObject.SetActive(true);
            Vector3 aim = target.position;
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobMeters;
            Vector3 hover = aim + target.TransformVector(targetWorldOffset) + Vector3.up * bob;
            Vector3 dir = (aim - hover);
            if (dir.sqrMagnitude < 1e-6f)
                dir = Vector3.down;
            dir.Normalize();
            hover -= dir * arrowStandoff;
            arrowRoot.position = hover;
            arrowRoot.rotation = Quaternion.LookRotation(dir, Vector3.up);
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

        void EnsureBuilt()
        {
            ResolveView();
            if (prompt == null || prompt.fontSize < 0.15f)
            {
                if (prompt != null)
                    Destroy(prompt.gameObject);
                prompt = BuildPrompt();
            }
            if (arrowRoot == null)
                BuildArrow();
        }

        TextMeshPro BuildPrompt()
        {
            var go = new GameObject("Prompt");
            go.transform.SetParent(transform, false);
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = "";
            tmp.fontSize = promptFontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(1.8f, 0.5f);
            tmp.sortingOrder = 30000;
            ApplyOverlayMaterial(tmp);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.allowOcclusionWhenDynamic = false;
            }
            return tmp;
        }

        static void ApplyOverlayMaterial(TextMeshPro tmp)
        {
            var overlayShader = Shader.Find("TextMeshPro/Distance Field Overlay");
            if (overlayShader == null)
                overlayShader = Shader.Find("TextMeshPro/Mobile/Distance Field Overlay");
            if (overlayShader == null || tmp.font == null)
                return;

            Material src = tmp.font.material;
            var overlay = new Material(src);
            overlay.shader = overlayShader;
            overlay.renderQueue = 4000;
            tmp.fontMaterial = overlay;
        }

        void BuildArrow()
        {
            var mat = new Material(Shader.Find("Sprites/Default"));
            if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                mat = new Material(Shader.Find("Unlit/Color"));
            mat.color = arrowColor;

            arrowRoot = new GameObject("Arrow").transform;
            arrowRoot.SetParent(transform, false);

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "Shaft";
            shaft.transform.SetParent(arrowRoot, false);
            shaft.transform.localPosition = new Vector3(0f, 0f, -0.07f);
            shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shaft.transform.localScale = new Vector3(0.018f, 0.07f, 0.018f);
            StripCollider(shaft);
            ApplyMat(shaft, mat);

            var headGo = new GameObject("Head", typeof(MeshFilter), typeof(MeshRenderer));
            headGo.transform.SetParent(arrowRoot, false);
            headGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            headGo.transform.localRotation = Quaternion.identity;
            headGo.transform.localScale = Vector3.one;
            headGo.GetComponent<MeshFilter>().sharedMesh = BuildConeMesh();
            ApplyMat(headGo, mat);
            arrowHead = headGo.transform;
        }

        static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
        }

        static void ApplyMat(GameObject go, Material mat)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        static Mesh BuildConeMesh()
        {
            const int sides = 12;
            const float radius = 0.045f;
            const float length = 0.09f;
            var mesh = new Mesh { name = "GuidanceCone" };
            var verts = new Vector3[sides + 2];
            verts[0] = new Vector3(0f, 0f, length);
            verts[1] = Vector3.zero;
            for (int i = 0; i < sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                verts[i + 2] = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
            }

            var tris = new int[sides * 6];
            int t = 0;
            for (int i = 0; i < sides; i++)
            {
                int a = i + 2;
                int b = (i + 1) % sides + 2;
                tris[t++] = 0; tris[t++] = b; tris[t++] = a;
                tris[t++] = 1; tris[t++] = a; tris[t++] = b;
            }

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        void SetVisible(bool on)
        {
            visible = on;
            // Empty copy = arrow only (dash canvas carries the words).
            bool showPrompt = on && !string.IsNullOrWhiteSpace(currentText);
            if (prompt != null)
                prompt.gameObject.SetActive(showPrompt);
            if (arrowRoot != null)
                arrowRoot.gameObject.SetActive(on && target != null);
        }
    }
}
