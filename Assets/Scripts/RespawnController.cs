using System.Collections;
using UnityEngine;

public class RespawnController : MonoBehaviour
{
    [SerializeField] float respawnDelay = 2.5f;
    public int playerIndex;

    public void TriggerRespawn()
    {
        StartCoroutine(DoRespawn());
    }

    IEnumerator DoRespawn()
    {
        yield return new WaitForSeconds(respawnDelay);

        // last checkpoint if there is one, otherwise this player's spawn point
        var tracker = GetComponent<WaypointTracker>();
        if (tracker != null && tracker.LastWaypoint != null)
        {
            transform.position = tracker.LastWaypoint.SpawnPosition;
        }
        else
        {
            var spawnPoints = FindObjectsByType<PlayerSpawnPoint>(FindObjectsSortMode.None);
            foreach (var sp in spawnPoints)
            {
                if (sp.playerIndex == playerIndex)
                {
                    transform.position = sp.transform.position;
                    break;
                }
            }
        }

        // zero velocity before syncing or the player drifts after the teleport
        var rb = GetComponent<Rigidbody2D>();

        if (rb != null) rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        PushOutOfGround();
        GetComponent<Health>()?.SetMaxHealth();
        var ragdoll = GetComponent<RagdollController>();

        if (ragdoll != null)
            ragdoll.ResetForRespawn();

        RagdollController.SetSpritesVisible(transform, true);

        var pc = GetComponent<PlayerControl>();

        if (pc != null)
        {
            pc.enabled = true;
            pc.RecoverFromWipeout();
        }

        var wh = GetComponent<WeaponHolder>();

        if (wh != null) wh.enabled = true;
        GetComponent<AIControl>()?.ResetProgress();
    }

    // respawn points can overlap terrain, so nudge the player out of anything solid
    void PushOutOfGround()
    {
        var col = GetComponent<Collider2D>();
        if (col == null) return;
        var filter = new ContactFilter2D();
        filter.useTriggers = false;
        var overlaps = new Collider2D[8];

        // a few passes in case of overlapping colliders
        for (int pass = 0; pass < 8; pass++)
        {
            int count = col.Overlap(filter, overlaps);
            if (count == 0) break;
            bool moved = false;

            for (int i = 0; i < count; i++)
            {
                if (overlaps[i] == null || overlaps[i].gameObject == gameObject) continue;
                var dist = col.Distance(overlaps[i]);
                if (!dist.isOverlapped) continue;
                Vector2 sep = dist.normal * (-dist.distance);
                // push straight up if possible, otherwise along the separation normal

                if (sep.y > 0f)
                    transform.position += new Vector3(0f, sep.y, 0f);
                else
                    transform.position += (Vector3)sep;

                Physics2D.SyncTransforms();
                moved = true;
                break;
            }

            if (!moved) break;
        }
    }
}
