using System.Collections.Generic;
using UnityEngine;

// Damages anything with Health standing inside the trigger.
public class HazardZone : MonoBehaviour
{
    public float damagePerSecond = 50f;
    public float tickInterval = 0.25f;

    // tracked per entity, otherwise two players in the zone would share one timer
    // and only whoever was checked first would take damage each tick
    readonly Dictionary<Health, float> lastTick = new();

    void OnTriggerStay2D(Collider2D other)
    {
        var health = other.GetComponentInParent<Health>();
        if (health == null) return;

        if (lastTick.TryGetValue(health, out float last) && Time.time - last < tickInterval)
            return;

        health.Damage(damagePerSecond * tickInterval);
        lastTick[health] = Time.time;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var health = other.GetComponentInParent<Health>();
        if (health != null) lastTick.Remove(health);
    }
}
