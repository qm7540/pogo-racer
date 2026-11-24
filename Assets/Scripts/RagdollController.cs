using UnityEngine;

// On death, clones the visible sprites into a physics ragdoll and hides the originals.
// The original object stays put (static) so respawning can just unhide it.
public class RagdollController : MonoBehaviour
{
    // the arm sprite sits outside the Visual object in the player prefab
    const string ArmSpritePath = "ArmPivot/FINAL ARM SPRITE.png_0";

    [SerializeField] float fadeDelay    = 1.8f;
    [SerializeField] float fadeDuration = 0.8f;

    bool activated;
    RigidbodyConstraints2D originalConstraints;

    public void Activate(Vector2 deathVelocity)
    {
        if (activated) return;
        activated = true;

        var pc = GetComponent<PlayerControl>();
        if (pc != null) pc.enabled = false;

        var wh = GetComponent<WeaponHolder>();
        if (wh != null) { wh.DropWeapon(); wh.enabled = false; }

        // freeze the original body in place, its sprites get hidden below
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            originalConstraints = rb.constraints;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Static;
        }

        // clone the visuals into the ragdoll
        var ragdollGO = new GameObject("RagdollBody");
        ragdollGO.transform.position = transform.position;
        ragdollGO.transform.rotation = transform.rotation;

        var visual = transform.Find("Visual");
        GameObject clonedVisual = visual != null ? Instantiate(visual.gameObject, ragdollGO.transform, true) : null;
        var arm = transform.Find(ArmSpritePath);
        if (arm != null) Instantiate(arm.gameObject, ragdollGO.transform, true);
        SetSpritesVisible(transform, false);

        // give the ragdoll its own physics
        var ragdollRb = ragdollGO.AddComponent<Rigidbody2D>();
        ragdollRb.gravityScale   = 1.4f;
        ragdollRb.angularDamping = 0.5f;
        ragdollRb.linearDamping  = 0.1f;
        ragdollRb.linearVelocity = deathVelocity;
        ragdollRb.AddTorque(Random.Range(-300f, 300f));

        // eject the pogo stick separately so it flings off on its own
        if (clonedVisual != null)
        {
            var pogo = clonedVisual.transform.Find("POGO STICK SPRITESHEET_0");
            if (pogo != null) EjectSprite(pogo, deathVelocity);
        }

        var fade = ragdollGO.AddComponent<RagdollFader>();
        fade.Begin(fadeDelay, fadeDuration);
        GetComponent<RespawnController>()?.TriggerRespawn();
    }

    public void ResetForRespawn()
    {
        // skip if never activated, otherwise we'd overwrite the real constraints with defaults
        if (!activated) return;
        activated = false;
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType   = RigidbodyType2D.Dynamic;
            rb.constraints = originalConstraints;
            rb.linearVelocity = Vector2.zero;
        }
    }

    // Show or hide a player's sprites (the Visual hierarchy plus the arm).
    public static void SetSpritesVisible(Transform root, bool visible)
    {
        var visual = root.Find("Visual");
        if (visual != null)
            foreach (var sr in visual.GetComponentsInChildren<SpriteRenderer>(true))
                sr.enabled = visible;

        var arm = root.Find(ArmSpritePath);
        if (arm != null && arm.TryGetComponent(out SpriteRenderer armRenderer))
            armRenderer.enabled = visible;
    }

    void EjectSprite(Transform sprite, Vector2 baseVelocity)
    {
        sprite.SetParent(null);
        var rb             = sprite.gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale    = 1.4f;
        rb.angularDamping  = 0.2f;
        rb.linearVelocity  = baseVelocity + new Vector2(Random.Range(-4f, 4f), Random.Range(3f, 8f));
        rb.angularVelocity = Random.Range(-540f, 540f);
        Destroy(sprite.gameObject, fadeDelay + fadeDuration);
    }
}
