using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's lantern: build step 1 (design doc §18), and the core of the lantern look (§15).
///
/// Built at runtime from flat boxes and one point light. No meshes, no textures.
/// It hangs low at the player's side, with its bottom about 0.75 m above the feet.
///
/// There is no oil, no drain, and no dimming. The light is steady and warm, because the flame
/// is the only warm colour in the night (§5). Abilities are cooldown-gated (§11), not paid for.
/// Later steps add the state display (§8, §13) and the night light changes (§4).
///
/// SETUP
///   1. Select the Player (the root with PlayerFacing).
///   2. Add Component > Lantern.
///   3. Press Play. A small lantern should hang at the player's right hip.
///
/// The generated boxes are not saved into the scene file. They are rebuilt each time.
/// </summary>
[DisallowMultipleComponent]
public class Lantern : MonoBehaviour
{
    [Header("Placement (§15)")]
    [Tooltip("Where the lantern hangs, relative to the player's feet. Right side, low and forward.")]
    [SerializeField] private Vector3 hangOffset = new Vector3(0.35f, 0.75f, 0.25f);

    [Header("Light")]
    [Tooltip("Brightness of the flame. Steady in this step.")]
    [SerializeField] private float lightIntensity = 1.6f;

    [Tooltip("How far the light reaches, in metres.")]
    [SerializeField] private float lightRange = 4f;

    // Palette (§5, §15). The flame is never recolourable.
    private static readonly Color FlameColour = new Color(1.000f, 0.702f, 0.278f); // #FFB347
    private static readonly Color MetalColour = new Color(0.216f, 0.196f, 0.169f); // #37322B tarnished iron

    private readonly List<Material> materials = new List<Material>();
    private Light flameLight;

    private void Awake()
    {
        Build();
    }

    private void OnDestroy()
    {
        foreach (Material mat in materials)
        {
            if (mat != null)
            {
                Destroy(mat);
            }
        }
        materials.Clear();
    }

    private void Build()
    {
        GameObject root = new GameObject("Lantern");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = hangOffset;

        // Cage: a 0.22 m tall iron box. Its centre is 0.11 m above the bottom, so the bottom
        // sits at the hang height.
        Box(root.transform, "Cage", new Vector3(0f, 0.11f, 0f), new Vector3(0.10f, 0.22f, 0.10f), MetalColour);

        // Flame: a small warm box inside the cage.
        Box(root.transform, "Flame", new Vector3(0f, 0.10f, 0f), new Vector3(0.05f, 0.10f, 0.05f), FlameColour);

        // The light sits at the flame.
        GameObject lightObj = new GameObject("FlameLight");
        lightObj.transform.SetParent(root.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 0.11f, 0f);

        flameLight = lightObj.AddComponent<Light>();
        flameLight.type = LightType.Point;
        flameLight.color = FlameColour;
        flameLight.intensity = lightIntensity;
        flameLight.range = lightRange;
        flameLight.shadows = LightShadows.None;
    }

    /// <summary>Creates one flat-coloured box, with no collider, so it never blocks the player.</summary>
    private void Box(Transform parent, string name, Vector3 localPos, Vector3 size, Color colour)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = localPos;
        box.transform.localScale = size;

        Collider col = box.GetComponent<Collider>();
        if (col != null)
        {
            Destroy(col);
        }

        Renderer rend = box.GetComponent<Renderer>();
        rend.sharedMaterial = MakeMaterial(colour);
    }

    private Material MakeMaterial(Color colour)
    {
        // Works with URP (Universal Render Pipeline/Lit) and falls back to Standard.
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", colour);
        }
        if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", colour);
        }

        materials.Add(mat);
        return mat;
    }
}
