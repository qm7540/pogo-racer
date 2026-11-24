using UnityEngine;

// Drives a bot by writing inputs into PlayerControl, following the PathNode route.
// Each node says which way to lean and whether to do a normal bounce or an S jump.

[RequireComponent(typeof(PlayerControl))]
public class AIControl : MonoBehaviour
{
    [SerializeField] float airSteering = 20f;
    [SerializeField] float minAirSpeed = 8f;
    [SerializeField] float maxAirSpeed = 18f;
    [SerializeField] float jumpJitter = 0.12f;
    [SerializeField, Range(0f, 1f)] float jumpMissChance = 0.25f;

    [SerializeField] float stuckTimeout = 6f;

    PlayerControl pc;
    Rigidbody2D rb;
    int currentNodeIndex;
    int firedNodeIndex = -1;        // list position (not node.index) of the last node a jump was fired from
    float sJumpReleaseAt = -1f;
    bool wasGrounded;
    float lastProgressTime;

    void Awake()
    {
        pc = GetComponent<PlayerControl>();
        rb = GetComponent<Rigidbody2D>();
        SnapNodeToPosition();
    }

    void Start()
    {
        lastProgressTime = Time.time;
    }

    // Point currentNodeIndex at the first node the bot hasn't clearly passed yet,
    // based only on world position (doesn't fire any jumps).
    void SnapNodeToPosition()
    {
        firedNodeIndex = -1;
        PathNode node;
        while ((node = CurrentNode()) != null)
        {
            float dx = transform.position.x - node.transform.position.x;
            bool clearlyPast = node.lean >= 0
                ? dx >= node.advanceRadius
                : dx <= -node.advanceRadius;
            if (!clearlyPast) break;
            currentNodeIndex++;
        }
    }

    void Update()
    {
        bool grounded = pc.IsGrounded;

        if (pc.IsWipedOut)
        {
            ClearInputs();
            wasGrounded = grounded;
            return;
        }

        if (wasGrounded && !grounded)
        {
            ClearInputs();
            // on takeoff, guarantee a minimum horizontal speed in the node's lean direction
            PathNode takeoffNode = CurrentNode();
            // lean can briefly read as 0 depending on script execution order
            if (takeoffNode != null && !pc.IsWipedOut && !Mathf.Approximately(takeoffNode.lean, 0f))
            {
                float takeoffLean = takeoffNode.lean;
                if (takeoffLean > 0 && rb.linearVelocity.x < minAirSpeed)
                    rb.linearVelocity = new Vector2(minAirSpeed, rb.linearVelocity.y);
                else if (takeoffLean < 0 && rb.linearVelocity.x > -minAirSpeed)
                    rb.linearVelocity = new Vector2(-minAirSpeed, rb.linearVelocity.y);
            }
        }

        if (!wasGrounded && grounded)
            OnLanded();

        if (pc.InjectSJumpHeld && Time.time >= sJumpReleaseAt)
            pc.InjectSJumpHeld = false;

        PathNode node = CurrentNode();
        float lean = node != null ? node.lean : 0f;

        // No horizontal input during tricks (it would spin the sprite), but steer the
        // rigidbody directly so PlayerControl's air drag doesn't kill the bot's speed.
        pc.InjectHorizontal = pc.IsInTrick ? 0f : lean;

        if (!grounded && !Mathf.Approximately(lean, 0f))
        {
            float vx = rb.linearVelocity.x;
            bool belowTarget = lean > 0 ? vx < maxAirSpeed : vx > -maxAirSpeed;
            if (belowTarget)
            {
                vx = Mathf.Clamp(vx + lean * airSteering * Time.deltaTime, -maxAirSpeed, maxAirSpeed);
                rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            }
        }

        wasGrounded = grounded;
    }

    void OnLanded()
    {
        int indexBefore = currentNodeIndex;

        // advance past nodes that have been fired AND are clearly behind us
        while (true)
        {
            PathNode n = CurrentNode();
            if (n == null) break;
            float dxN = transform.position.x - n.transform.position.x;
            bool clearlyPast = n.lean >= 0
                ? dxN > n.advanceRadius
                : dxN < -n.advanceRadius;
            if (!(firedNodeIndex == currentNodeIndex && clearlyPast)) break;
            currentNodeIndex++;
            firedNodeIndex = -1;
        }

        if (currentNodeIndex != indexBefore)
            lastProgressTime = Time.time;

        PathNode node = CurrentNode();

        // always bounce so the bot never stalls between nodes
        if (node == null || !WithinRadius(node))
        {
            pc.InjectJumpHeld = true;

            // no progress for a while: step back a node so the bot retries the jump
            if (Time.time - lastProgressTime >= stuckTimeout && currentNodeIndex > 0)
            {
                currentNodeIndex--;
                firedNodeIndex = -1;
                lastProgressTime = Time.time;
            }
            return;
        }

        // fire this node's jump on every landing while in range (with some deliberate misses)
        if (Random.value < jumpMissChance) return;
        switch (node.jumpType)
        {
            case JumpType.SJump:
                pc.InjectSJumpHeld = true;
                sJumpReleaseAt = Time.time + node.sJumpHoldSeconds + Random.Range(-jumpJitter, jumpJitter);
                break;
            case JumpType.Normal:
                pc.InjectJumpHeld = true;
                break;
        }
        firedNodeIndex = currentNodeIndex;

        // also step back if it's stuck at a node, e.g. S jumps that keep landing short
        if (Time.time - lastProgressTime >= stuckTimeout && currentNodeIndex > 0)
        {
            currentNodeIndex--;
            firedNodeIndex = -1;
            lastProgressTime = Time.time;
        }
    }

    bool WithinRadius(PathNode node)
    {
        float dx = transform.position.x - node.transform.position.x;
        return node.lean >= 0 ? dx >= -node.advanceRadius : dx <= node.advanceRadius;
    }

    PathNode CurrentNode()
    {
        return currentNodeIndex < PathNode.All.Count ? PathNode.All[currentNodeIndex] : null;
    }

    // called after the bot is teleported (respawn or round reset)
    public void ResetProgress(int toNodeIndex = 0)
    {
        currentNodeIndex = toNodeIndex;
        lastProgressTime = Time.time;
        SnapNodeToPosition();
    }

    void ClearInputs()
    {
        pc.InjectHorizontal = 0f;
        pc.InjectJumpHeld   = false;
        pc.InjectSJumpHeld  = false;
    }
}
