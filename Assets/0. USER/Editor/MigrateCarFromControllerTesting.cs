#if UNITY_EDITOR
using FullThrottleSun.Vehicle;
using FullThrottleSun.Vehicle.Phone;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// One-shot merge: ControllerTesting car kit pieces into _FinalWinterBuild,
/// per the agreed keep/replace list.
/// </summary>
public static class MigrateCarFromControllerTesting
{
    const string CtPath = "Assets/Scenes/ControllerTesting.unity";
    const string FwPath = "Assets/Scenes/_FinalWinterBuild.unity";
    const string TempFolder = "Assets/0. USER/Prefabs/_MigrateTemp";

    [MenuItem("Tools/Migrate/CT Car Kit Into FinalWinter")]
    public static void Run()
    {
        if (!EditorUtility.DisplayDialog(
                "Migrate CT → FinalWinter",
                "This will modify _FinalWinterBuild:\n" +
                "• Replace/add Phone (full VR suite)\n" +
                "• Replace CarCollisionBoxes from CT\n" +
                "• GearLabel → TMP (CT style)\n" +
                "• Sun_ + SunCarAnchor from CT\n" +
                "• ShiftLever refs/startGear from CT\n" +
                "• Wire EventManager.phone\n" +
                "• Keep FW Radio, CarUIManager, world\n\nContinue?",
                "Migrate",
                "Cancel"))
            return;
        RunInternal(showUi: true);
    }

    /// <summary>Same migrate without the confirm dialog (for MCP / automation).</summary>
    public static void RunSilent()
    {
        RunInternal(showUi: false);
    }

