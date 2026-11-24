using UnityEngine;

// All in-game UI (briefing, HUD, race bars, end screens), drawn with IMGUI.
// RoundManager pushes state in through the public methods.
public class RoundUI : MonoBehaviour
{
    static readonly Color PlayerBarColor = new(0.25f, 1f, 0.25f);
    static readonly Color[] BotBarColors =
    {
        new(1f, 0.35f, 0.35f),
        new(1f, 0.75f, 0.2f),
        new(0.4f, 0.7f, 1f),
    };
    static readonly Color WarningYellow = new(1f, 0.85f, 0.2f);
    static readonly Color AlertRed = new(1f, 0.2f, 0.2f);

    const float RaceBarWidth = 280f, RaceBarHeight = 14f, RaceLabelWidth = 48f;
    const float UrgentTimeSeconds = 30f;

    // briefing
    string briefTitle, briefMsg;
    int briefTarget;
    bool preRound;

    bool showHud, gameWon, timeUp, botExtracted;

    // pushed in from RoundManager every frame during play
    int round, score, scoreTarget;
    string metricName = "Bounces";
    string metricWord = "bounces";
    float roundTimer = -1f;

    string blockedMsg;
    float blockedMsgUntil;

    string flipPopup;
    Vector3 flipPos;
    float flipStarted, flipEnds;

    // GUI.skin can only be read inside OnGUI, so these are built lazily on the first OnGUI call
    GUIStyle titleStyle, bodyStyle, hudStyle, comboStyle, timerStyle, popupStyle,
             warningStyle, bigAlertStyle, smallLabelStyle, raceLabelStyle, buttonStyle;
    Texture2D black, white;

    void OnEnable()  { PlayerControl.OnFlipsScored += FlipScored; }
    void OnDisable() { PlayerControl.OnFlipsScored -= FlipScored; }

    void FlipScored(Transform t, int count)
    {
        flipPopup   = count == 1 ? "+1 FLIP!" : $"+{count} FLIPS!";
        flipPos     = t.position + Vector3.up * 1.5f;
        flipStarted = Time.unscaledTime;
        flipEnds    = Time.unscaledTime + 1.4f;
    }

    public void ShowHud(bool on) { showHud = on; }

    public void OpenBriefing(string title, string msg, int target, string scoreLabel = "bounces")
    {
        briefTitle  = title;
        briefMsg    = msg;
        briefTarget = target;
        metricWord  = scoreLabel;
        preRound    = true;
        gameWon     = false;
    }

    public void CloseBriefing() { preRound = false; }

    public void ShowWin()
    {
        gameWon  = true;
        preRound = false;
    }

    public void UpdateHud(int roundNumber, int currentScore, int target, string label = "Bounces", float timeLeft = -1f)
    {
        round       = roundNumber;
        score       = currentScore;
        scoreTarget = target;
        metricName  = label;
        roundTimer  = timeLeft;
    }

    public void CantGoYet(int needed)
    {
        blockedMsg      = $"Need {needed} more {metricWord} before extracting!";
        blockedMsgUntil = Time.unscaledTime + 2.5f;
    }

    public void TimedOut()     { timeUp = true; }
    public void ClearTimeout() { timeUp = false; }
    public void BotWon()       { botExtracted = true; }
    public void ClearBotWon()  { botExtracted = false; }

