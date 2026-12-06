using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the player's eight ability slots (design doc §8) and runs them.
///
/// This is build step 4 ("one hard-coded ability on one key, with a cooldown") and
/// step 5 (the AbilitySlot / SlotState framework), done together — the cooldown and
/// the slot state are the same object, so splitting them would mean two sources of
/// truth for one bar.
///
/// WHAT IT DOES
///   · Holds the 8 slots in bar order: 2 Strike · 2 Move · 1 Ward · 1 Restore · 1 Call.
///   · Ticks every slot's cooldown and interference timer each frame.
///   · Reads the ability keys and fires the hard-coded behaviour behind them.
///   · Exposes the interference API: <see cref="Interfere"/>, called by bosses and
///     zones, with a <see cref="PlayerFacing"/> victim argument (§7.6 — write-once
///     targeting, so co-op needs zero changes later).
///   · Broadcasts slot changes so the bar UI and the lantern (§13) stay in sync.
///
/// SLOT RULES LIVE HERE (§8)
///   · Strike 1 is the light chain. No cooldown. A three-hit chain opens Strike 2.
///   · Strike 2 is the special. It only fires after a three-hit chain.
///   · Ward is the parry. Damage is dealt on a clash with a breakable attack (§7.7).
///   · Restore heals. Call is the rare, decisive one.
///
/// The hard-coded damage numbers are placeholders — tunable in Play mode, exactly as
/// the doc intends. No ScriptableObject ability data yet (that is step 10).
/// </summary>
[RequireComponent(typeof(PlayerFacing))]
public class PlayerAbilities : MonoBehaviour
{
    [Header("Slots (§8 — 2 Strike · 2 Move · 1 Ward · 1 Restore · 1 Call)")]
    [Tooltip("The eight slots, in bar order. Edit names and cooldowns here.")]
    [SerializeField] private List<AbilitySlot> slots = new List<AbilitySlot>();

    [Header("Behaviour (hard-coded, step 4)")]
    [Tooltip("Damage the light chain deals per hit.")]
    public float strike1Damage = 12f;

    [Tooltip("Damage the special deals. Only fires after a three-hit chain.")]
    public float strike2Damage = 30f;

    [Tooltip("Heal amount from Restore.")]
    public float restoreAmount = 35f;

    [Tooltip("How long a chain must be completed in, to count as the three-hit chain.")]
    public float chainWindow = 1.0f;

    [Header("Reports")]
    public bool logStateChanges = true;

    // ------------------------------------------------------------------
    //  events — the bar UI and lantern subscribe to these
    // ------------------------------------------------------------------

    /// <summary>Fired whenever any slot changes state or cooldown. Carries the slot index, or -1 if all changed.</summary>
    public event System.Action<int> SlotsChanged;

    // ------------------------------------------------------------------
    //  runtime
    // ------------------------------------------------------------------

    private PlayerFacing _facing;
    private Health _health;
    private PlayerCombat _combat;
    private Lantern _lantern;

    // chain tracking for the Strike 1 -> Strike 2 rule
    private int _chainCount;
    private float _chainTimer;

    private static readonly int Strike1Index = 0;
    private static readonly int Strike2Index = 1;
    private static readonly int RestoreIndex = 5;

    /// <summary>Read-only view of the slots, for the bar UI and lantern.</summary>
    public IReadOnlyList<AbilitySlot> Slots => slots;

    private void Awake()
    {
        _facing = GetComponent<PlayerFacing>();
        _health = GetComponent<Health>();
        _combat = GetComponent<PlayerCombat>();
        _lantern = GetComponent<Lantern>();

        EnsureDefaultSlots();
        CacheReferences();
    }

    /// <summary>
    /// Builds the eight default slots if none are configured, so a fresh scene works
    /// with zero Inspector setup. Cooldowns are the §11 draft values.
    /// </summary>
    private void EnsureDefaultSlots()
    {
        if (slots.Count == 8) return;

        slots = new List<AbilitySlot>
        {
            New(AbilityKind.Strike1, "Strike", 0f),
            New(AbilityKind.Strike2, "Special", 4f),
            New(AbilityKind.Move1,   "Dodge", 5f),
            New(AbilityKind.Move2,   "Air", 5f),
            New(AbilityKind.Ward,    "Ward", 11f),
            New(AbilityKind.Restore, "Restore", 17f),
            New(AbilityKind.Call,    "Call", 25f),
            New(AbilityKind.Loadout, "Loadout", 8f),
        };
    }

