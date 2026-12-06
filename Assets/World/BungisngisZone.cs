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
///   · A trigger collider marks the footprint. The player entering it suppresses
///     their slots; leaving it restores them.
///   · Suppression targets the <see cref="PlayerAbilities"/> directly through the
///     <c>Interfere(PlayerFacing, ...)</c> signature (§7.6), so co-op needs no change.
///   · It suppresses EVERY slot the player owns — that is the point of Bungisngis.
///     The §7.5 rule ("at least one slot always works") is enforced inside
///     <see cref="PlayerAbilities.Interfere"/>: if the last usable slot would be
///     suppressed, the call is refused, so the player is never fully stripped.
///
/// SETUP
///   Add to any GameObject. It adds a sphere trigger you can size in the Inspector.
///   Press Play, walk into the zone, and watch the ability bar go quiet.
/// </summary>
[RequireComponent(typeof(Collider))]
public class BungisngisZone : MonoBehaviour
{
    [Header("Suppression")]
    [Tooltip("How long suppression lasts once the player is inside. 0 = stays suppressed " +
             "while inside (the Bungisngis 'place', not a timer). Re-applied each frame inside.")]
    public float suppressDuration = 0f;

    [Tooltip("Report slot changes to the console.")]
    public bool logChanges = true;

    private Collider _collider;
    private PlayerAbilities _abilities;
    private bool _inside;

    private void Awake()
    {
        _collider = GetComponent<Collider>();
        _collider.isTrigger = true;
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
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.25f);
        Gizmos.DrawSphere(transform.position, _collider != null ? _collider.bounds.extents.x : 5f);

        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, _collider != null ? _collider.bounds.extents.x : 5f);
    }
}