    static void RunInternal(bool showUi)
    {
        if (!AssetDatabase.IsValidFolder("Assets/0. USER/Prefabs"))
            AssetDatabase.CreateFolder("Assets/0. USER", "Prefabs");
        if (!AssetDatabase.IsValidFolder(TempFolder))
            AssetDatabase.CreateFolder("Assets/0. USER/Prefabs", "_MigrateTemp");

        string phonePrefab = TempFolder + "/Phone_FromCT.prefab";
        string boxesPrefab = TempFolder + "/CarCollisionBoxes_FromCT.prefab";
        string sunPrefabPath = "Assets/0. USER/Prefabs/Sun_.prefab";

        var ct = EditorSceneManager.OpenScene(CtPath, OpenSceneMode.Single);
        var ctCar = GameObject.Find("Car");
        if (ctCar == null)
        {
            Debug.LogError("[Migrate] Car not found in ControllerTesting.");
            if (showUi)
                EditorUtility.DisplayDialog("Migrate", "Car not found in ControllerTesting.", "OK");
            return;
        }

        var ctPhone = ctCar.transform.Find("Phone");
        var ctBoxes = ctCar.transform.Find("CarCollisionBoxes");
        var ctShift = ctCar.transform.Find("Shift_Lever");
        var ctDash = ctCar.transform.Find("DashboardGauges");
        var ctSun = ctCar.transform.Find("Sun_");

        ShiftLeverSnapshot shiftSnap = CaptureShift(ctShift);
        GearLabelSnapshot gearSnap = CaptureGear(ctDash);
        SunSnapshot sunSnap = CaptureSun(ctSun);

        if (ctPhone != null)
            PrefabUtility.SaveAsPrefabAsset(ctPhone.gameObject, phonePrefab);
        else
            Debug.LogWarning("[Migrate] No Phone under CT Car.");

        if (ctBoxes != null)
            PrefabUtility.SaveAsPrefabAsset(ctBoxes.gameObject, boxesPrefab);
        else
            Debug.LogWarning("[Migrate] No CarCollisionBoxes under CT Car.");

        EditorSceneManager.SaveScene(ct);

        var fw = EditorSceneManager.OpenScene(FwPath, OpenSceneMode.Single);
        var fwCar = GameObject.Find("Car");
        if (fwCar == null)
        {
            Debug.LogError("[Migrate] Car not found in FinalWinter.");
            if (showUi)
                EditorUtility.DisplayDialog("Migrate", "Car not found in FinalWinter.", "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(fwCar, "Migrate CT car kit");

        if (ctPhone != null)
            ReplaceChildFromPrefab(fwCar.transform, "Phone", phonePrefab);
        if (ctBoxes != null)
            ReplaceChildFromPrefab(fwCar.transform, "CarCollisionBoxes", boxesPrefab);

        RewirePhone(fwCar);
        ApplyGearLabel(fwCar.transform.Find("DashboardGauges"), gearSnap);
        ApplySun(fwCar.transform, sunPrefabPath, sunSnap);
        ApplyShift(fwCar, fwCar.transform.Find("Shift_Lever"), shiftSnap);
        WireEventManagerPhone();

        EditorSceneManager.MarkSceneDirty(fw);
        EditorSceneManager.SaveScene(fw);
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = fwCar;
        Debug.Log("[Migrate] FinalWinter car updated from CT kit. Phone/Collision/Gear/Sun/ShiftLever applied; EventManager.phone wired; Radio/CarUI/world kept.");
        if (showUi)
            EditorUtility.DisplayDialog("Migrate", "Done. Saved _FinalWinterBuild.", "OK");
    }

    struct ShiftLeverSnapshot
    {
        public TireFrictionCar.AutoGear startGear;
        public float touchRadius;
        public float handStepMeters;
        public float stickThreshold;
        public float tiltDegrees;
        public float poseLerp;
    }

    struct GearLabelSnapshot
    {
        public Vector3 localPos;
        public float fontSize;
        public Vector2 sizeDelta;
        public Color color;
        public string text;
        public bool hasPlate;
        public Vector3 plateLocalPos;
        public Vector3 plateLocalScale;
        public Quaternion plateLocalRot;
    }

    struct SunSnapshot
    {
        public Vector3 worldOffset;
        public float aimHeight;
        public Vector3 localPos;
        public Vector3 localScale;
    }

    static ShiftLeverSnapshot CaptureShift(Transform shiftTf)
    {
        var snap = new ShiftLeverSnapshot
        {
            startGear = TireFrictionCar.AutoGear.Neutral,
            touchRadius = 0.12f,
            handStepMeters = 0.045f,
            stickThreshold = 0.65f,
            tiltDegrees = 18f,
            poseLerp = 14f
        };
        if (shiftTf == null)
            return snap;
        var lever = shiftTf.GetComponent<ShiftLever>();
        if (lever == null)
            return snap;
        var so = new SerializedObject(lever);
        snap.startGear = (TireFrictionCar.AutoGear)so.FindProperty("startGear").intValue;
        if (so.FindProperty("touchRadius") != null)
            snap.touchRadius = so.FindProperty("touchRadius").floatValue;
        if (so.FindProperty("handStepMeters") != null)
            snap.handStepMeters = so.FindProperty("handStepMeters").floatValue;
        if (so.FindProperty("stickThreshold") != null)
            snap.stickThreshold = so.FindProperty("stickThreshold").floatValue;
        if (so.FindProperty("tiltDegrees") != null)
            snap.tiltDegrees = so.FindProperty("tiltDegrees").floatValue;
        if (so.FindProperty("poseLerp") != null)
            snap.poseLerp = so.FindProperty("poseLerp").floatValue;
        return snap;
    }

    static GearLabelSnapshot CaptureGear(Transform dash)
    {
        var snap = new GearLabelSnapshot
        {
            localPos = new Vector3(0.2f, 0f, -0.01f),
            fontSize = 0.14f,
            sizeDelta = new Vector2(0.18f, 0.18f),
            color = new Color(0.95f, 0.9f, 0.35f),
            text = "N",
            hasPlate = true,
            plateLocalPos = new Vector3(0f, 0f, 0.004f),
            plateLocalScale = new Vector3(0.055f, 0.003f, 0.055f),
            plateLocalRot = Quaternion.Euler(90f, 0f, 0f)
        };
        if (dash == null)
            return snap;
        var gear = dash.Find("GearLabel");
        if (gear == null)
            return snap;
        snap.localPos = gear.localPosition;
        var tmp = gear.GetComponent<TextMeshPro>();
        if (tmp != null)
        {
            snap.fontSize = tmp.fontSize;
            snap.sizeDelta = tmp.rectTransform.sizeDelta;
            snap.color = tmp.color;
            snap.text = tmp.text;
        }
        var plate = gear.Find("Plate");
        if (plate != null)
        {
            snap.hasPlate = true;
            snap.plateLocalPos = plate.localPosition;
            snap.plateLocalScale = plate.localScale;
            snap.plateLocalRot = plate.localRotation;
        }
        return snap;
    }

    static SunSnapshot CaptureSun(Transform sun)
    {
        var snap = new SunSnapshot
        {
            worldOffset = new Vector3(0f, 247f, 923f),
            aimHeight = 1.2f,
            localPos = new Vector3(0f, 247f, 923f),
            localScale = Vector3.one * 40f
        };
        if (sun == null)
            return snap;
        snap.localPos = sun.localPosition;
        snap.localScale = sun.localScale;
        var anchor = sun.GetComponent<SunCarAnchor>();
        if (anchor != null)
        {
            var so = new SerializedObject(anchor);
            snap.worldOffset = so.FindProperty("worldOffset").vector3Value;
            snap.aimHeight = so.FindProperty("aimHeight").floatValue;
        }
        return snap;
    }

    static void ReplaceChildFromPrefab(Transform car, string childName, string prefabPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("[Migrate] Missing prefab: " + prefabPath);
            return;
        }

        var existing = car.Find(childName);
        int sibling = existing != null ? existing.GetSiblingIndex() : car.childCount;
        if (existing != null)
            Undo.DestroyObjectImmediate(existing.gameObject);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, car);
        instance.name = childName;
        instance.transform.SetSiblingIndex(Mathf.Clamp(sibling, 0, Mathf.Max(0, car.childCount - 1)));
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Undo.RegisterCreatedObjectUndo(instance, "Migrate " + childName);
    }

