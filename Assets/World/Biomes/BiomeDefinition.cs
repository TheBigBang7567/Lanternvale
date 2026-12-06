using UnityEngine;

/// <summary>
/// One biome as data (design doc §20.1). Add a Biome asset; add no code for a new biome.
///
/// Creatures, pets and bosses are left out for now. Their types do not exist yet.
/// Add those fields when the systems exist.
/// </summary>
[CreateAssetMenu(menuName = "Lanternvale/Biome", fileName = "NewBiome")]
public class BiomeDefinition : ScriptableObject
{
    public string displayName = "Biome";

    [Header("Fire: the survival differentiator")]
    [Tooltip("1 = will not burn, 0 = runs fast.")]
    [Range(0f, 1f)] public float humidity = 0.5f;

    [Tooltip("How fast fire spreads, relative to normal.")]
    public float spreadSpeed = 1f;

    [Tooltip("Wet biomes put out their own fires.")]
    public bool selfExtinguishes = false;

    [Header("Light: how far you can see")]
    [Tooltip("Fog thickness.")]
    public float hazeDensity = 0.02f;

    [Tooltip("Colour of the fog and ambient light.")]
    public Color ambientTint = Color.white;

    [Tooltip("How effective day regen is in this biome. Canopy shade is separate (ShadeZone).")]
    public float sunlightMultiplier = 1f;

    [Header("Ground")]
    [Tooltip("The base soil colour. One flat colour, no textures (art lock).")]
    public Color groundColor = Color.gray;

    [Tooltip("Height variation in metres. 0 = flat.")]
    public float terrainRoughness = 0f;

    [Header("Moss")]
    [Tooltip("The moss colour, painted in patches over the soil. One flat colour.")]
    public Color mossColour = new Color(0.19f, 0.25f, 0.15f);

    [Tooltip("Share of the ground covered by moss. 0 = none, 1 = all.")]
    [Range(0f, 1f)] public float mossCoverage = 0.3f;

    [Tooltip("Size of the moss patches. Smaller = bigger patches.")]
    public float mossScale = 0.04f;

    [Header("Meadow (open ground, east side)")]
    [Tooltip("The meadow grass colour. One flat colour, no textures.")]
    public Color meadowColour = new Color(0.29f, 0.32f, 0.20f);

    [Tooltip("Where the meadow starts, as a share of the terrain width from the west. 0.665 = 133 m on a 200 m map.")]
    [Range(0f, 1f)] public float meadowStart = 0.665f;

    [Tooltip("Width of the soft edge between forest and meadow, as a share of the terrain width.")]
    [Range(0f, 0.2f)] public float meadowBlend = 0.03f;

    [Tooltip("Height variation in the meadow, in metres. Gentler than the forest.")]
    public float meadowRoughness = 1f;
}
