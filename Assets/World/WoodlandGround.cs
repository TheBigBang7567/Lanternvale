using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Applies a BiomeDefinition to the Terrain on this GameObject:
///   · the forest: rolling hills from terrainRoughness (a broad layer plus a finer one)
///   · the meadow: the east side of the map, with gentler hills and its own grass colour
///   · two flat ground colours in the forest: soil, with moss patches painted by noise
///   · one flat grass colour in the meadow. No textures.
///   · the biome's fog
///
/// SETUP
///   1. Create a Terrain (GameObject > 3D Object > Terrain).
///   2. Set its Terrain Data to "New Terrain".
///   3. Set the Terrain Data size to 200 m × 200 m (X and Z), so the meadow sits at 133 m.
///   4. Add this component and assign the Woodland biome asset.
///
/// It runs in Awake, so the ground look appears in Play mode.
/// The colour textures are made at runtime, so the Editor view shows the default until you press Play.
/// </summary>
[RequireComponent(typeof(Terrain))]
public class WoodlandGround : MonoBehaviour
{
    [SerializeField] private BiomeDefinition biome;

    [Tooltip("Scale of the broad hills. Smaller = wider, gentler hills.")]
    [SerializeField] private float hillScale = 0.02f;

    // Generated colour textures. Kept so they can be freed when this component goes.
    private readonly List<Texture2D> generatedTextures = new List<Texture2D>();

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
        ApplyGround(data);
        ApplyFog();
    }

    private void OnDestroy()
    {
        foreach (Texture2D tex in generatedTextures)
        {
            if (tex != null)
            {
                Destroy(tex);
            }
        }
        generatedTextures.Clear();
    }

    // ------------------------------------------------------------------
    //  ZONES
    // ------------------------------------------------------------------

    /// <summary>
    /// 0 = forest, 1 = meadow. It blends smoothly across the soft edge.
    /// u is the position across the terrain, from 0 (west) to 1 (east).
    /// </summary>
    private float MeadowWeight(float u)
    {
        float start = biome.meadowStart;
        float blend = biome.meadowBlend;
        return Mathf.SmoothStep(start - blend, start + blend, u);
    }

    // ------------------------------------------------------------------
    //  HEIGHT
    // ------------------------------------------------------------------

    private void ApplyHeights(TerrainData data)
    {
        int res = data.heightmapResolution;
        float[,] heights = new float[res, res];

        // Terrain heights are stored as 0..1 of the terrain's height range.
        float forestRise = biome.terrainRoughness / Mathf.Max(data.size.y, 0.01f);
        float meadowRise = biome.meadowRoughness / Mathf.Max(data.size.y, 0.01f);
        float cell = data.size.x / (res - 1);

        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float wx = x * cell;
                float wz = z * cell;

                // Forest: broad hills, with a finer layer on top.
                float broad = Noise01(wx * hillScale, wz * hillScale);
                float fine = Noise01(wx * hillScale * 3f + 50f, wz * hillScale * 3f + 50f);
                float forest = (broad * 0.75f + fine * 0.25f) * forestRise;

                // Meadow: a slower, gentler noise.
                float meadow = Noise01(wx * hillScale * 0.5f + 200f, wz * hillScale * 0.5f + 200f) * meadowRise;

                float u = x / (float)(res - 1);
                heights[z, x] = Mathf.Lerp(forest, meadow, MeadowWeight(u));
            }
        }

        data.SetHeights(0, 0, heights);
    }

    // ------------------------------------------------------------------
    //  GROUND COLOUR: soil, moss, and meadow grass
    // ------------------------------------------------------------------

    private void ApplyGround(TerrainData data)
    {
        // Layer 0 is the soil, layer 1 the moss, layer 2 the meadow grass.
        // Each is one flat colour.
        TerrainLayer soil = MakeLayer(biome.groundColor);
        TerrainLayer moss = MakeLayer(biome.mossColour);
        TerrainLayer meadow = MakeLayer(biome.meadowColour);
        data.terrainLayers = new TerrainLayer[] { soil, moss, meadow };

        // The layers must be set before the alphamaps, so Unity knows how many there are.
        ApplyAlphamaps(data);
    }

    private TerrainLayer MakeLayer(Color colour)
    {
        // A 4x4 texture of one colour. Generated, not painted.
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = colour;
        }
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        generatedTextures.Add(tex);

        return new TerrainLayer
        {
            diffuseTexture = tex,
            tileSize = new Vector2(10f, 10f)
        };
    }

    private void ApplyAlphamaps(TerrainData data)
    {
        int res = data.alphamapResolution;
        float cell = data.size.x / (res - 1);

        // Moss where the noise is above the threshold. The edge blends softly over 0.1.
        float threshold = 1f - biome.mossCoverage;
        float[,,] map = new float[res, res, 3];

        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float u = x / (float)(res - 1);
                float meadow = MeadowWeight(u);

                // Moss only exists in the forest.
                float n = Noise01(x * cell * biome.mossScale + 100f, z * cell * biome.mossScale + 100f);
                float mossAmount = Mathf.SmoothStep(0f, 1f, (n - threshold) / 0.1f);

                float forest = 1f - meadow;
                map[z, x, 0] = forest * (1f - mossAmount);  // soil
                map[z, x, 1] = forest * mossAmount;         // moss
                map[z, x, 2] = meadow;                      // meadow grass
            }
        }

        data.SetAlphamaps(0, 0, map);
    }

    // ------------------------------------------------------------------
    //  FOG
    // ------------------------------------------------------------------

    private void ApplyFog()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = biome.hazeDensity;
        RenderSettings.fogColor = biome.ambientTint;
    }

    // ------------------------------------------------------------------
    //  HELPERS
    // ------------------------------------------------------------------

    /// <summary>
    /// Perlin noise stretched to fill 0..1. Plain Perlin only reaches about 0.2..0.8,
    /// so without this the hills and moss would be much flatter than the settings suggest.
    /// </summary>
    private static float Noise01(float x, float y)
    {
        return Mathf.Clamp01((Mathf.PerlinNoise(x, y) - 0.2f) / 0.6f);
    }
}
