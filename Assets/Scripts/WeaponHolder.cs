using UnityEngine;

// Holds and fires a gun. The player shoots with W; bots fire whenever their gun has a target.
public class WeaponHolder : MonoBehaviour
{
    [SerializeField] Transform holdPoint;

    GameObject heldWeapon;

    Gun        _heldGun;
    bool       _isPlayer;

    public bool HasWeapon        => heldWeapon != null;
    public Transform HoldPoint   => holdPoint;
    public Gun HeldGun           => _heldGun;

    void Awake()
    {
        _isPlayer = GetComponent<AIControl>() == null;
    }

    void Update()
    {
        if (_isPlayer)
        {
            if (Input.GetKey(KeyCode.W))
                RequestShoot();
        }
        else if (_heldGun != null && _heldGun.HasTarget)
        {
            // the gun's own cooldown handles fire rate
            RequestShoot();
        }
    }

    public void EquipWeapon(GameObject weaponPrefab)
    {
        if (HasWeapon || holdPoint == null) return;
        heldWeapon = Instantiate(weaponPrefab, holdPoint);
        heldWeapon.transform.localPosition = Vector3.zero;
        heldWeapon.transform.localRotation = Quaternion.identity;
        heldWeapon.transform.localScale    = Vector3.one;
        _heldGun = heldWeapon.GetComponent<Gun>();
    }

    public void RequestShoot()
    {
        if (_heldGun == null) return;
        _heldGun.TryShoot(transform, !_isPlayer);

        if (_heldGun.IsEmpty)
            DropWeapon();
    }

    public void DropWeapon()
    {
        if (heldWeapon == null) return;
        Destroy(heldWeapon);
        heldWeapon = null;
        _heldGun      = null;
    }
}
