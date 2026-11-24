using UnityEngine;

// Instant death on entry (the player then respawns).
public class WaterZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        var health = other.GetComponentInParent<Health>();
        if (health != null)
            health.Die();
    }
}