    void OnGUI()
    {
        EnsureStyles();

        if (preRound) DrawBriefing();

        if (showHud && !preRound && !gameWon)
        {
            GUI.Label(new Rect(20, 20, 600, 40), $"Round {round}    {metricName}: {score}/{scoreTarget}", hudStyle);
            DrawRace();
            DrawCombo();
            DrawTimer();
            DrawPlayerInfo();
            DrawFlipPopup();

            if (Time.unscaledTime < blockedMsgUntil)
                GUI.Label(new Rect(0, Screen.height * 0.38f, Screen.width, 60), blockedMsg, warningStyle);
        }

        if (botExtracted) DrawEndBanner("BOT REACHED EXTRACTION!", 48, new Color(1f, 0.25f, 0.2f), 0.36f);
        if (timeUp)       DrawEndBanner("TIME'S UP!", 52, AlertRed, 0.38f);

        if (gameWon)
        {
            Overlay(0.9f);
            GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, 80), "VICTORY!", titleStyle);
            GUI.Label(new Rect(0, Screen.height * 0.5f, Screen.width, 60), "All 5 rounds complete.", bodyStyle);
        }
    }

    void DrawBriefing()
    {
        Overlay(0.85f);
        GUI.Label(new Rect(0, Screen.height * 0.20f, Screen.width, 80), briefTitle, titleStyle);
        GUI.Label(new Rect(Screen.width * 0.15f, Screen.height * 0.34f, Screen.width * 0.70f, Screen.height * 0.24f),
                  briefMsg, bodyStyle);
        GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 40), $"Target: {briefTarget} {metricWord}", bodyStyle);

        if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.72f, 240, 56), "Start Round", buttonStyle))
            RoundManager.Instance?.StartCurrentRound();
    }

    void DrawEndBanner(string text, int fontSize, Color color, float y)
    {
        Overlay(0.8f);
        bigAlertStyle.fontSize = fontSize;
        bigAlertStyle.normal.textColor = color;
        GUI.Label(new Rect(0, Screen.height * y, Screen.width, 80), text, bigAlertStyle);
        GUI.Label(new Rect(0, Screen.height * 0.54f, Screen.width, 40), "Round restarting...", bodyStyle);
    }

    // one progress bar per racer showing how far along the PathNode route they are
    void DrawRace()
    {
        var rm = RoundManager.Instance;
        if (rm == null) return;

        float startX = (Screen.width - (RaceLabelWidth + 6f + RaceBarWidth)) * 0.5f;
        float y = 14f;

        if (rm.Player != null)
            DrawRaceBar("You", rm.Player.transform, PlayerBarColor, startX, ref y);

        var bots = rm.Bots;
        if (bots == null) return;

        for (int i = 0; i < bots.Length && i < BotBarColors.Length; i++)
        {
            if (bots[i] != null && bots[i].gameObject.activeSelf)
                DrawRaceBar($"Bot {i + 1}", bots[i].transform, BotBarColors[i], startX, ref y);
        }
    }

    void DrawRaceBar(string label, Transform racer, Color fill, float startX, ref float y)
    {
        float barX = startX + RaceLabelWidth + 6f;
        DrawBar(new Rect(barX, y, RaceBarWidth, RaceBarHeight), PathProgress(racer), fill, 0.55f);
        GUI.Label(new Rect(startX, y, RaceLabelWidth, RaceBarHeight), label, raceLabelStyle);
        y += RaceBarHeight + 5f;
    }

    void DrawBar(Rect rect, float fraction, Color fill, float backgroundAlpha)
    {
        var prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, backgroundAlpha);
        GUI.DrawTexture(rect, black);
        if (fraction > 0f)
        {
            GUI.color = fill;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * fraction, rect.height), white);
        }
        GUI.color = prev;
    }

    static float PathProgress(Transform t)
    {
        int total = PathNode.All.Count;
        if (total == 0) return 0f;

        int passed = 0;
        foreach (var n in PathNode.All)
        {
            float dx = t.position.x - n.transform.position.x;
            if (n.lean >= 0 ? dx >= n.advanceRadius : dx <= -n.advanceRadius)
                passed++;
        }
        return (float)passed / total;
    }

    void DrawTimer()
    {
        if (roundTimer < 0f) return;

        // blink when time is nearly up
        bool urgent = roundTimer < UrgentTimeSeconds;
        float alpha = urgent && (int)(Time.unscaledTime * 2) % 2 == 0 ? 0.4f : 1f;
        int secs = Mathf.CeilToInt(roundTimer);

        var prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        timerStyle.normal.textColor = urgent ? AlertRed : Color.white;
        GUI.Label(new Rect(Screen.width - 200f, 20f, 180f, 40f), $"{secs / 60}:{secs % 60:D2}", timerStyle);
        GUI.color = prev;
    }

    void DrawCombo()
    {
        var pc = RoundManager.Instance?.Player;
        if (pc == null) return;

        int combo  = pc.ComboCount;
        int thresh = pc.TrickComboThreshold;
        bool ready = combo >= thresh;

        comboStyle.normal.textColor = ready ? new Color(0.3f, 1f, 0.3f) : new Color(1f, 0.85f, 0.3f);
        GUI.Label(new Rect(20, 62, 500, 28),
                  ready ? $"Combo: {combo}/{thresh}  — TRICK READY (press S)" : $"Combo: {combo}/{thresh}",
                  comboStyle);
    }

    void DrawPlayerInfo()
    {
        var player = RoundManager.Instance?.Player;
        if (player == null) return;

        const float barX = 20f;
        float barY = Screen.height - 50f;

        var health = player.GetComponent<Health>();
        if (health != null)
        {
            float frac = health.HealthFraction;
            GUI.Label(new Rect(barX, barY - 20f, 80f, 18f), "HEALTH", smallLabelStyle);
            var fill = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.15f, 0.85f, 0.15f), frac);
            DrawBar(new Rect(barX, barY, 180f, 16f), frac, fill, 0.6f);
        }

        var wh = player.GetComponent<WeaponHolder>();
        if (wh != null && wh.HasWeapon && wh.HeldGun != null)
        {
            int cur = wh.HeldGun.BulletsRemaining;
            int max = wh.HeldGun.Data != null ? wh.HeldGun.Data.maxBullets : cur;
            float y = barY - 50f;

            GUI.Label(new Rect(barX, y - 18f, 60f, 18f), "AMMO", smallLabelStyle);
            var prev = GUI.color;
            for (int i = 0; i < max; i++)
            {
                GUI.color = i < cur ? new Color(1f, 0.88f, 0.25f) : new Color(0.22f, 0.22f, 0.22f, 0.75f);
                GUI.DrawTexture(new Rect(barX + i * 18f, y, 14f, 14f), white);
            }
            GUI.color = prev;
        }
    }

    // "+2 FLIPS!" that floats up from the player and fades out
    void DrawFlipPopup()
    {
        if (Time.unscaledTime >= flipEnds || Camera.main == null) return;

        float elapsed = Time.unscaledTime - flipStarted;
        Vector3 sp = Camera.main.WorldToScreenPoint(flipPos);
        if (sp.z <= 0f) return;

        var prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(elapsed / (flipEnds - flipStarted)));
        GUI.Label(new Rect(sp.x - 100f, Screen.height - sp.y - elapsed * 80f, 200f, 44f), flipPopup, popupStyle);
        GUI.color = prev;
    }

    void Overlay(float alpha)
    {
        var prev = GUI.color;
        GUI.color = new Color(0, 0, 0, alpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), black);
        GUI.color = prev;
    }

    void EnsureStyles()
    {
        if (titleStyle != null) return;

        black = SolidTexture(Color.black);
        white = SolidTexture(Color.white);

        titleStyle      = Label(42, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        bodyStyle       = Label(22, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
        bodyStyle.wordWrap = true;
        hudStyle        = Label(24, FontStyle.Bold, TextAnchor.UpperLeft, Color.white);
        comboStyle      = Label(18, FontStyle.Normal, TextAnchor.UpperLeft, Color.white);
        timerStyle      = Label(28, FontStyle.Bold, TextAnchor.UpperRight, Color.white);
        popupStyle      = Label(30, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.15f));
        warningStyle    = Label(30, FontStyle.Bold, TextAnchor.MiddleCenter, WarningYellow);
        bigAlertStyle   = Label(48, FontStyle.Bold, TextAnchor.MiddleCenter, AlertRed);
        smallLabelStyle = Label(12, FontStyle.Bold, TextAnchor.UpperLeft, Color.white);
        raceLabelStyle  = Label(12, FontStyle.Bold, TextAnchor.MiddleRight, Color.white);
        buttonStyle     = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
    }

    static GUIStyle Label(int size, FontStyle style, TextAnchor anchor, Color color)
    {
        var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = style, alignment = anchor };
        s.normal.textColor = color;
        return s;
    }

    static Texture2D SolidTexture(Color c)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }
}
