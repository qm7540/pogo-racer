using UnityEngine;

// Moves between bottomY and topY, easing in and out near each end.
// Constant speed felt too abrupt when it changed direction.
[RequireComponent(typeof(Rigidbody2D))]
public class VerticalPlatform : MonoBehaviour
{
    [Header("Travel Bounds")]
    [SerializeField] float bottomY = 0f;
    [SerializeField] float topY = 10f;

    [Header("Speed")]
    [SerializeField] float maxSpeed = 12f;
    [SerializeField] float minSpeed = 1f;
    [SerializeField] float slowdownDistance = 8f;

    [Header("Pause")]
    [SerializeField] float pauseDuration = 0.6f;

    public bool paused;

    Rigidbody2D rb;
    float targetY;
    bool goingUp = true;
    float pauseTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
    }

    void Start()
    {
        targetY = topY;
    }

    void FixedUpdate()
    {
        if (paused) return;

        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.fixedDeltaTime;
            return;
        }

        // slow down as we get within slowdownDistance of the target
        float dist = Mathf.Abs(targetY - rb.position.y);
        float t = Mathf.Clamp01(dist / Mathf.Max(slowdownDistance, 0.001f));
        float speed = Mathf.SmoothStep(minSpeed, maxSpeed, t);

        float newY = Mathf.MoveTowards(rb.position.y, targetY, speed * Time.fixedDeltaTime);
        rb.MovePosition(new Vector2(rb.position.x, newY));

        if (Mathf.Abs(newY - targetY) < 0.02f)
        {
            goingUp = !goingUp;
            targetY = goingUp ? topY : bottomY;
            pauseTimer = pauseDuration;
        }
    }

    void OnDrawGizmosSelected()
    {
        float x = transform.position.x;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(x - 3f, bottomY), new Vector3(x + 3f, bottomY));
        Gizmos.DrawLine(new Vector3(x - 3f, topY),    new Vector3(x + 3f, topY));
        Gizmos.DrawLine(new Vector3(x, bottomY),      new Vector3(x, topY));
        Gizmos.DrawWireSphere(new Vector3(x, bottomY), 0.5f);
        Gizmos.DrawWireSphere(new Vector3(x, topY),    0.5f);
    }
}