    static void ApplyGearLabel(Transform dash, GearLabelSnapshot snap)
    {
        if (dash == null)
            return;

        var dashComp = dash.GetComponent<DashboardGauges>();
        Transform gearTf = dash.Find("GearLabel");
        GameObject go = gearTf != null ? gearTf.gameObject : new GameObject("GearLabel");
        if (gearTf == null)
            go.transform.SetParent(dash, false);

        // Keep FinalWinter's existing GearLabel pose — only seed position when creating new.
        if (gearTf == null)
        {
            go.transform.localPosition = snap.localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
        }

        var legacy = go.GetComponent<TextMesh>();
        if (legacy != null)
            Object.DestroyImmediate(legacy);

        var dialMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/0. USER/Materials/Dashboard/Gauge_Dial.mat");
        var gearMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/0. USER/Materials/Dashboard/Gauge_GearLabel.mat");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        Transform plate = go.transform.Find("Plate");
        if (plate == null && snap.hasPlate)
        {
            var plateGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plateGo.name = "Plate";
            plateGo.transform.SetParent(go.transform, false);
            var col = plateGo.GetComponent<Collider>();
            if (col != null)
                Object.DestroyImmediate(col);
            plate = plateGo.transform;
        }
        if (plate != null && gearTf == null)
        {
            plate.localPosition = snap.plateLocalPos;
            plate.localRotation = snap.plateLocalRot;
            plate.localScale = snap.plateLocalScale;
            var mr = plate.GetComponent<MeshRenderer>();
            if (mr != null && dialMat != null)
                mr.sharedMaterial = dialMat;
        }

        var tmp = go.GetComponent<TextMeshPro>();
        if (tmp == null)
            tmp = go.AddComponent<TextMeshPro>();
        if (font != null)
            tmp.font = font;
        if (gearMat != null)
            tmp.fontSharedMaterial = gearMat;
        tmp.text = string.IsNullOrEmpty(snap.text) ? "N" : snap.text;
        tmp.fontSize = snap.fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = snap.color;
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.extraPadding = true;
        tmp.rectTransform.sizeDelta = snap.sizeDelta;
        tmp.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = 0;
        }

