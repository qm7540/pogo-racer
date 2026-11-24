using UnityEngine;

// Remembers the furthest checkpoint reached, so RespawnController knows where to respawn.
public class WaypointTracker : MonoBehaviour
{
    public Waypoint LastWaypoint { get; private set; }

    public void OnReached(Waypoint wp)
    {
        if (LastWaypoint == null || wp.index > LastWaypoint.index)
            LastWaypoint = wp;
    }

    public void Clear() => LastWaypoint = null;
}
