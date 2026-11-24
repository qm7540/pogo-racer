using System.Collections.Generic;
using UnityEngine;

// Pogo stick movement, shared by the player and the bots.
//
// Landing and pressing Space within a short window is a "perfect" bounce, which
// builds a combo and horizontal speed. Missing the window bleeds speed and combo.
// Holding and releasing S does a charged high jump. Once the combo is high enough
// the player can flip in the air, and landing upright scores flips while landing
// at a bad angle wipes out into a ragdoll.
//
// Bots drive this through the Inject* fields instead of the keyboard (see AIControl).
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerControl : MonoBehaviour
{
    public static readonly List<PlayerControl> All = new();

    void OnEnable()  { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    [Header("Bounce")]
    [SerializeField] float bounceVerticalForce = 20f;
    [SerializeField] float maxVerticalSpeed = 22f;
    [SerializeField] float perfectWindow = 0.12f;   // seconds after landing that a Space press counts as perfect
    [SerializeField] float jumpBufferWindow = 0.1f;
    [SerializeField] float fallGravityMultiplier = 5f;
    [SerializeField] float lowJumpGravityMultiplier = 4.5f;

    [Header("Horizontal Momentum")]

    [SerializeField] float perfectHorizontalBoost = 12f;
    [SerializeField] float horizontalBoostPerCombo = 2f;
    [SerializeField] float maxHorizontalSpeed = 28f;
    [Range(0f, 1f)]
    [SerializeField] float missedBounceFriction = 0.45f;

    [Header("Combo")]
    [SerializeField] int maxCombo = 8;
    [SerializeField] int missedBounceComboDecay = 3;

    [Header("S Jump")]
    [SerializeField] float baseVerticalJump = 14f;
    [SerializeField] float verticalJumpPerCombo = 3f;
    [SerializeField] float maxVerticalJumpSpeed = 35f;
    [SerializeField] float sJumpChargeBonus = 12f;  // 8 felt too weak at high combo
    [SerializeField] float sJumpMaxChargeTime = 0.6f;

    [Header("Tricks")]
    [SerializeField] Transform visualTransform;
    [SerializeField] Transform pogoTransform;
    [SerializeField] int trickComboThreshold = 3;
    [SerializeField] float trickRotationSpeed = 400f;
    [SerializeField] float landingAngleTolerance = 45f;

    [Header("Pogo")]
    [SerializeField] Sprite[] pogoSprites;
    [SerializeField] int heavyCompressionComboThreshold = 3;
    [SerializeField] Transform characterBodyTransform;
    [SerializeField] float compressedBodyOffset = -0.2f;
    [SerializeField] float heavyCompressedBodyOffset = -0.35f;

    [Header("Flip Bonuses")]
    [SerializeField] float flipHorizontalBonusPerFlip = 6f;
    [SerializeField] float flipSJumpBonusPerFlip = 8f;
    [SerializeField] int flipDoubleComboThreshold = 5;

    [Header("Lean")]
    [SerializeField] float maxLeanAngle = 30f;
    [SerializeField] float leanSpeed = 12f;
    [SerializeField] float uprightSpeed = 24f;

    [Header("Air")]
    [SerializeField] float airHorizontalDrag = 4f;

    [Header("Audio")]
    [SerializeField] AudioClip boingClip;
    AudioSource audioSource;

    [SerializeField] float airNudgeForce = 6f;

    [Header("Ground Detection")]
    [SerializeField] LayerMask groundLayer;
    [SerializeField] Vector2 bottomOffset;
    [SerializeField] float collisionRadius = 0.5f;

    public int ComboCount => comboCount;
    public int TotalFlips => totalFlips;
    public int TrickComboThreshold => trickComboThreshold;
    public int TotalPerfectBounces => perfects;

    public static event System.Action<Transform, int> OnFlipsScored;

    public bool IsInTrick  => spinning;
    public bool IsWipedOut => dead;
    public bool IsGrounded => isGrounded;

    // AIControl writes to these each frame
    public float InjectHorizontal;
    public bool  InjectJumpHeld;
    public bool  InjectSJumpHeld;

    bool isBot;

    int comboCount;

    int perfects;
    int totalFlips;

    bool isGrounded;
    bool wasGrounded;
    bool jumped;

    float landingTime;

    bool spinning;
    float trickRotation;

    bool dead;
    float flipBonus;
    float flipSBonus;

    bool holdingS;

    float sDownAt;

    float spacePressedAt = -999f;  // -999 = not pressed yet
    float lastJump = -999f;

    float bodyRestY;
    bool physGrounded;
    bool prevJumpInject;
    bool prevSInject;
    float leanAngle;
    float lastLean;

    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    SpriteRenderer pogoSpriteRenderer;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        isBot = GetComponent<AIControl>() != null;
        audioSource = GetComponent<AudioSource>();

        if (pogoTransform != null)
            pogoSpriteRenderer = pogoTransform.GetComponent<SpriteRenderer>();

        if (characterBodyTransform != null)
            bodyRestY = characterBodyTransform.localPosition.y;

        if (visualTransform == null)
            Debug.LogWarning("PlayerControl: visualTransform not set — tricks will be broken");
    }

    void Update()
    {
        LayerMask mask = groundLayer.value == 0 ? ~0 : groundLayer;
        isGrounded = physGrounded || Physics2D.OverlapCircle(
            (Vector2)transform.position + bottomOffset, collisionRadius, mask);

        if ((!isBot && Input.GetKeyDown(KeyCode.Space)) || (InjectJumpHeld && !prevJumpInject))
            spacePressedAt = Time.time;

        if (!wasGrounded && isGrounded)
            Land();

        if (!dead)
        {
            BounceCheck();
            if (!isGrounded && spinning)
                TrickSpin();
        }

        // update previous-frame flags last so Land() fires on the right frame
        prevJumpInject = InjectJumpHeld;
        prevSInject = InjectSJumpHeld;
        wasGrounded = isGrounded;
        LeanBody();
        PogoVis();
    }

    void FixedUpdate()
    {
        physGrounded = false;

        if (dead && isGrounded)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (!isGrounded)
        {
            if (rb.linearVelocityY < 0)
                rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime;
            else if (rb.linearVelocityY > 0)
                rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpGravityMultiplier - 1f) * Time.fixedDeltaTime;
        }

        if (!isGrounded && !dead)
        {
            float h = HAxis();
            if (Mathf.Approximately(h, 0f))
            {
                float vx = Mathf.MoveTowards(rb.linearVelocity.x, 0f, airHorizontalDrag * Time.fixedDeltaTime);
                rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            }
            else
            {
                float vx = rb.linearVelocity.x + h * airNudgeForce * Time.fixedDeltaTime;
                vx = Mathf.Clamp(vx, -maxHorizontalSpeed, maxHorizontalSpeed);
                rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            }

            if (!spinning && spriteRenderer != null && !Mathf.Approximately(h, 0f))
                spriteRenderer.flipX = h < 0f;
        }
    }

    void Land()
    {
        landingTime = Time.time;
        jumped = false;

        if (!spinning) return;

        int flips     = Mathf.FloorToInt(Mathf.Abs(trickRotation) / 360f);
        float remainder = Mathf.Abs(trickRotation) % 360f;
        bool straight = remainder <= landingAngleTolerance || remainder >= (360f - landingAngleTolerance);

        if (flips >= 1 && straight)
        {
            int mult   = comboCount >= maxCombo ? 3 : comboCount >= flipDoubleComboThreshold ? 2 : 1;
            int scored = flips * mult;
            flipBonus  += flipHorizontalBonusPerFlip * flips;
            flipSBonus += flipSJumpBonusPerFlip * flips;
            totalFlips += scored;
            OnFlipsScored?.Invoke(transform, scored);

            if (visualTransform != null) visualTransform.localRotation = Quaternion.identity;
            if (pogoTransform   != null) pogoTransform.localRotation   = Quaternion.identity;
        }
        else if (flips == 0 && straight)
        {
            if (visualTransform != null) visualTransform.localRotation = Quaternion.identity;
            if (pogoTransform   != null) pogoTransform.localRotation   = Quaternion.identity;
        }
        else
        {
            // landed at a bad angle, wipe out
            dead       = true;
            comboCount = 0;
            flipBonus  = 0f;
            flipSBonus = 0f;
            GetComponent<RagdollController>()?.Activate(rb.linearVelocity);
        }

        spinning = false;
        trickRotation = 0f;
    }

    void BounceCheck()
    {
        // clipping a ceiling can leave the player grounded with jumped stuck at true
        if (isGrounded && jumped && (Time.time - lastJump) > 0.25f)
            jumped = false;

        if ((!isGrounded || jumped) && holdingS)
            holdingS = false;

        if (!isGrounded || jumped) return;
        float tSinceLand = Time.time - landingTime;
        bool buffered = (Time.time - spacePressedAt) <= jumpBufferWindow;
        float lean = Mathf.Clamp(lastLean, -1f, 1f);
        bool sDown = (!isBot && Input.GetKeyDown(KeyCode.S)) || (InjectSJumpHeld && !prevSInject);
        bool sUp   = (!isBot && Input.GetKeyUp(KeyCode.S))   || (!InjectSJumpHeld && prevSInject);

        if (sDown) { holdingS = true; sDownAt = Time.time; }

        if (sUp && holdingS)
        {
            holdingS       = false;
            spacePressedAt = -999f;
            lastJump       = Time.time;
            float chargeT   = Mathf.Clamp01((Time.time - sDownAt) / sJumpMaxChargeTime);
            float vertForce = baseVerticalJump + verticalJumpPerCombo * comboCount + flipSBonus + chargeT * sJumpChargeBonus;
            flipSBonus = 0f;
            float hVel = lean * (perfectHorizontalBoost + horizontalBoostPerCombo * comboCount);
            rb.linearVelocity = new Vector2(hVel, 0f);
            rb.AddForce(Vector2.up * vertForce, ForceMode2D.Impulse);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x,
                                            Mathf.Min(rb.linearVelocity.y, maxVerticalJumpSpeed));

            if (comboCount >= trickComboThreshold) { spinning = true; trickRotation = 0f; }

            if (audioSource && boingClip) audioSource.PlayOneShot(boingClip);
            jumped = true;
            return;
        }

        if (buffered && tSinceLand <= perfectWindow)
        {
            holdingS       = false;
            spacePressedAt = -999f;
            float speed = perfectHorizontalBoost + horizontalBoostPerCombo * comboCount;
            float vx    = lean * speed;

            // carry over the speed bonus from the last trick landing
            if (!Mathf.Approximately(flipBonus, 0f))
            {
                if (!Mathf.Approximately(vx, 0f)) vx += Mathf.Sign(vx) * flipBonus;
                flipBonus = 0f;
            }

            vx = Mathf.Clamp(vx, -maxHorizontalSpeed, maxHorizontalSpeed);
            comboCount = Mathf.Min(comboCount + 1, maxCombo);
            perfects++;

            rb.linearVelocity = new Vector2(vx, 0f);
            rb.AddForce(Vector2.up * bounceVerticalForce, ForceMode2D.Impulse);
            float vy = Mathf.Min(rb.linearVelocity.y, maxVerticalSpeed);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, vy);
            lastJump = Time.time;

            if (audioSource && boingClip) audioSource.PlayOneShot(boingClip);
            jumped   = true;
        }
        else if (tSinceLand > perfectWindow && !holdingS)
        {
            spacePressedAt = -999f;
            float vx = lean * perfectHorizontalBoost * missedBounceFriction;
            flipBonus  = 0f;
            comboCount = Mathf.Max(0, comboCount - missedBounceComboDecay);
            rb.linearVelocity = new Vector2(vx, 0f);
            rb.AddForce(Vector2.up * bounceVerticalForce, ForceMode2D.Impulse);
            float vy = Mathf.Min(rb.linearVelocity.y, maxVerticalSpeed);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, vy);
            lastJump = Time.time;
            jumped   = true;
        }
    }

    void TrickSpin()
    {
        if (visualTransform == null) return;
        float h = HAxis();
        if (Mathf.Approximately(h, 0f)) return;
        trickRotation += -h * trickRotationSpeed * Time.deltaTime;
        visualTransform.localRotation = Quaternion.Euler(0f, 0f, trickRotation);

        if (pogoTransform != null) pogoTransform.localRotation = Quaternion.Euler(0f, 0f, trickRotation);
    }

    // Stay rather than Enter, Enter was missing contacts on fast landings
    void OnCollisionStay2D(Collision2D col)
    {
        foreach (ContactPoint2D c in col.contacts)
            if (c.normal.y > 0.5f) physGrounded = true;
    }

    void LeanBody()
    {
        float h = HAxis();
        if (!Mathf.Approximately(h, 0f)) lastLean = h;

        if (visualTransform == null || spinning) return;
        float target = -h * maxLeanAngle;
        float speed  = (isGrounded && Mathf.Approximately(h, 0f)) ? uprightSpeed : leanSpeed;
        leanAngle    = Mathf.LerpAngle(leanAngle, target, speed * Time.deltaTime);
        var rot = Quaternion.Euler(0f, 0f, leanAngle);
        visualTransform.localRotation = rot;

        if (pogoTransform != null) pogoTransform.localRotation = rot;
    }

    void PogoVis()
    {
        if (pogoSpriteRenderer == null || pogoSprites == null || pogoSprites.Length < 2) return;
        int idx = 0;
        float offset = 0f;

        if (isGrounded)
        {
            bool heavy = comboCount > heavyCompressionComboThreshold && pogoSprites.Length >= 3;
            idx    = heavy ? 2 : 1;
            offset = heavy ? heavyCompressedBodyOffset : compressedBodyOffset;
        }

        pogoSpriteRenderer.sprite = pogoSprites[idx];

        if (characterBodyTransform != null)
        {
            var p = characterBodyTransform.localPosition;
            p.y = bodyRestY + offset;
            characterBodyTransform.localPosition = p;
        }
    }

    float HAxis()
    {
        float h = isBot ? 0f : Input.GetAxis("Horizontal");
        return Mathf.Clamp(h + InjectHorizontal, -1f, 1f);
    }

    // read by RoundUI to draw the bounce window shrinking on screen
    public float PerfectWindowProgress {
        get {
            if (!isGrounded || jumped) return 1f;

            return Mathf.Clamp01((Time.time - landingTime) / perfectWindow);
        }
    }
    public bool  IsPerfectWindowOpen  => isGrounded && !jumped && (Time.time - landingTime) <= perfectWindow;

    public float SJumpChargeFraction  => holdingS ? Mathf.Clamp01((Time.time - sDownAt) / sJumpMaxChargeTime) : 0f;

    public void ResetCombo()
    {
        comboCount = 0;
        flipBonus  = 0f;
        flipSBonus = 0f;
    }

    public void RecoverFromWipeout()
    {
        dead = false;
        jumped = false;
        holdingS = false;
        spinning = false;
        trickRotation = 0f;
        spacePressedAt = -999f;
        leanAngle = 0f;
        InjectHorizontal = 0f;
        InjectJumpHeld   = false;
        InjectSJumpHeld  = false;

        if (visualTransform != null) visualTransform.localRotation = Quaternion.identity;

        if (pogoTransform   != null) pogoTransform.localRotation   = Quaternion.identity;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere((Vector2)transform.position + bottomOffset, collisionRadius);
    }
}
