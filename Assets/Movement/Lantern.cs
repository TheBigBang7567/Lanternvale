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

    // §13 — lantern interference states. Corruption uses a sick warm colour; the rest
    // dim or recolour the flame so the player reads the state across the arena.
    private static readonly Color CorruptColour = new Color(0.80f, 0.45f, 0.10f); // sick orange

    private readonly List<Material> materials = new List<Material>();
    private Light flameLight;
    private Renderer flameRenderer;
    private Color baseFlameColour;
    private Color baseLightColour;
    private float baseIntensity;

    private SlotState _interference = SlotState.Ready;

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

        // Cache the flame's renderer so SetInterference can recolour it live.
        Transform flame = root.transform.Find("Flame");
        if (flame != null)
        {
            flameRenderer = flame.GetComponent<Renderer>();
        }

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

        // Remember the steady-state values, so SetInterference can return to them.
        baseFlameColour = FlameColour;
        baseLightColour = FlameColour;
        baseIntensity = lightIntensity;
    }

    /// <summary>
    /// Reflect an interference state on the flame (design doc §13). The player reads
    /// the boss's interference from the lantern itself, without looking at the UI:
    ///   Disable  — flame gutters, dim
    ///   Steal    — flame gone, near-black
    ///   Lock     — flame visible but capped, low
    ///   Corrupt  — flame burns the wrong, sick colour
    ///   Ready    — steady warm, as built
    /// The flame colour is never recolourable by the player (§16); this is the boss
    /// forcing a state, which is exactly the reading the design wants.
    /// </summary>
    public void SetInterference(SlotState state)
    {
        _interference = state;

        switch (state)
        {
            case SlotState.Disabled:
                SetFlame(baseFlameColour, 0.35f, 0.35f);
                break;
            case SlotState.Stolen:
                SetFlame(baseFlameColour, 0.05f, 0.05f);
                break;
            case SlotState.Locked:
                SetFlame(baseFlameColour, 0.55f, 0.55f);
                break;
            case SlotState.Corrupted:
                SetFlame(CorruptColour, 1.1f, 1.1f);
                break;
            case SlotState.Ready:
            default:
                SetFlame(baseFlameColour, baseIntensity, baseIntensity);
                break;
        }
    }

    private void SetFlame(Color colour, float lightIntensity, float flameBrightness)
    {
        if (flameLight != null)
        {
            flameLight.color = colour;
            flameLight.intensity = lightIntensity;
        }

        if (flameRenderer != null)
        {
            flameRenderer.material.color = ColourWithBrightness(baseFlameColour, flameBrightness);
        }
    }

    /// <summary>Scale a colour's brightness by a multiplier, keeping its hue.</summary>
    private static Color ColourWithBrightness(Color baseColour, float scale)
    {
        return new Color(
            Mathf.Clamp01(baseColour.r * scale),
            Mathf.Clamp01(baseColour.g * scale),
            Mathf.Clamp01(baseColour.b * scale),
            baseColour.a);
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
