#if UNITY_EDITOR
using FullThrottleSun.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Copies Phone / can / RubiksCube local poses + CabinLoosePropGuard rest from
/// _FinalWinterBuild into 0_Build. Menu: Tools / Capstone / Sync Cabin Props From FinalWinter
/// </summary>
public static class SyncCabinPropsFromFinalWinter
{
    const string SourcePath = "Assets/Scenes/_FinalWinterBuild.unity";
    const string DestPath = "Assets/Scenes/0_Build.unity";
    static readonly string[] PropNames = { "Phone", "can", "RubiksCube" };

    [MenuItem("Tools/Capstone/Sync Cabin Props From FinalWinter")]
    public static void Sync()
    {
        var dest = EditorSceneManager.OpenScene(DestPath, OpenSceneMode.Single);
        var src = EditorSceneManager.OpenScene(SourcePath, OpenSceneMode.Additive);

        var srcCar = FindRootNamed(src, "Car");
        var dstCar = FindRootNamed(dest, "Car");
        if (srcCar == null || dstCar == null)
        {
            Debug.LogError("Missing Car in source or dest scene");
            EditorSceneManager.CloseScene(src, true);
            return;
        }

        var log = new System.Text.StringBuilder();
        for (int i = 0; i < PropNames.Length; i++)
        {
            string name = PropNames[i];
            var srcProp = FindDeep(srcCar.transform, name);
            var dstProp = FindDeep(dstCar.transform, name);
            if (srcProp == null)
            {
                log.AppendLine("SRC missing " + name);
                continue;
            }
            if (dstProp == null)
            {
                // Duplicate from source into dest car.
                var clone = Object.Instantiate(srcProp.gameObject, dstCar.transform);
                clone.name = name;
                dstProp = clone.transform;
                EditorUtility.CopySerialized(srcProp.gameObject, clone);
                // Re-parent children already came with Instantiate.
                log.AppendLine("CLONED " + name);
            }

            Undo.RecordObject(dstProp, "Sync cabin prop " + name);
            dstProp.SetParent(dstCar.transform, false);
            dstProp.localPosition = srcProp.localPosition;
            dstProp.localRotation = srcProp.localRotation;
            dstProp.localScale = srcProp.localScale;

            var srcGuard = srcProp.GetComponent<CabinLoosePropGuard>();
            var dstGuard = dstProp.GetComponent<CabinLoosePropGuard>();
            if (dstGuard == null)
                dstGuard = Undo.AddComponent<CabinLoosePropGuard>(dstProp.gameObject);
            if (srcGuard != null)
            {
                var soSrc = new SerializedObject(srcGuard);
                var soDst = new SerializedObject(dstGuard);
                CopyProp(soSrc, soDst, "cabinCenter");
                CopyProp(soSrc, soDst, "cabinSize");
                CopyProp(soSrc, soDst, "settleSpeed");
                CopyProp(soSrc, soDst, "settleAngularSpeed");
                CopyProp(soSrc, soDst, "maxDistance");
                CopyProp(soSrc, soDst, "belowCarY");
                soDst.FindProperty("car").objectReferenceValue = dstCar.transform;
                soDst.FindProperty("restLocalPosition").vector3Value = srcProp.localPosition;
                soDst.FindProperty("restLocalEuler").vector3Value = srcProp.localEulerAngles;
                soDst.FindProperty("captureRestOnAwake").boolValue = true;
                soDst.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                var soDst = new SerializedObject(dstGuard);
                soDst.FindProperty("car").objectReferenceValue = dstCar.transform;
                soDst.FindProperty("restLocalPosition").vector3Value = srcProp.localPosition;
                soDst.FindProperty("restLocalEuler").vector3Value = srcProp.localEulerAngles;
                soDst.FindProperty("captureRestOnAwake").boolValue = true;
                soDst.ApplyModifiedPropertiesWithoutUndo();
            }

            var rb = dstProp.GetComponent<Rigidbody>();
            if (rb == null)
                rb = Undo.AddComponent<Rigidbody>(dstProp.gameObject);
            rb.isKinematic = true;
            rb.useGravity = true;
            rb.detectCollisions = false;
            rb.interpolation = RigidbodyInterpolation.None;
            EditorUtility.SetDirty(rb);
            EditorUtility.SetDirty(dstProp);
            EditorUtility.SetDirty(dstGuard);

            log.AppendLine($"OK {name} rest={srcProp.localPosition} euler={srcProp.localEulerAngles}");
        }

        EditorSceneManager.MarkSceneDirty(dest);
        bool saved = EditorSceneManager.SaveScene(dest);
        EditorSceneManager.CloseScene(src, true);
        Debug.Log("Sync cabin props → 0_Build saved=" + saved + "\n" + log);
    }

    static void CopyProp(SerializedObject src, SerializedObject dst, string name)
    {
        var a = src.FindProperty(name);
        var b = dst.FindProperty(name);
        if (a == null || b == null)
            return;
        if (a.propertyType == SerializedPropertyType.Vector3)
            b.vector3Value = a.vector3Value;
        else if (a.propertyType == SerializedPropertyType.Float)
            b.floatValue = a.floatValue;
        else if (a.propertyType == SerializedPropertyType.Boolean)
            b.boolValue = a.boolValue;
    }

    static GameObject FindRootNamed(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == name)
                return root;
        }
        return null;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var hit = FindDeep(root.GetChild(i), name);
            if (hit != null)
                return hit;
        }
        return null;
    }
}
#endif
