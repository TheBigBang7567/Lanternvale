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
    [Tooltip("One flat colour for the ground. No textures (art lock).")]
    public Color groundColor = Color.gray;

    [Tooltip("Height variation in metres. 0 = flat.")]
    public float terrainRoughness = 0f;
}
