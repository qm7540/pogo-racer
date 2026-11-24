using System.Collections;
using UnityEngine;

// Runs the 5-round progression: per-round config (bots, guns, moving platforms,
// score target, time limit), resetting everyone between rounds, and the
// win / lose / bot-extracted sequences.
public class RoundManager : MonoBehaviour
{
    public static RoundManager Instance;

    [System.Serializable]
    public class RoundConfig
    {
        public string title;
        [TextArea(2, 5)] public string instructions;
        public int botsActive;
        public bool gunsEnabled;
        public bool platformsMoving;
        public bool useFlips;
        public int trickScoreTarget;
        public float timeLimitSeconds;
        public GunData gunDataOverride;
    }

    [Header("Round Configs (5 rounds)")]
    [SerializeField] RoundConfig[] rounds;

    [Header("Scene References")]
    [SerializeField] PlayerControl player;
    [SerializeField] PlayerControl[] bots;
    [SerializeField] GameObject powerupsParent;
    [SerializeField] GameObject movingPlatformsParent;
    [SerializeField] Transform playerSpawn;
    [SerializeField] RoundUI ui;
    [SerializeField] Transform helicopter;

    int   currentRoundIdx;
    int   trickScore;
    int   bouncesAtRoundStart;
    int   flipsAtRoundStart;
    float timeRemaining;

    Vector3[] botStartPositions;
    Vector3   playerStartPosition;
    Vector3   helicopterStartPosition;

    bool roundActive;

    public int CurrentRoundNumber => currentRoundIdx + 1;
    public int TrickScore          => trickScore;
    public int TrickScoreTarget    => CurrentRound() != null ? CurrentRound().trickScoreTarget : 0;
    public PlayerControl   Player       => player;
    public PlayerControl[] Bots         => bots;
    public GunData         CurrentGunData => CurrentRound()?.gunDataOverride;

    void Awake()
    {
        Instance = this;

        if (bots != null)
        {
            botStartPositions = new Vector3[bots.Length];
            for (int i = 0; i < bots.Length; i++)
                if (bots[i] != null) botStartPositions[i] = bots[i].transform.position;
        }

        if (player != null) playerStartPosition = player.transform.position;
        if (helicopter != null) helicopterStartPosition = helicopter.position;
        SetPlatformsPaused(true);  // platforms only move in the rounds that enable them
    }

    void Start()
    {
        DeactivateAllBots();
        if (powerupsParent != null) powerupsParent.SetActive(false);
        ShowPreRoundPanel();
    }

    void Update()
    {
        if (!roundActive || player == null || ui == null) return;
        var cfg = CurrentRound();
        trickScore = cfg.useFlips
            ? player.TotalFlips          - flipsAtRoundStart
            : player.TotalPerfectBounces - bouncesAtRoundStart;

        // count down the time limit if this round has one
        if (timeRemaining > 0f)
        {
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                FailCurrentRound();
                return;
            }
        }

