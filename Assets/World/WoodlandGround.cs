using UnityEngine;

/// <summary>
/// Applies a BiomeDefinition to the Terrain on this GameObject:
///   · rolling height from the biome's terrainRoughness
///   · one flat ground colour (no textures)
///   · the biome's fog
///
/// SETUP
///   1. Create a Terrain (GameObject > 3D Object > Terrain).
///   2. Set its Terrain Data to "New Terrain".
///   3. Add this component and assign the Woodland biome asset.
///
/// It runs in Awake, so the ground look appears in Play mode.
/// The colour texture is made at runtime, so the Editor view shows the default until you press Play.
/// </summary>
[RequireComponent(typeof(Terrain))]
public class WoodlandGround : MonoBehaviour
{
    [SerializeField] private BiomeDefinition biome;

    [Tooltip("Scale of the hills. Smaller = wider, gentler hills.")]
    [SerializeField] private float hillScale = 0.02f;

    private void Awake()
    {
        if (biome == null)
        {
            Debug.LogWarning("[WoodlandGround] No biome assigned.", this);
            return;
        }

        Terrain terrain = GetComponent<Terrain>();
        TerrainData data = terrain.terrainData;
        if (data == null)
        {
            Debug.LogWarning("[WoodlandGround] Terrain has no Terrain Data. Assign 'New Terrain'.", this);
            return;
        }

        ApplyHeights(data);
        ApplyGroundColour(data);
        ApplyFog();
    }

    private void ApplyHeights(TerrainData data)
    {
        int res = data.heightmapResolution;
        float[,] heights = new float[res, res];

        // Terrain heights are stored as 0..1 of the terrain's height range.
        float rise = biome.terrainRoughness / Mathf.Max(data.size.y, 0.01f);
        float cell = data.size.x / (res - 1);

        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float n = Mathf.PerlinNoise(x * cell * hillScale, z * cell * hillScale);
                heights[z, x] = n * rise;
            }
        }

        data.SetHeights(0, 0, heights);
    }

    private void ApplyGroundColour(TerrainData data)
    {
        // A 4x4 texture of one colour. It is generated, not painted.
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = biome.groundColor;
        }
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        groundTexture = tex;

        TerrainLayer layer = new TerrainLayer
        {
            diffuseTexture = tex,
            tileSize = new Vector2(10f, 10f)
        };

        data.terrainLayers = new TerrainLayer[] { layer };
    }

    private void ApplyFog()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = biome.hazeDensity;
        RenderSettings.fogColor = biome.ambientTint;
    }
}
