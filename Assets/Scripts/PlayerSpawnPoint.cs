using UnityEngine;

public class PlayerSpawnPoint : MonoBehaviour
{
    public int playerIndex;

    void OnDrawGizmos()
    {
        // colour per player index so they're easy to tell apart in the scene view
        Gizmos.color = playerIndex switch
        {
            0 => Color.red,
            1 => Color.blue,
            2 => Color.green,
            3 => Color.magenta,
            _ => Color.white,
        };
        Gizmos.DrawWireCube(transform.position, Vector3.one * 1.5f);
    }
}
