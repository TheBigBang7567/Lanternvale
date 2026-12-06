using UnityEngine;

/// <summary>
/// Bungisngis suppression zone (design doc §9.2, build step 7).
///
/// This is the cheapest real boss and the first time the actual game concept runs.
/// Its interference is a <i>place</i>, not a timer or a relationship: every slot the
/// player tries to use inside the footprint goes inert (§9.2 — "not a timer: a place").
/// The step itself is the mechanic; the giant is just the shape that carries it.
///
/// HOW IT WORKS
///   · A sphere trigger — built at runtime in Awake, like the rest of the zone — marks
///     the footprint. The player entering it suppresses their slots; leaving restores.
///   · Suppression targets the <see cref="PlayerAbilities"/> directly through the
///     <c>Interfere(PlayerFacing, ...)</c> signature (§7.6), so co-op needs no change.
///   · It suppresses EVERY slot the player owns — that is the point of Bungisngis.
///     The §7.5 rule ("at least one slot always works") is enforced inside
///     <see cref="PlayerAbilities.Interfere"/>: if the last usable slot would be
///     suppressed, the call is refused, so the player is never fully stripped.
///
/// The collider is built at runtime rather than placed in the scene, for the same
/// reason the tree, the lantern and the dummy body are: the zone's shape is data
/// driven, and a hand-placed collider would drift out of sync with the footprint.
///
/// SETUP
///   Add this component to any empty GameObject and press Play. It adds its own
///   sphere trigger, sized by the fields below.
/// </summary>
public class BungisngisZone : MonoBehaviour
{
    [Header("Footprint")]
    [Tooltip("Radius of the suppression footprint, in metres.")]
    public float footprintRadius = 5f;

    [Tooltip("Height of the footprint centre above the ground, in metres.")]
    public float footprintHeight = 2.5f;

    [Header("Suppression")]
    [Tooltip("How long suppression lasts once the player is inside. 0 = stays suppressed " +
             "while inside (the Bungisngis 'place', not a timer). Re-applied each frame inside.")]
    public float suppressDuration = 0f;

    [Tooltip("Report slot changes to the console.")]
    public bool logChanges = true;

    private SphereCollider _collider;
    private PlayerAbilities _abilities;
    private bool _inside;

    private void Awake()
    {
        // Build the footprint trigger at runtime. No hand-placed collider in the scene,
        // so there is no serialized type to mismatch.
        _collider = gameObject.AddComponent<SphereCollider>();
        _collider.isTrigger = true;
        _collider.radius = footprintRadius;
        _collider.center = new Vector3(0f, footprintHeight, 0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        var abilities = other.GetComponent<PlayerAbilities>();
        if (abilities == null) return;

        _abilities = abilities;
        _inside = true;

        Suppress();
    }

    private void OnTriggerStay(Collider other)
    {
        // Re-apply each frame so a long stay keeps the slots suppressed (§9.2 "a place").
        // With suppressDuration > 0 the slots would otherwise expire mid-stay.
        if (_inside && _abilities != null && other.GetComponent<PlayerAbilities>() != null)
        {
            Suppress();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerAbilities>() == null) return;

        _inside = false;

        // Leaving the footprint releases every slot (§9.2).
        _abilities.ClearAllInterference();

        if (logChanges) Debug.Log("[Bungisngis] Left the footprint. Slots restored.");
    }

    /// <summary>Suppress every slot the player has.</summary>
    private void Suppress()
    {
        var slots = _abilities.Slots;
        for (int i = 0; i < slots.Count; i++)
        {
            AbilityKind kind = slots[i].kind;

            // Re-apply only if the slot is not already suppressed by us, to avoid spamming
            // the change event every frame.
            if (slots[i].state == SlotState.Disabled) continue;

            _abilities.Interfere(
                _abilities.GetComponent<PlayerFacing>(),
                kind,
                SlotState.Disabled,
                suppressDuration,
                this);
        }

        if (logChanges && !_inside) Debug.Log("[Bungisngis] Footprint entered. Slots suppressed.");
    }

    private void OnDrawGizmosSelected()
    {
        // The footprint, so the zone is readable in the Scene view before Play.
        // Drawn from the collider's actual centre so it matches the trigger exactly.
        Vector3 centre = transform.position + Vector3.up * footprintHeight;

        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.25f);
        Gizmos.DrawSphere(centre, footprintRadius);

        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(centre, footprintRadius);
    }
}
