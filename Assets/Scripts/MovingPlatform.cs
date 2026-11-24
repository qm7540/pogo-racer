using UnityEngine;

// Platform that shuttles between two points, pausing briefly at each end.
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    public Vector2 pointA;
    public Vector2 pointB;
    public float speed = 2f;
    public float waitTime = 0.5f;

    public bool paused;

    Rigidbody2D rb;
    Vector2 target;
    float waitTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    void Start()
    {
        // default to 5 units to the right if the points haven't been set up
        if (pointA == Vector2.zero && pointB == Vector2.zero)
        {
            pointA = transform.position;
            pointB = pointA + Vector2.right * 5f;
        }
        target = pointB;
    }

    void FixedUpdate()
    {
        if (paused) return;

        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        // moving the rigidbody in FixedUpdate rather than the transform in Update,
        // otherwise anything standing on the platform jitters
        Vector2 next = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
        rb.MovePosition(next);

        if (Vector2.Distance(next, target) < 0.02f)
        {
            target = target == pointA ? pointB : pointA;
            waitTimer = waitTime;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector2 a = Application.isPlaying ? pointA : (Vector2)transform.position;
        Vector2 b = Application.isPlaying ? pointB : (Vector2)transform.position + Vector2.right * 5f;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawWireSphere(a, 0.3f);
        Gizmos.DrawWireSphere(b, 0.3f);
    }
}
