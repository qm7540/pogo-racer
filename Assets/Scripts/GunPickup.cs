using UnityEngine;

// Equips a gun on whoever touches it.
[RequireComponent(typeof(Collider2D))]
public class GunPickup : MonoBehaviour
{
    [SerializeField] GameObject gunPrefab;

    void Awake()
    {
        var col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other) => TryEquip(other);
    void OnTriggerStay2D (Collider2D other) => TryEquip(other);

    void TryEquip(Collider2D other)
    {
        var holder = other.GetComponent<WeaponHolder>()
                  ?? other.GetComponentInParent<WeaponHolder>();

        if (holder == null || holder.HasWeapon) return;
        holder.EquipWeapon(gunPrefab);
        gameObject.SetActive(false);

        // later rounds swap in stronger gun stats
        var overrideData = RoundManager.Instance?.CurrentGunData;
        if (overrideData != null)
            holder.HeldGun?.OverrideData(overrideData);
    }
}