        ui.UpdateHud(CurrentRoundNumber, trickScore, cfg.trickScoreTarget,
                     cfg.useFlips ? "Flips" : "Bounces",
                     cfg.timeLimitSeconds > 0f ? timeRemaining : -1f);
    }

    // called by the start button in RoundUI
    public void StartCurrentRound()
    {
        var cfg = CurrentRound();
        if (cfg == null) return;
        trickScore          = 0;
        bouncesAtRoundStart = player != null ? player.TotalPerfectBounces : 0;
        flipsAtRoundStart   = player != null ? player.TotalFlips : 0;
        timeRemaining       = cfg.timeLimitSeconds > 0f ? cfg.timeLimitSeconds : -1f;

        if (helicopter != null) helicopter.position = helicopterStartPosition;

        if (player != null)
            ResetEntity(player, playerSpawn != null ? playerSpawn.position : playerStartPosition);

        if (bots != null)
        {
            for (int i = 0; i < bots.Length; i++)
            {
                if (bots[i] == null) continue;
                bool shouldBeActive = i < cfg.botsActive;
                bots[i].gameObject.SetActive(shouldBeActive);
                if (shouldBeActive)
                    ResetEntity(bots[i], botStartPositions[i]);
            }
        }

        if (powerupsParent != null)
        {
            // re-enable pickups that were collected last round
            foreach (var pickup in powerupsParent.GetComponentsInChildren<GunPickup>(true))
                pickup.gameObject.SetActive(true);

            foreach (Transform child in powerupsParent.transform)
                child.gameObject.SetActive(true);
            powerupsParent.SetActive(cfg.gunsEnabled);
        }

        SetPlatformsPaused(!cfg.platformsMoving);
        Time.timeScale = 1f;
        ui.CloseBriefing();
        ui.ClearTimeout();
        ui.ShowHud(true);
        roundActive = true;
    }

    // called by ExtractionTrigger
    public void OnPlayerExtracted()
    {
        if (!roundActive) return;
        var cfg = CurrentRound();

        if (trickScore < cfg.trickScoreTarget)
        {
            ui.CantGoYet(cfg.trickScoreTarget - trickScore);
            return;
        }

        roundActive = false;
        currentRoundIdx++;
        StartCoroutine(ExtractionAscent(player.transform, () =>
        {
            if (currentRoundIdx >= rounds.Length) ShowVictoryPanel();
            else ShowPreRoundPanel();
        }));
    }

    public void OnBotExtracted(PlayerControl bot)
    {
        if (!roundActive) return;
        roundActive = false;
        StartCoroutine(ExtractionAscent(bot.transform, () => StartCoroutine(BotExtractionSequence(bot.transform))));
    }

    IEnumerator ExtractionAscent(Transform entity, System.Action onComplete)
    {
        var pc = entity.GetComponent<PlayerControl>();
        var rb = entity.GetComponent<Rigidbody2D>();

        if (pc != null) pc.enabled = false;

        if (rb != null) { rb.linearVelocity = Vector2.zero; rb.bodyType = RigidbodyType2D.Kinematic; }
        float elapsed = 0f;

        while (elapsed < 5f)
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            entity.position += Vector3.up * 4f * dt;
            if (helicopter != null) helicopter.position += Vector3.up * 4f * dt;
            yield return null;
        }

        if (rb != null) rb.bodyType = RigidbodyType2D.Dynamic;

        if (pc != null) pc.enabled = true;
        onComplete?.Invoke();
    }

    IEnumerator BotExtractionSequence(Transform botTransform)
    {
        Time.timeScale = 0f;
        ui.ShowHud(false);
        ui.BotWon();
        var cam = Camera.main;
        Transform origParent   = null;
        Vector3   origLocalPos = Vector3.zero;

        if (cam != null)
        {
            origParent   = cam.transform.parent;
            origLocalPos = cam.transform.localPosition;
            cam.transform.SetParent(null, true);

            // pan camera to the bot (unscaled time since timeScale is 0)
            Vector3 start  = cam.transform.position;
            Vector3 target = new Vector3(botTransform.position.x, botTransform.position.y,
                                         cam.transform.position.z);
            float elapsed = 0f;

            while (elapsed < 1f)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed));
                cam.transform.position = Vector3.Lerp(start, target, t);
                yield return null;
            }
            cam.transform.position = target;
        }

        yield return new WaitForSecondsRealtime(4f);

        if (cam != null)
        {
            cam.transform.SetParent(origParent, true);
            cam.transform.localPosition = origLocalPos;
        }

        ui.ClearBotWon();
        StartCurrentRound();
    }

    void FailCurrentRound()
    {
        roundActive = false;
        Time.timeScale = 0f;
        ui.ShowHud(false);
        ui.TimedOut();
        StartCoroutine(RestartRoundAfterDelay(3f));
    }

    IEnumerator RestartRoundAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        StartCurrentRound();
    }

    void ShowPreRoundPanel()
    {
        var cfg = CurrentRound();
        if (cfg == null) return;
        Time.timeScale = 0f;
        ui.OpenBriefing(cfg.title, cfg.instructions, cfg.trickScoreTarget,
                        cfg.useFlips ? "flips" : "bounces");
        ui.ShowHud(false);
    }

    void ShowVictoryPanel()
    {
        Time.timeScale = 0f;
        ui.ShowWin();
        ui.ShowHud(false);
    }

    void DeactivateAllBots()
    {
        if (bots == null) return;

        foreach (var b in bots)
            if (b != null) b.gameObject.SetActive(false);
    }

    void SetPlatformsPaused(bool paused)
    {
        if (movingPlatformsParent == null) return;

        foreach (var mp in movingPlatformsParent.GetComponentsInChildren<MovingPlatform>(true))
            mp.paused = paused;
        foreach (var vp in movingPlatformsParent.GetComponentsInChildren<VerticalPlatform>(true))
            vp.paused = paused;
    }

    void ResetEntity(PlayerControl pc, Vector3 startPos)
    {
        pc.GetComponent<RespawnController>()?.StopAllCoroutines();
        pc.transform.position = startPos;
        Physics2D.SyncTransforms();
        pc.GetComponent<WaypointTracker>()?.Clear();
        pc.GetComponent<Health>()?.SetMaxHealth();
        pc.GetComponent<RagdollController>()?.ResetForRespawn();
        pc.RecoverFromWipeout();
        pc.enabled = true;

        // the ragdoll hides these on death
        RagdollController.SetSpritesVisible(pc.transform, true);

        var wh = pc.GetComponent<WeaponHolder>();

        if (wh != null) {
            wh.DropWeapon();
            wh.enabled = true;
        }

        var rb = pc.GetComponent<Rigidbody2D>();

        if (rb != null) rb.linearVelocity = Vector2.zero;

        // reset bot navigation or it tries to re-fire nodes it already passed
        pc.GetComponent<AIControl>()?.ResetProgress();
        pc.ResetCombo();
    }

    RoundConfig CurrentRound()
    {
        if (rounds == null || rounds.Length == 0) return null;

        return rounds[Mathf.Clamp(currentRoundIdx, 0, rounds.Length - 1)];
    }
}
