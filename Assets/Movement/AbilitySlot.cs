using UnityEngine;

/// <summary>
/// One slot of the ability bar (design doc §8). The bar holds eight of these.
///
/// A slot carries two independent timers:
///   · the ability's own <b>cooldown</b> (§11) — time you must wait before you can use it again.
///   · the <b>interference</b> timer (§7) — time a boss has disabled / stolen / locked /
///     corrupted the slot. This is the field the doc names `remaining` / `total`.
///
/// They are separate on purpose. Cooldown is the cost of using an ability; interference
/// is the cost of a fight. A slot can be on cooldown while Ready, or Ready-and-usable
/// while disabled. Mixing them would make the bar lie about which state you are in.
///
/// The enum and the visual rules live here so the bar UI and the lantern state display
/// (§13) read the same source of truth.
/// </summary>

/// <summary>The four interference families plus the normal ready state (§7, §8).</summary>
public enum SlotState
{
    /// <summary>Usable now, or on its own cooldown.</summary>
    Ready,
    /// <summary>Family 1 — Disable. The slot is quiet until the timer ends (§7.1).</summary>
    Disabled,
    /// <summary>Family 2 — Steal. The ability is being used by a boss (§7.2).</summary>
    Stolen,
    /// <summary>Family 3 — Lock. The slot is pinned until a condition releases it (§7.3).</summary>
    Locked,
    /// <summary>Family 4 — Corrupt. The ability still works but does the wrong thing (§7.4).</summary>
    Corrupted
}

/// <summary>
/// What the eight slots are (§8): 2 Strike · 2 Move · 1 Ward · 1 Restore · 1 Call.
/// Order in the bar matters — it is the read order at a glance.
/// </summary>
public enum AbilityKind
{
    Strike1,      // the light chain — no cooldown, opens the special
    Strike2,      // the special — opens after a three-hit chain
    Move1,        // ground dodge
    Move2,        // air dodge
    Ward,         // the parry — clashes with breakable attacks
    Restore,      // heal
    Call,         // rare, decisive
    // Eighth slot is reserved for the loadout special chosen at a campfire (§8, "Loadout").
    Loadout
}

/// <summary>
/// One ability slot: its identity, its cooldown, and its interference state.
/// A plain serializable class so the Inspector can lay out all eight at once.
/// </summary>
[System.Serializable]
public class AbilitySlot
{
    public AbilityKind kind;

    [Tooltip("Shown under the icon. Keep it short — it is read at a glance in the dark.")]
    public string displayName = "Slot";

    [Tooltip("Total cooldown in seconds. 0 = no cooldown (the Strike 1 chain, §11).")]
    public float cooldown = 0f;

    [Header("Interference (§7, §8)")]
    public SlotState state = SlotState.Ready;

    [Tooltip("Time left on the active interference. 0 when the slot is Ready.")]
    public float remaining;

    [Tooltip("The full duration of the current interference. Set when the state changes.")]
    public float total;

    [Tooltip("The boss that owns this interference, for the Stolen thread (§8). " +
             "Null unless a boss stole or locked the slot.")]
    public MonoBehaviour owner;

    /// <summary>True when the player can press the key and the ability will fire.</summary>
    public bool IsUsable => state == SlotState.Ready && cooldownRemaining <= 0f;

    /// <summary>Cooldown time left. The bar draws this as a radial sweep.</summary>
    [SerializeField] private float cooldownRemaining;

    /// <summary>Fraction of the cooldown left, 0..1. 0 when there is no cooldown.</summary>
    public float CooldownFraction =>
        cooldown > 0f ? Mathf.Clamp01(cooldownRemaining / cooldown) : 0f;

    /// <summary>Fraction of the interference left, 0..1. 0 when Ready.</summary>
    public float InterferenceFraction =>
        total > 0f ? Mathf.Clamp01(remaining / total) : 0f;

    /// <summary>
    /// Mark the slot as interfered with. Sets the state, starts the timer, and records
    /// the owning boss so the bar can draw the Stolen thread back to it (§8).
    /// </summary>
    public void ApplyInterference(SlotState newState, float duration, MonoBehaviour owner = null)
    {
        state = newState;
        total = Mathf.Max(0f, duration);
        remaining = total;
        this.owner = owner;
    }

    /// <summary>End any interference and return the slot to Ready.</summary>
    public void ClearInterference()
    {
        state = SlotState.Ready;
        remaining = 0f;
        total = 0f;
        owner = null;
    }

    /// <summary>Advance both timers by one frame. Called by PlayerAbilities.</summary>
    public void Tick(float dt)
    {
        if (cooldownRemaining > 0f)
        {
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);
        }

        if (state != SlotState.Ready && remaining > 0f)
        {
            remaining -= dt;

            // Timer expired: the interference is over. Stolen abilities return on a timer (§7.2).
            if (remaining <= 0f)
            {
                ClearInterference();
            }
        }
    }

    /// <summary>Start the cooldown. Called when the ability is used (§11).</summary>
    public void StartCooldown()
    {
        if (cooldown > 0f)
        {
            cooldownRemaining = cooldown;
        }
    }
}
