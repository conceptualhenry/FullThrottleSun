#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds a modular cabin collision kit under Car/CarCollisionBoxes.
/// Each child is its own GameObject + BoxCollider so you can enable / tweak one at a time.
/// </summary>
public static class CreateCarCollisionBoxes
{
    const string RootName = "CarCollisionBoxes";
    const string MatPath = "Assets/0. USER/Materials/Dashboard/CollisionBox_Debug.mat";

    struct Piece
    {
        public string name;
        public Vector3 center;
        public Vector3 size;
        public bool startEnabled;

        public Piece(string name, Vector3 center, Vector3 size, bool startEnabled = false)
        {
            this.name = name;
            this.center = center;
            this.size = size;
            this.startEnabled = startEnabled;
        }
    }

    [MenuItem("Tools/Car Collision/Create Or Repair Kit On Car")]
    public static void CreateOrRepair()
    {
        var car = GameObject.Find("Car");
        if (car == null)
        {
            Debug.LogError("[CarCollisionBoxes] Car not found.");
            return;
        }

        DisableLegacyRootBoxes(car);

        Transform rootTf = car.transform.Find(RootName);
        GameObject root;
        if (rootTf == null)
        {
            root = new GameObject(RootName);
            root.transform.SetParent(car.transform, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
        }
        else
        {
            root = rootTf.gameObject;
        }

        // Own kinematic RB: cabin contacts must not shove TireFrictionCar's drive body.
        FullThrottleSun.Vehicle.CarCabinCollisionAnchor.EnsureOn(car.transform);

        Material debugMat = EnsureDebugMaterial();

        // Thin shell pieces — approximate cabin interior for phone / drink / cube.
        // Enable pieces one-by-one in the Hierarchy and nudge BoxCollider size/center.
        Piece[] pieces =
        {
            // Keep a floor on by default so items don't fall through while you tune the rest.
            new Piece("Floor_Cabin",           new Vector3( 0.00f, 0.48f,  0.10f), new Vector3(1.70f, 0.04f, 2.10f), true),
            new Piece("Floor_DriverFootwell",  new Vector3(-0.40f, 0.42f,  0.75f), new Vector3(0.70f, 0.04f, 0.70f)),
            new Piece("Floor_PassFootwell",    new Vector3( 0.40f, 0.42f,  0.75f), new Vector3(0.70f, 0.04f, 0.70f)),

            new Piece("Seat_Driver_Cushion",   new Vector3(-0.40f, 0.62f,  0.05f), new Vector3(0.55f, 0.12f, 0.55f)),
            new Piece("Seat_Driver_Back",      new Vector3(-0.40f, 0.95f, -0.28f), new Vector3(0.55f, 0.55f, 0.10f)),
            new Piece("Seat_Pass_Cushion",     new Vector3( 0.40f, 0.62f,  0.05f), new Vector3(0.55f, 0.12f, 0.55f)),
            new Piece("Seat_Pass_Back",        new Vector3( 0.40f, 0.95f, -0.28f), new Vector3(0.55f, 0.55f, 0.10f)),

            new Piece("Dash_Top",              new Vector3( 0.00f, 0.98f,  0.95f), new Vector3(1.60f, 0.06f, 0.35f)),
            new Piece("Dash_Face",             new Vector3( 0.00f, 0.78f,  0.82f), new Vector3(1.60f, 0.35f, 0.08f)),
            new Piece("Console_Tunnel",        new Vector3( 0.00f, 0.58f,  0.25f), new Vector3(0.28f, 0.22f, 1.10f)),
            new Piece("GloveBox_Shelf",        new Vector3( 0.55f, 0.72f,  0.78f), new Vector3(0.45f, 0.05f, 0.25f)),

            new Piece("DoorPanel_L",           new Vector3(-0.88f, 0.85f,  0.10f), new Vector3(0.06f, 0.70f, 1.80f)),
            new Piece("DoorPanel_R",           new Vector3( 0.88f, 0.85f,  0.10f), new Vector3(0.06f, 0.70f, 1.80f)),
            new Piece("Roof_Inner",            new Vector3( 0.00f, 1.42f,  0.10f), new Vector3(1.60f, 0.05f, 1.90f)),

            new Piece("Windshield",            new Vector3( 0.00f, 1.15f,  1.15f), new Vector3(1.55f, 0.55f, 0.06f)),
            new Piece("RearWindow",            new Vector3( 0.00f, 1.15f, -0.95f), new Vector3(1.55f, 0.55f, 0.06f)),
            new Piece("Firewall",              new Vector3( 0.00f, 0.85f,  1.15f), new Vector3(1.60f, 0.70f, 0.08f)),
            new Piece("RearBulkhead",          new Vector3( 0.00f, 0.90f, -0.90f), new Vector3(1.60f, 0.80f, 0.08f)),

            new Piece("APillar_L",             new Vector3(-0.78f, 1.15f,  0.95f), new Vector3(0.10f, 0.55f, 0.12f)),
            new Piece("APillar_R",             new Vector3( 0.78f, 1.15f,  0.95f), new Vector3(0.10f, 0.55f, 0.12f)),
            new Piece("BPillar_L",             new Vector3(-0.85f, 1.05f, -0.35f), new Vector3(0.10f, 0.70f, 0.12f)),
            new Piece("BPillar_R",             new Vector3( 0.85f, 1.05f, -0.35f), new Vector3(0.10f, 0.70f, 0.12f)),

            new Piece("Hood_Top",              new Vector3( 0.00f, 1.05f,  1.95f), new Vector3(1.65f, 0.06f, 1.20f)),
            new Piece("Trunk_Floor",           new Vector3( 0.00f, 0.75f, -2.00f), new Vector3(1.55f, 0.05f, 0.90f)),
            new Piece("Trunk_Lid",             new Vector3( 0.00f, 1.10f, -2.00f), new Vector3(1.55f, 0.05f, 0.90f)),
        };

        int created = 0;
        int updated = 0;
        for (int i = 0; i < pieces.Length; i++)
        {
            bool wasNew;
            EnsurePiece(root.transform, pieces[i], debugMat, out wasNew);
            if (wasNew) created++;
            else updated++;
        }

        EditorUtility.SetDirty(root);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        // Also write a prefab so you can drag pieces into other scenes.
        string prefabFolder = "Assets/0. USER/Prefabs";
        if (!AssetDatabase.IsValidFolder(prefabFolder))
            AssetDatabase.CreateFolder("Assets/0. USER", "Prefabs");
        string prefabPath = prefabFolder + "/CarCollisionBoxes.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        Selection.activeGameObject = root;
        Debug.Log("[CarCollisionBoxes] Kit ready under Car/" + RootName +
                  ". created=" + created + " updated=" + updated +
                  ". Only Floor_Cabin starts enabled — turn others on one by one. Prefab: " + prefabPath);
    }

    [MenuItem("Tools/Car Collision/Disable All Kit Pieces")]
    public static void DisableAllPieces()
    {
        var root = GameObject.Find("Car/" + RootName);
        if (root == null)
        {
            Debug.LogWarning("[CarCollisionBoxes] Kit not found.");
            return;
        }
        for (int i = 0; i < root.transform.childCount; i++)
            root.transform.GetChild(i).gameObject.SetActive(false);
        EditorUtility.SetDirty(root);
        Debug.Log("[CarCollisionBoxes] All pieces disabled.");
    }

    [MenuItem("Tools/Car Collision/Enable Floor Only")]
    public static void EnableFloorOnly()
    {
        var root = GameObject.Find("Car/" + RootName);
        if (root == null)
        {
            Debug.LogWarning("[CarCollisionBoxes] Kit not found.");
            return;
        }
        for (int i = 0; i < root.transform.childCount; i++)
        {
            var child = root.transform.GetChild(i).gameObject;
            child.SetActive(child.name == "Floor_Cabin");
        }
        EditorUtility.SetDirty(root);
        Debug.Log("[CarCollisionBoxes] Only Floor_Cabin enabled.");
    }

    static void DisableLegacyRootBoxes(GameObject car)
    {
        var boxes = car.GetComponents<BoxCollider>();
        int n = 0;
        for (int i = 0; i < boxes.Length; i++)
        {
            if (boxes[i] == null || !boxes[i].enabled)
                continue;
            boxes[i].enabled = false;
            n++;
        }
        if (n > 0)
            Debug.Log("[CarCollisionBoxes] Disabled " + n + " legacy BoxColliders on Car root.");
    }

    static void EnsurePiece(Transform parent, Piece piece, Material debugMat, out bool wasNew)
    {
        Transform tf = parent.Find(piece.name);
        GameObject go;
        wasNew = false;
        if (tf == null)
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = piece.name;
            go.transform.SetParent(parent, false);
            wasNew = true;

            var col = go.GetComponent<Collider>();
            if (col != null)
                Object.DestroyImmediate(col);
        }
        else
        {
            go = tf.gameObject;
        }

        go.transform.localPosition = piece.center;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = piece.size;

        var box = go.GetComponent<BoxCollider>();
        if (box == null)
            box = go.AddComponent<BoxCollider>();
        box.isTrigger = false;
        box.center = Vector3.zero;
        box.size = Vector3.one; // scale carries the real size so gizmos match the mesh

        var mf = go.GetComponent<MeshFilter>();
        if (mf == null)
            mf = go.AddComponent<MeshFilter>();
        if (mf.sharedMesh == null)
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mf.sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
        }

        var mr = go.GetComponent<MeshRenderer>();
        if (mr == null)
            mr = go.AddComponent<MeshRenderer>();
        if (debugMat != null)
            mr.sharedMaterial = debugMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // Fresh pieces follow startEnabled; existing keep whatever you already chose.
        if (wasNew)
            go.SetActive(piece.startEnabled);

        EditorUtility.SetDirty(go);
    }

    static Material EnsureDebugMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat != null)
            return mat;

        if (!AssetDatabase.IsValidFolder("Assets/0. USER/Materials"))
            AssetDatabase.CreateFolder("Assets/0. USER", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/0. USER/Materials/Dashboard"))
            AssetDatabase.CreateFolder("Assets/0. USER/Materials", "Dashboard");

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        mat = new Material(shader) { name = "CollisionBox_Debug" };
        Color c = new Color(0.15f, 0.85f, 0.35f, 0.25f);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", c);
        // Transparent surface so you can see through while placing.
        mat.SetFloat("_Surface", 1f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent;
        if (mat.HasProperty("_Blend"))
            mat.SetFloat("_Blend", 0f);
        AssetDatabase.CreateAsset(mat, MatPath);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<Material>(MatPath);
    }
}
#endif
