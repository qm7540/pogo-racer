using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHealth = 100f;

    public float HealthFraction => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

    public static event System.Action<GameObject> OnEntityDied;

    float currentHealth;
    bool isDead;

    void Start()
    {
        currentHealth = maxHealth;
    }

    public void Damage(float dmg)
    {
        if (isDead) return;

        currentHealth -= dmg;
        if (currentHealth <= 0f)
            Die();
    }

    public void Die()
    {
        if (isDead) return;
        currentHealth = 0f;
        isDead = true;

        OnEntityDied?.Invoke(gameObject);

        // the human player loses their combo on death, bots keep theirs
        if (GetComponent<AIControl>() == null)
            GetComponent<PlayerControl>()?.ResetCombo();

        var rb = GetComponent<Rigidbody2D>();
        GetComponent<RagdollController>()?.Activate(rb != null ? rb.linearVelocity : Vector2.zero);
    }

    public void SetMaxHealth()
    {
        currentHealth = maxHealth;
        isDead = false;
    }
}
