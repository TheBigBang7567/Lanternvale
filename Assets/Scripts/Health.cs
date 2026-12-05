using UnityEngine;

/// <summary>
/// Minimal health for anything that fights: the pet, enemies, and (optionally) the player.
///
/// Teams matter because a pet needs to know what to bite. Put this on every combatant
/// and set Team accordingly. A pet attacks anything whose team differs from its own.
/// </summary>
public class Health : MonoBehaviour
{
    public enum Team { Player, Enemy }

    [Header("Team")]
    [Tooltip("A pet attacks anything whose team is different from its own.")]
    public Team team = Team.Enemy;

    [Header("Health")]
    public float maxHealth = 100f;

    [Tooltip("Read-only at runtime. Shown so you can watch it in the Inspector.")]
    [SerializeField] private float health = 100f;

    public float Current => health;
    public float Max => maxHealth;
    public float Fraction => maxHealth <= 0f ? 0f : Mathf.Clamp01(health / maxHealth);
    public bool IsAlive => health > 0f;

    /// <summary>current, max — fired on every change.</summary>
    public event System.Action<float, float> Changed;

    /// <summary>Fired once when health reaches zero. Passes whoever dealt the killing blow.</summary>
    public event System.Action<GameObject> Died;

    private void Awake()
    {
        if (health <= 0f) health = maxHealth;
    }

    public void TakeDamage(float amount, GameObject source = null)
    {
        if (!IsAlive || amount <= 0f) return;

        health = Mathf.Max(0f, health - amount);
        Changed?.Invoke(health, maxHealth);

        if (health <= 0f)
        {
            Died?.Invoke(source);
            OnDeath(source);
        }
    }

    public void Heal(float amount)
    {
        if (amount <= 0f) return;
        health = Mathf.Min(maxHealth, health + amount);
        Changed?.Invoke(health, maxHealth);
    }

    /// <summary>Full reset — used when reviving a pet or respawning a dummy.</summary>
    public void ResetHealth()
    {
        health = maxHealth;
        Changed?.Invoke(health, maxHealth);
    }

    /// <summary>Override in a subclass to react to death (respawn, drop loot, and so on).</summary>
    protected virtual void OnDeath(GameObject source) { }

    private void OnValidate()
    {
        // Keep the Inspector honest when you drag Max Health around.
        health = Mathf.Clamp(health, 0f, maxHealth);
    }
}
