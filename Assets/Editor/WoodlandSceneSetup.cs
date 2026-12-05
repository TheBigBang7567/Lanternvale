using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lanternvale > Setup Woodland Scene
///
/// Arranges the open scene into the agreed hierarchy and adds the components it needs.
/// Safe to run more than once: it reuses anything it finds by name and only adds what is missing.
///
/// Result:
///   Main Camera                (Third Person Camera, following Player)
///   Player                     (Player Facing, Player Combat, Body)
///   World
///     Terrain                  (Woodland Ground, Woodland biome)
///     Landmarks
///       KapreTree              (Kapre Tree)
///   Lighting
///     Directional Light
///     Global Volume
///   Systems
///     UI                       (Discovery Log Menu)
///
/// Assets it expects: Assets/New Terrain.asset and Assets/World/Biomes/Woodland.asset.
/// The scene is saved at the end.
/// </summary>
public static class WoodlandSceneSetup
{
    private const string TerrainAssetPath = "Assets/New Terrain.asset";
    private const string WoodlandAssetPath = "Assets/World/Biomes/Woodland.asset";

    [MenuItem("Lanternvale/Setup Woodland Scene")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();

        // --- Groups ---
        Transform world = Group(scene, "World", null);
        Transform landmarks = Group(scene, "Landmarks", world);
        Transform lighting = Group(scene, "Lighting", null);
        Transform systems = Group(scene, "Systems", null);

        // --- Lighting: move the existing lights into their group ---
        MoveIfFound(scene, "Directional Light", lighting);
        MoveIfFound(scene, "Global Volume", lighting);

        // --- Player: capsule body with movement and combat ---
        GameObject player = Find(scene, "Player");
        if (player == null)
        {
            player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 5f, 0f);
        }
        EnsureComponent<PlayerFacing>(player);
        EnsureComponent<PlayerCombat>(player);
        EnsureBody(player);

        // --- Terrain: the New Terrain asset with the Woodland biome ---
        GameObject terrain = Find(scene, "Terrain");
        if (terrain == null)
        {
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainAssetPath);
            if (data == null)
            {
                Debug.LogWarning("[Woodland Setup] Missing " + TerrainAssetPath + ". Terrain not created.");
            }
            else
            {
                terrain = Terrain.CreateTerrainGameObject(data).gameObject;
                terrain.name = "Terrain";
            }
        }
        if (terrain != null)
        {
            Place(terrain.transform, world);
            WoodlandGround ground = EnsureComponent<WoodlandGround>(terrain);
            SetReference(ground, "biome", AssetDatabase.LoadAssetAtPath<BiomeDefinition>(WoodlandAssetPath));
        }

        // --- Kapre's Tree: placed in the Landmarks group ---
        GameObject tree = Find(scene, "KapreTree");
        if (tree == null)
        {
            tree = new GameObject("KapreTree");
            tree.transform.position = new Vector3(20f, 0f, 20f);
        }
        EnsureComponent<KapreTree>(tree);
        Place(tree.transform, landmarks);

        // --- Camera: third-person, following the Player ---
        GameObject cameraObject = GameObject.FindGameObjectWithTag("MainCamera");
        if (cameraObject != null)
        {
            ThirdPersonCamera tpc = EnsureComponent<ThirdPersonCamera>(cameraObject);
            tpc.target = player.transform;
            EditorUtility.SetDirty(tpc);
        }
        else
        {
            Debug.LogWarning("[Woodland Setup] No object tagged MainCamera. Camera not set up.");
        }

        // --- Systems: the discovery log menu ---
        GameObject ui = Find(scene, "UI");
        if (ui == null)
        {
            ui = new GameObject("UI");
        }
        EnsureComponent<DiscoveryLogMenu>(ui);
        Place(ui.transform, systems);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Woodland Setup] Scene arranged and saved.");
    }

    // ------------------------------------------------------------------

    private static Transform Group(Scene scene, string name, Transform parent)
    {
        GameObject go = Find(scene, name);
        if (go == null)
        {
            go = new GameObject(name);
        }
        Place(go.transform, parent);
        return go.transform;
    }

    private static void MoveIfFound(Scene scene, string name, Transform parent)
    {
        GameObject go = Find(scene, name);
        if (go != null)
        {
            Place(go.transform, parent);
        }
    }

    /// <summary>Puts a transform under a parent (or at the root when parent is null), keeping its world position.</summary>
    private static void Place(Transform t, Transform parent)
    {
        if (t.parent != parent)
        {
            t.SetParent(parent, true);
        }
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        if (component == null)
        {
            component = go.AddComponent<T>();
        }
        EditorUtility.SetDirty(go);
        return component;
    }

    private static void EnsureBody(GameObject player)
    {
        if (player.transform.Find("Body") != null)
        {
            return;
        }

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        Object.DestroyImmediate(body.GetComponent<Collider>());   // the Character Controller handles collisions
        body.transform.SetParent(player.transform, false);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);   // feet at the transform, like the controller
        body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);   // radius 0.4, matching the controller
    }

    private static void SetReference(Object owner, string field, Object value)
    {
        SerializedObject so = new SerializedObject(owner);
        SerializedProperty prop = so.FindProperty(field);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
    }

    private static GameObject Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            GameObject found = FindRecursive(root.transform, name);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private static GameObject FindRecursive(Transform t, string name)
    {
        if (t.name == name)
        {
            return t.gameObject;
        }

        for (int i = 0; i < t.childCount; i++)
        {
            GameObject found = FindRecursive(t.GetChild(i), name);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }
}