        if (dashComp != null)
        {
            var so = new SerializedObject(dashComp);
            var prop = so.FindProperty("gearLabel");
            if (prop != null && prop.type.Contains("TextMeshPro"))
            {
                prop.objectReferenceValue = tmp;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Object carRef = so.FindProperty("car") != null ? so.FindProperty("car").objectReferenceValue : null;
                Object speed = so.FindProperty("speedNeedle") != null ? so.FindProperty("speedNeedle").objectReferenceValue : null;
                Object rpm = so.FindProperty("rpmNeedle") != null ? so.FindProperty("rpmNeedle").objectReferenceValue : null;
                Object.DestroyImmediate(dashComp);
                dashComp = dash.gameObject.AddComponent<DashboardGauges>();
                so = new SerializedObject(dashComp);
                if (so.FindProperty("car") != null)
                    so.FindProperty("car").objectReferenceValue = carRef ?? dash.GetComponentInParent<TireFrictionCar>();
                if (so.FindProperty("speedNeedle") != null)
                    so.FindProperty("speedNeedle").objectReferenceValue = speed;
                if (so.FindProperty("rpmNeedle") != null)
                    so.FindProperty("rpmNeedle").objectReferenceValue = rpm;
                if (so.FindProperty("gearLabel") != null)
                    so.FindProperty("gearLabel").objectReferenceValue = tmp;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(dashComp);
        }

        EditorUtility.SetDirty(go);
    }

    static void ApplySun(Transform car, string sunPrefabPath, SunSnapshot snap)
    {
        Transform sun = car.Find("Sun_");
        if (sun == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(sunPrefabPath);
            if (prefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, car);
                inst.name = "Sun_";
                sun = inst.transform;
            }
            else
            {
                var go = new GameObject("Sun_");
                sun = go.transform;
                sun.SetParent(car, false);
            }
        }

        sun.localPosition = snap.localPos;
        sun.localScale = snap.localScale;

        var anchor = sun.GetComponent<SunCarAnchor>();
        if (anchor == null)
            anchor = sun.gameObject.AddComponent<SunCarAnchor>();

