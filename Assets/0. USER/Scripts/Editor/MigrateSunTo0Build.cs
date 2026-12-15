#if UNITY_EDITOR
using FullThrottleSun.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Copies the ControllerTesting sun setup (Sun_ pose, fog, directional wiring)
/// into 0_Build. Menu: Tools / Capstone / Migrate Sun To 0_Build
/// </summary>
public static class MigrateSunTo0Build
{
    const string BuildPath = "Assets/Scenes/0_Build.unity";
    const string SourcePath = "Assets/Scenes/ControllerTesting.unity";
    const string SunPrefabPath = "Assets/0. USER/Prefabs/Sun_.prefab";

    [MenuItem("Tools/Capstone/Migrate Sun To 0_Build")]
    public static void Migrate()
    {
        var build = EditorSceneManager.OpenScene(BuildPath, OpenSceneMode.Single);
        var car = GameObject.Find("Car");
        if (car == null)
        {
            Debug.LogError("0_Build: Car not found");
            return;
        }

        // Fog from ControllerTesting
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.76f, 0.8f, 0.88f, 1f);
        RenderSettings.fogStartDistance = 50f;
        RenderSettings.fogEndDistance = 300f;

        var dir = Object.FindFirstObjectByType<Light>();
        Light directional = null;
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional && lights[i].gameObject.name == "Directional Light")
            {
                directional = lights[i];
                break;
            }
        }
        if (directional == null)
        {
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    directional = lights[i];
                    break;
                }
            }
        }
        if (directional != null)
            RenderSettings.sun = directional;

        // Ensure Sun_
        var sunT = car.transform.Find("Sun_");
        GameObject sunGo = sunT != null ? sunT.gameObject : null;
        if (sunGo == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SunPrefabPath);
            if (prefab == null)
            {
                Debug.LogError("Missing Sun_ prefab at " + SunPrefabPath);
                return;
            }
            sunGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, car.transform);
            sunGo.name = "Sun_";
        }

        sunGo.transform.localPosition = new Vector3(0f, 247f, 923f);
        sunGo.transform.localRotation = Quaternion.identity;
        sunGo.transform.localScale = Vector3.one * 40f;

        // Disable giant root trigger; keep SunCollision usable
        var rootSpheres = sunGo.GetComponents<SphereCollider>();
        for (int i = 0; i < rootSpheres.Length; i++)
        {
            if (rootSpheres[i] != null && rootSpheres[i].isTrigger)
                rootSpheres[i].enabled = false;
        }
        var collision = sunGo.transform.Find("SunCollision");
        if (collision != null)
        {
            var sc = collision.GetComponent<SphereCollider>();
            if (sc != null)
            {
                sc.isTrigger = true;
                sc.radius = 1.2f;
                sc.center = Vector3.zero;
            }
        }

        var anchor = sunGo.GetComponent<SunCarAnchor>();
        if (anchor == null)
            anchor = sunGo.AddComponent<SunCarAnchor>();
        var so = new SerializedObject(anchor);
        so.FindProperty("car").objectReferenceValue = car.transform;
        so.FindProperty("directionalLight").objectReferenceValue = directional;
        so.FindProperty("worldOffset").vector3Value = new Vector3(0f, 247f, 923f);
        var lockProp = so.FindProperty("lockWorldAxes");
        if (lockProp != null)
            lockProp.boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();

        // SunZone
        var zoneT = car.transform.Find("SunZone");
        if (zoneT == null)
        {
            var zone = new GameObject("SunZone");
            zone.transform.SetParent(car.transform, false);
            zone.transform.localPosition = new Vector3(0f, 1.2f, 1.2f);
            var box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(4f, 2.6f, 6f);
            Undo.RegisterCreatedObjectUndo(zone, "SunZone");
        }

        EditorUtility.SetDirty(sunGo);
        EditorSceneManager.MarkSceneDirty(build);
        bool saved = EditorSceneManager.SaveScene(build);
        Debug.Log("Migrated ControllerTesting sun setup into 0_Build. saved=" + saved
                  + " sunPos=" + sunGo.transform.localPosition
                  + " fog=" + RenderSettings.fog
                  + " dir=" + (directional != null ? directional.name : "null"));
    }
}
#endif
