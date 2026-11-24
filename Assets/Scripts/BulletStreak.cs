using UnityEngine;

// Tracer line for a hitscan shot, fades out quickly.
[RequireComponent(typeof(LineRenderer))]
public class BulletStreak : MonoBehaviour
{
    const float Lifetime = 0.18f;  // short enough to feel snappy but still visible

    LineRenderer lr;
    float elapsed;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
    }

    public void Init(Vector3 from, Vector3 to)
    {
        if (lr == null) lr = GetComponent<LineRenderer>();
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        // fade out by dropping alpha
        float alpha = 1f - (elapsed / Lifetime);
        var c = lr.startColor;
        c.a = Mathf.Max(0f, alpha);
        lr.startColor = c;
        c = lr.endColor;
        c.a = Mathf.Max(0f, alpha);
        lr.endColor = c;

        if (elapsed >= Lifetime)
            Destroy(gameObject);
    }
}