        var so = new SerializedObject(anchor);
        so.FindProperty("car").objectReferenceValue = car;
        Light dir = null;
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional)
            {
                dir = lights[i];
                break;
            }
        }
        if (dir != null)
            so.FindProperty("directionalLight").objectReferenceValue = dir;
        so.FindProperty("worldOffset").vector3Value = snap.worldOffset;
        so.FindProperty("aimHeight").floatValue = snap.aimHeight;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(anchor);
    }

    static void ApplyShift(GameObject car, Transform shiftTf, ShiftLeverSnapshot snap)
    {
        if (shiftTf == null)
            return;
        var lever = shiftTf.GetComponent<ShiftLever>();
        if (lever == null)
            lever = shiftTf.gameObject.AddComponent<ShiftLever>();

        var tire = car.GetComponent<TireFrictionCar>();
        var so = new SerializedObject(lever);
        if (so.FindProperty("car") != null)
            so.FindProperty("car").objectReferenceValue = tire;
        if (so.FindProperty("carRoot") != null)
            so.FindProperty("carRoot").objectReferenceValue = car.transform;
        if (so.FindProperty("startGear") != null)
            so.FindProperty("startGear").intValue = (int)snap.startGear;
        if (so.FindProperty("gear") != null)
            so.FindProperty("gear").intValue = (int)snap.startGear;
        if (so.FindProperty("touchRadius") != null)
            so.FindProperty("touchRadius").floatValue = snap.touchRadius;
        if (so.FindProperty("handStepMeters") != null)
            so.FindProperty("handStepMeters").floatValue = snap.handStepMeters;
        if (so.FindProperty("stickThreshold") != null)
            so.FindProperty("stickThreshold").floatValue = snap.stickThreshold;
        if (so.FindProperty("tiltDegrees") != null)
            so.FindProperty("tiltDegrees").floatValue = snap.tiltDegrees;
        if (so.FindProperty("poseLerp") != null)
            so.FindProperty("poseLerp").floatValue = snap.poseLerp;

        var wheel = car.GetComponent<SteeringWheelGrab>();
        if (so.FindProperty("wheelGrab") != null && wheel != null)
            so.FindProperty("wheelGrab").objectReferenceValue = wheel;

        var cam = Object.FindFirstObjectByType<CarFollowCamera>();
        if (so.FindProperty("viewCamera") != null && cam != null)
            so.FindProperty("viewCamera").objectReferenceValue = cam;

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(lever);

        if (tire != null)
            tire.SetGear(snap.startGear);
    }

    static void RewirePhone(GameObject car)
    {
        var phoneTf = car.transform.Find("Phone");
        if (phoneTf == null)
            return;

        var tire = car.GetComponent<TireFrictionCar>();
        var wheel = car.GetComponent<SteeringWheelGrab>();
        var shifter = car.transform.Find("Shift_Lever") != null
            ? car.transform.Find("Shift_Lever").GetComponent<ShiftLever>()
            : null;
        var lights = car.GetComponent<CarLights>();
        var em = Object.FindFirstObjectByType<EventManager>();

        var director = phoneTf.GetComponent<PhoneTutorialDirector>();
        if (director != null)
        {
            var so = new SerializedObject(director);
            if (so.FindProperty("car") != null)
                so.FindProperty("car").objectReferenceValue = tire;
            if (so.FindProperty("wheel") != null)
                so.FindProperty("wheel").objectReferenceValue = wheel;
            if (so.FindProperty("shifter") != null)
                so.FindProperty("shifter").objectReferenceValue = shifter;
            if (so.FindProperty("lights") != null)
                so.FindProperty("lights").objectReferenceValue = lights;
            if (so.FindProperty("eventManager") != null)
                so.FindProperty("eventManager").objectReferenceValue = em;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(director);
        }

        var os = phoneTf.GetComponent<PhoneOS>();
        var grab = phoneTf.GetComponent<HandGrabbable>();
        var interact = phoneTf.GetComponent<PhoneHandInteract>();
        var ringer = phoneTf.GetComponent<PhoneAttentionRinger>();
        if (os != null)
        {
            var so = new SerializedObject(os);
            if (so.FindProperty("grab") != null && grab != null)
                so.FindProperty("grab").objectReferenceValue = grab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(os);
        }
        if (interact != null)
        {
            var so = new SerializedObject(interact);
            if (so.FindProperty("os") != null)
                so.FindProperty("os").objectReferenceValue = os;
            if (so.FindProperty("grab") != null)
                so.FindProperty("grab").objectReferenceValue = grab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(interact);
        }
        if (ringer != null)
        {
            var so = new SerializedObject(ringer);
            if (so.FindProperty("os") != null)
                so.FindProperty("os").objectReferenceValue = os;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ringer);
        }
    }

    static void WireEventManagerPhone()
    {
        var phoneOs = Object.FindFirstObjectByType<PhoneOS>();
        var managers = Object.FindObjectsByType<EventManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (managers == null || managers.Length == 0)
        {
            Debug.LogWarning("[Migrate] No EventManager in FinalWinter to wire.");
            return;
        }

        for (int i = 0; i < managers.Length; i++)
        {
            var em = managers[i];
            var so = new SerializedObject(em);
            var phoneProp = so.FindProperty("phone");
            if (phoneProp != null)
            {
                phoneProp.objectReferenceValue = phoneOs;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(em);
                Debug.Log("[Migrate] Wired EventManager.phone on " + em.gameObject.name, em);
            }
            else
            {
                Debug.LogWarning("[Migrate] EventManager on " + em.gameObject.name + " has no serialized 'phone' field.", em);
            }
        }

        var directors = Object.FindObjectsByType<PhoneTutorialDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < directors.Length; i++)
        {
            var so = new SerializedObject(directors[i]);
            var emProp = so.FindProperty("eventManager");
            if (emProp != null && managers.Length > 0)
            {
                emProp.objectReferenceValue = managers[0];
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(directors[i]);
            }
        }
    }
}
#endif
