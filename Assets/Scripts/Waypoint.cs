using System.Collections.Generic;
using UnityEngine;

// Respawn checkpoint. Reaching one updates the entity's WaypointTracker.
public class Waypoint : MonoBehaviour
{
    public int index;

    // self-registering, sorted by index
    public static readonly List<Waypoint> All = new List<Waypoint>();
    void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        All.Sort((a, b) => a.index.CompareTo(b.index));
    }

    void OnDisable() => All.Remove(this);

    void OnTriggerEnter2D(Collider2D other)
    {
        var tracker = other.GetComponentInParent<WaypointTracker>();

        if (tracker != null)
            tracker.OnReached(this);
    }

    public Vector3 SpawnPosition
    {
        get
        {
            var col = GetComponent<BoxCollider2D>();

            return col != null
                ? transform.position + (Vector3)(col.offset)
                : transform.position;
        }
    }

    void OnDrawGizmos()
    {
        var col = GetComponent<BoxCollider2D>();
        Vector3 centre = col != null
            ? transform.position + (Vector3)(col.offset)
            : transform.position + Vector3.up * 20f;
        Vector3 size = col != null
            ? new Vector3(col.size.x, col.size.y, 1f)
            : new Vector3(15f, 40f, 1f);

        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.25f);
        Gizmos.DrawCube(centre, size);
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
        Gizmos.DrawWireCube(centre, size);
        Gizmos.DrawSphere(centre, 1.2f);
    }
}
