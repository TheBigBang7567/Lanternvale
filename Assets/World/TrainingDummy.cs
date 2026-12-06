using UnityEngine;

/// <summary>
/// A red cube enemy for testing combat (design doc §17).
///
/// This exists so the ability loop can be exercised before real boss art and AI land:
/// lock-on acquires it, Strike 1 and Strike 2 damage it, and it respawns when killed
/// so you can test the chain and the cooldown without restarting Play.
///
/// It carries <see cref="Health"/> on the Enemy team, which is exactly what
/// <see cref="PlayerCombat"/> looks for to lock onto and what <see cref="PlayerAbilities"/>
/// looks for to damage. It has no interference of its own — that is the boss system's job.
///
/// SETUP
///   Add to an empty GameObject, give it a Collider (one is added automatically),
///   set maxHealth, and press Play. Lock on with Tab and strike with J / K.
/// </summary>
public class TrainingDummy : MonoBehaviour
{
    [Header("Combat")]
    [Tooltip("Health pool. Drops to zero on a killing blow, then respawns.")]
    public float maxHealth = 100f;

    [Tooltip("Seconds after death before the dummy respawns at full health.")]
    public float respawnTime = 3f;

    [Tooltip("Colour of the dummy body. Red, so it reads as an enemy at a glance.")]
    public Color bodyColour = new Color(0.70f, 0.22f, 0.22f, 1f);

    [Header("Look")]
    [Tooltip("Height of the dummy in metres.")]
    public float height = 1.6f;

    [Tooltip("Width of the dummy in metres.")]
    public float width = 1.0f;

    private Health _health;
    private Renderer _renderer;
    private float _respawnTimer;
    private Vector3 _spawnPosition;
    private Quaternion _spawnRotation;

    private void Awake()
    {
        _spawnPosition = transform.position;
        _spawnRotation = transform.rotation;

        // The body: a flat-coloured box. No mesh, no texture (art lock §20).
        BuildBody();

        _health = GetComponent<Health>();
        if (_health == null)
        {
            _health = gameObject.AddComponent<Health>();
        }

        _health.team = Health.Team.Enemy;
        _health.maxHealth = maxHealth;
        _health.ResetHealth();

        // Respawn when killed.
        _health.Died += OnDied;
    }

    private void BuildBody()
    {
        // Build the collider at runtime, sized to the dummy, so lock-on's OverlapSphere
        // and line-of-sight work. Sized to the body rather than left at the 1×1×1 default
        // a plain AddComponent<BoxCollider>() would produce.
        if (GetComponent<Collider>() == null)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = new Vector3(width, height, width);
        }

        if (GetComponent<Renderer>() == null)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            body.transform.localScale = new Vector3(width, height, width);

            var col = body.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")
                                   ?? Shader.Find("Standard"));
            mat.color = bodyColour;
            body.GetComponent<Renderer>().sharedMaterial = mat;
        }

        _renderer = GetComponentInChildren<Renderer>(true);
    }

    private void OnDied(GameObject source)
    {
        _respawnTimer = respawnTime;

        if (_renderer != null)
        {
            _renderer.enabled = false;
        }

        if (GetComponent<Collider>() != null)
        {
            GetComponent<Collider>().enabled = false;
        }

        Debug.Log("[Dummy] Downed by " + (source != null ? source.name : "unknown") +
                  ". Respawning in " + respawnTime + "s.");
    }

    private void Update()
    {
        if (_respawnTimer > 0f)
        {
            _respawnTimer -= Time.deltaTime;

            if (_respawnTimer <= 0f)
            {
                Respawn();
            }
        }
    }

    private void Respawn()
    {
        transform.position = _spawnPosition;
        transform.rotation = _spawnRotation;

        _health.ResetHealth();

        if (_renderer != null)
        {
            _renderer.enabled = true;
        }

        if (GetComponent<Collider>() != null)
        {
            GetComponent<Collider>().enabled = true;
        }

        Debug.Log("[Dummy] Respawned at full health.");
    }
}