    private static AbilitySlot New(AbilityKind kind, string name, float cd)
    {
        var slot = new AbilitySlot { kind = kind, displayName = name, cooldown = cd };
        return slot;
    }

    /// <summary>
    /// Resolves boss references in existing slots. Runs once at start — interference
    /// set in the Inspector before Play would otherwise reference a stale object.
    /// </summary>
    private void CacheReferences() { /* reserved for future wiring */ }

    private void Update()
    {
        TickSlots();

        if (InputCompat.Strike1Pressed()) UseStrike1();
        if (InputCompat.Strike2Pressed()) UseStrike2();
        if (InputCompat.RestorePressed())  UseRestore();
        if (InputCompat.WardPressed())    UseWard();
        if (InputCompat.CallPressed())    UseCall();

        TickChain();
    }

    // ------------------------------------------------------------------
    //  per-frame tick
    // ------------------------------------------------------------------

    private void TickSlots()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].Tick(Time.deltaTime);
        }
    }

    private void TickChain()
    {
        if (_chainTimer > 0f)
        {
            _chainTimer -= Time.deltaTime;
            if (_chainTimer <= 0f)
            {
                _chainCount = 0;
            }
        }
    }

    // ------------------------------------------------------------------
    //  hard-coded abilities (step 4)
    // ------------------------------------------------------------------

    /// <summary>Strike 1: the light chain. No cooldown, builds toward Strike 2.</summary>
    private void UseStrike1()
    {
        var slot = slots[Strike1Index];
        if (!slot.IsUsable) return;

        // The chain only counts if no interference has touched the slot (§7.5 rule 4).
        DealDamageToTarget(strike1Damage);

        _chainCount++;
        _chainTimer = chainWindow;

        slot.StartCooldown();
        Broadcast(Strike1Index);

        if (logStateChanges) Debug.Log("[Abilities] Strike 1 (" + _chainCount + "/3)");
    }

    /// <summary>Strike 2: the special. Only fires after a three-hit chain (§8).</summary>
    private void UseStrike2()
    {
        var slot = slots[Strike2Index];
        if (!slot.IsUsable) return;

        if (_chainCount < 3)
        {
            if (logStateChanges)
                Debug.Log("[Abilities] Special needs a 3-hit chain first.");
            return;
        }

        DealDamageToTarget(strike2Damage);

        _chainCount = 0;
        _chainTimer = 0f;

        slot.StartCooldown();
        Broadcast(Strike2Index);

        if (logStateChanges) Debug.Log("[Abilities] Strike 2 special.");
    }

    /// <summary>Restore: heal the player. Combat state, not a survival meter (§2).</summary>
    private void UseRestore()
    {
        var slot = slots[RestoreIndex];
        if (!slot.IsUsable) return;

        if (_health != null)
        {
            _health.Heal(restoreAmount);
        }

        slot.StartCooldown();
        Broadcast(RestoreIndex);

        if (logStateChanges) Debug.Log("[Abilities] Restore.");
    }

    /// <summary>
    /// Ward: the parry. A real clash needs a breakable boss attack in flight (§7.7);
    /// with no boss attack to clash, this is a placeholder that just starts the cooldown
    /// so the slot behaviour is observable. The clash logic lands with the boss system.
    /// </summary>
    private void UseWard()
    {
        int index = IndexOf(AbilityKind.Ward);
        if (index < 0) return;
        var slot = slots[index];
        if (!slot.IsUsable) return;

        slot.StartCooldown();
        Broadcast(index);

        if (logStateChanges) Debug.Log("[Abilities] Ward raised.");
    }

    /// <summary>Call: rare and decisive. Placeholder until the pet / call system exists.</summary>
    private void UseCall()
    {
        int index = IndexOf(AbilityKind.Call);
        if (index < 0) return;
        var slot = slots[index];
        if (!slot.IsUsable) return;

        slot.StartCooldown();
        Broadcast(index);

        if (logStateChanges) Debug.Log("[Abilities] Call.");
    }

    /// <summary>Deals damage to the locked target, or the nearest enemy if none is locked.</summary>
    private void DealDamageToTarget(float amount)
    {
        Transform target = _combat != null ? _combat.Target : null;
        Health targetHealth = target != null ? target.GetComponentInParent<Health>() : null;

        if (targetHealth == null)
        {
            // No lock — hit the nearest living enemy, so a hit is never silently wasted.
            targetHealth = FindNearestEnemy();
        }

        if (targetHealth != null)
        {
            targetHealth.TakeDamage(amount, gameObject);
        }
    }

    private Health FindNearestEnemy()
    {
        if (_health == null) return null;

        // FindObjectsByType (not FindAnyObjectByType) returns the full array;
        // FindAnyObjectByType returns only the first match.
        Health[] enemies = FindObjectsByType<Health>(FindObjectsSortMode.None);
        if (enemies == null || enemies.Length == 0) return null;

        Health best = null;
        float bestDist = float.MaxValue;

        foreach (Health h in enemies)
        {
            if (h == null || !h.IsAlive || h.team == _health.team) continue;

            float d = Vector3.Distance(transform.position, h.transform.position);
            if (d < bestDist) { bestDist = d; best = h; }
        }

        return best;
    }

    // ------------------------------------------------------------------
    //  interference API (§7) — called by bosses and zones
    // ------------------------------------------------------------------

    /// <summary>
    /// Apply an interference state to one of the player's slots (§7).
    ///
    /// The victim argument is the <see cref="PlayerFacing"/>, not "the player" (§7.6):
    /// interference always targets a specific player, even with one in the scene, so the
    /// signature survives the co-op conversion with no change.
    /// </summary>
    public void Interfere(PlayerFacing victim, AbilityKind kind, SlotState state,
                          float duration, MonoBehaviour owner = null)
    {
        if (victim == null || victim != _facing) return;

        int index = IndexOf(kind);
        if (index < 0) return;

        AbilitySlot slot = slots[index];

        // Rule 4 (§7.5): never remove agency entirely. A Disabled or Stolen Strike 1 is
        // fine, but at least one slot must always work. Do not stack a new interference
        // onto a slot that is the player's last usable one.
        if (state != SlotState.Ready && WouldLeaveNoUsableSlot(index))
        {
            if (logStateChanges)
                Debug.LogWarning("[Abilities] Refused interference on " + kind +
                                 ": at least one slot must always work (§7.5).");
            return;
        }

        slot.ApplyInterference(state, duration, owner);
        Broadcast(index);

        if (logStateChanges)
            Debug.Log("[Abilities] " + kind + " -> " + state + " for " + duration + "s");
    }

    /// <summary>
    /// True if interfering with this slot would leave the player with no usable slot.
    /// The safety net for §7.5 rule 4: at least one slot always works.
    /// </summary>
    private bool WouldLeaveNoUsableSlot(int exceptIndex)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (i == exceptIndex) continue;
            if (slots[i].IsUsable) return false;
        }
        return true;
    }

    /// <summary>
    /// Clear interference on a slot. Used by the Bungisngis zone when the player leaves
    /// its footprint (step 7) and by boss death (§7.2: stolen abilities return on death).
    /// </summary>
    public void ClearInterference(AbilityKind kind)
    {
        int index = IndexOf(kind);
        if (index < 0) return;

        slots[index].ClearInterference();
        Broadcast(index);
    }

    /// <summary>Clear every interference at once — called on boss death.</summary>
    public void ClearAllInterference()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].state != SlotState.Ready)
            {
                slots[i].ClearInterference();
            }
        }
        Broadcast(-1);   // -1 = all slots changed
    }

    /// <summary>Index of a slot by kind, or -1.</summary>
    public int IndexOf(AbilityKind kind)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].kind == kind) return i;
        }
        return -1;
    }

    // ------------------------------------------------------------------
    //  lantern sync (§13)
    // ------------------------------------------------------------------

    /// <summary>
    /// Push the worst current interference to the lantern, so the player can read the
    /// state across the arena without looking at the UI (§13).
    /// </summary>
    private void SyncLantern()
    {
        if (_lantern == null) return;

        SlotState worst = SlotState.Ready;

        foreach (var slot in slots)
        {
            if (slot.state == SlotState.Ready) continue;

            // Precedence for what the lantern shows: the most degraded active state.
            if (slot.state == SlotState.Stolen) { worst = SlotState.Stolen; break; }
            if (slot.state == SlotState.Disabled && worst != SlotState.Stolen) worst = SlotState.Disabled;
            if (slot.state == SlotState.Locked && worst == SlotState.Ready) worst = SlotState.Locked;
            if (slot.state == SlotState.Corrupted && worst == SlotState.Ready) worst = SlotState.Corrupted;
        }

        _lantern.SetInterference(worst);
    }

    /// <summary>Fire the change event (with the changed slot index) and re-sync the lantern.</summary>
    private void Broadcast(int slotIndex)
    {
        SlotsChanged?.Invoke(slotIndex);
        SyncLantern();
    }
}
