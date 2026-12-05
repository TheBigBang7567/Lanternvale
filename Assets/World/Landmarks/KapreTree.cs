using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kapre's Tree: the Woodland landmark (design doc §20.2).
///
/// Built at runtime from flat boxes. No meshes, no textures.
/// It is tall and its crown is wide, so it can be seen from far away.
///
/// SETUP
///   1. Create an empty GameObject where the tree should stand. Its origin is the ground.
///   2. Add this component.
///   3. Press Play, or right-click the component and choose Rebuild to preview in the Editor.
///   4. Change the size values, then Rebuild again.
///
/// The trunk is solid. The crown has no collider, so you can walk under the branches.
/// The generated boxes are not saved into the scene file. They are rebuilt each time.
/// </summary>
[DisallowMultipleComponent]
public class KapreTree : MonoBehaviour
{
    [Header("Size (metres)")]
    [Tooltip("Height of the trunk. The crown sits on top.")]
    [SerializeField] private float trunkHeight = 16f;

    [Tooltip("Width of the trunk.")]
    [SerializeField] private float trunkWidth = 3f;

    [Tooltip("Width of the crown. Keep it wider than the trunk so it reads from a distance.")]
    [SerializeField] private float crownSpan = 14f;

    [Header("Colour: one dark body, one accent")]
    [Tooltip("Trunk and roots. Dull leather brown (#4A3F33).")]
    [SerializeField] private Color bark = new Color(0.290f, 0.247f, 0.200f);

    [Tooltip("Crown. Cool slate (#2A2E38), so it reads as the one thing that is not earth.")]
    [SerializeField] private Color crown = new Color(0.165f, 0.180f, 0.220f);

    private readonly List<Material> materials = new List<Material>();

    private void Awake()
    {
        Build();
    }

    private void Start()
    {
        // Start runs after every Awake, so the terrain has been shaped by then.
        PlantOnGround();
    }

    private void OnDestroy()
    {
        ClearMaterials();
    }

    /// <summary>
    /// Moves the tree down onto the ground under it, so it never floats or sinks.
    /// Ignores the tree's own colliders, so the trunk is not mistaken for the ground.
    /// </summary>
    private void PlantOnGround()
    {
        Vector3 top = transform.position + Vector3.up * 200f;
        RaycastHit[] hits = Physics.RaycastAll(top, Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        float groundY = 0f;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (hit.distance < nearest)
            {
                nearest = hit.distance;
                groundY = hit.point.y;
                found = true;
            }
        }

        if (found)
        {
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
        }
    }

    /// <summary>Removes the old boxes and builds the tree again from the current sizes.</summary>
    [ContextMenu("Rebuild")]
    public void Build()
    {
        ClearChildren();
        ClearMaterials();

        Material barkMat = MakeMaterial(bark);
        Material crownMat = MakeMaterial(crown);

        float h = trunkHeight;
        float w = trunkWidth;
        float s = crownSpan;

        // Roots: a wide, low base so the trunk looks planted. Solid.
        AddBox("Roots", new Vector3(0f, 0.6f, 0f), new Vector3(w * 1.8f, 1.2f, w * 1.8f), barkMat, solid: true);

        // Trunk: the one solid thing you can bump into.
        AddBox("Trunk", new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, w), barkMat, solid: true);

        // Crown: three offset boxes, not a sphere. Blocky, so it reads as a silhouette.
        AddBox("CrownLow",  new Vector3(0f, h - 1f, 0f),     new Vector3(s, 4f, s * 0.8f),       crownMat, solid: false);
        AddBox("CrownWide", new Vector3(1.5f, h + 1f, -1f),  new Vector3(s * 0.7f, 3.5f, s),     crownMat, solid: false);
        AddBox("CrownTop",  new Vector3(-1f, h + 3.5f, 1f),  new Vector3(s * 0.5f, 4f, s * 0.5f), crownMat, solid: false);

        AddShadeVolume(h, s);
    }

    // Shade covers the ground under the whole crown, from the soil up past the top of the crown.
    private void AddShadeVolume(float h, float s)
    {
        float top = h + 6f;

        GameObject shade = new GameObject("CanopyShade");
        shade.hideFlags = HideFlags.DontSave;
        shade.transform.SetParent(transform, false);
        shade.transform.localPosition = Vector3.zero;

        BoxCollider box = shade.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, top * 0.5f, 0f);
        box.size = new Vector3(s, top, s);

        shade.AddComponent<ShadeZone>();
    }

    private void AddBox(string boxName, Vector3 localCentre, Vector3 size, Material mat, bool solid)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = boxName;
        box.hideFlags = HideFlags.DontSave;
        box.transform.SetParent(transform, false);
        box.transform.localPosition = localCentre;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = mat;

        if (!solid)
        {
            Remove(box.GetComponent<Collider>());
        }
    }

    private Material MakeMaterial(Color colour)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material m = new Material(shader)
        {
            color = colour,
            hideFlags = HideFlags.DontSave
        };

        if (m.HasProperty("_Smoothness"))
        {
            m.SetFloat("_Smoothness", 0f);   // flat, matte, no shine
        }

        materials.Add(m);
        return m;
    }

    private void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Remove(transform.GetChild(i).gameObject);
        }
    }

    private void ClearMaterials()
    {
        foreach (Material m in materials)
        {
            Remove(m);
        }
        materials.Clear();
    }

    private static void Remove(Object obj)
    {
        if (obj == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }
}
