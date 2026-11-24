using UnityEngine;

public class PowerupSpawnPoint : MonoBehaviour
{
    // only the gun pickup is implemented so far, the other two are placeholders
    public enum PowerupType { Gun, Invincibility, Autobounce }
    public PowerupType type;

    public GameObject gunPickupPrefab;

    void Awake()
    {
        GameObject prefab = type == PowerupType.Gun ? gunPickupPrefab : null;
        if (prefab == null) return;

        var go = Instantiate(prefab, transform.position, Quaternion.identity, transform);
        go.transform.localPosition = Vector3.zero;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = type switch
        {
            PowerupType.Gun           => Color.red,
            PowerupType.Invincibility => Color.yellow,
            PowerupType.Autobounce    => Color.green,
            _                         => Color.white,
        };
        Gizmos.DrawWireSphere(transform.position, 1f);
        Gizmos.DrawSphere(transform.position, 0.3f);
    }
}
