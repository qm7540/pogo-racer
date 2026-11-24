using UnityEngine;

// Hitscan gun: raycasts when fired instead of spawning a projectile, and auto-aims at the nearest enemy.
public class Gun : MonoBehaviour
{
    [SerializeField] GunData  data;
    [SerializeField] Transform barrelTip;
    [SerializeField] GameObject streakPrefab;
    [SerializeField] float autoAimRange = 80f;

    const float MaxRange = 60f;

    [SerializeField] float botAimJitter = 22f;

    int   bulletsLeft;
    float nextFireTime;
    PlayerControl _ownerPC;
    Transform     _currentTarget;

    public bool IsEmpty          => bulletsLeft <= 0;
    public int  BulletsRemaining => bulletsLeft;
    public GunData Data          => data;
    public Transform CurrentTarget => _currentTarget;
    public bool HasTarget        => _currentTarget != null;

    void Awake()
    {
        bulletsLeft = data != null ? data.maxBullets : 5;
    }

    void Start()
    {
        _ownerPC = GetComponentInParent<PlayerControl>();
    }

    void LateUpdate()
    {
        _currentTarget = FindNearestEnemy();
        if (_currentTarget == null) return;
        Vector2 toTarget = (Vector2)_currentTarget.position - (Vector2)transform.position;
        if (toTarget.sqrMagnitude < 0.0001f) return;

        // the gun sprite points along local +X, so aim by setting transform.right
        transform.right = toTarget.normalized;

        // flip vertically when aiming left so the gun isn't upside down
        var s = transform.localScale;
        float magY = Mathf.Abs(s.y);
        s.y = toTarget.x < 0f ? -magY : magY;
        transform.localScale = s;
    }

    Transform FindNearestEnemy()
    {
        Transform best = null;
        float bestSq = autoAimRange * autoAimRange;
        Vector2 origin = transform.position;

        foreach (var pc in PlayerControl.All)
        {
            if (pc == null) continue;
            if (pc == _ownerPC) continue;
            if (pc.IsWipedOut) continue;
            float sq = ((Vector2)pc.transform.position - origin).sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = pc.transform;
            }
        }
        return best;
    }

    // swap gun stats and refill ammo (later rounds hand out stronger guns)
    public void OverrideData(GunData newData)
    {
        if (newData == null) return;
        data        = newData;
        bulletsLeft = newData.maxBullets;
    }

    public bool TryShoot(Transform shooterRoot, bool applyJitter = false)
    {
        if (IsEmpty || data == null || barrelTip == null) return false;
        if (Time.time < nextFireTime) return false;
        nextFireTime = Time.time + 1f / data.fireRate;
        bulletsLeft--;
        Vector2 origin    = barrelTip.position;
        Vector2 direction = ((Vector2)(barrelTip.position - transform.position)).normalized;
        if (applyJitter)
            direction = Quaternion.Euler(0, 0, Random.Range(-botAimJitter, botAimJitter)) * (Vector3)direction;

        Vector2 endPoint = origin + direction * MaxRange;
        var hits = Physics2D.RaycastAll(origin, direction, MaxRange);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (hit.collider.isTrigger) continue;
            if (shooterRoot != null && hit.transform.IsChildOf(shooterRoot)) continue;
            endPoint = hit.point;
            var health = hit.collider.GetComponent<Health>()
                      ?? hit.collider.GetComponentInParent<Health>();
            if (health != null)
            {
                health.Damage(data.damage);
                BloodEffect.Spawn(hit.point);
            }

            break;
        }

        SpawnStreak(origin, endPoint);
        return true;
    }

    void SpawnStreak(Vector3 from, Vector3 to)
    {
        if (streakPrefab == null) return;
        var go = Instantiate(streakPrefab, Vector3.zero, Quaternion.identity);
        go.GetComponent<BulletStreak>().Init(from, to);
    }
}
