using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class BallSprint : MonoBehaviour
{
    [Header("Dalyviai")]
    public RhythmPaddle sprinterA;
    public RhythmPaddle sprinterB;
    public Ball ball;
    public HUDController hud;
    public PlayerSwitcher switcher;
    public TeamLineup[] lineups;

    [Header("Startas")]
    public Vector2 readyTime = new Vector2(1.5f, 3.5f);
    public float falseStartPenalty = 1f;
    public float throwInHeight = 2.5f;
    public float throwInSpread = 1f;

    [Header("Kova del kamuolio")]
    public float duelDistance = 2.5f;
    public float duelMarkerSpeed = 1.6f;
    [Range(0.05f, 0.5f)] public float greenZone = 0.15f;
    public float duelTimeout = 3f;
    [Range(0f, 1f)] public float aiDuelSkill = 0.5f;

    [Header("Sasaja")]
    public GameObject duelPanel;
    public RectTransform duelMarker;
    public RectTransform duelGreenZone;
    public float duelBarWidth = 600f;

    [Header("Uzrasai")]
    public string readyText = "Get ready...";
    public string falseStartText = "False start!";
    public string goText = "GO!";
    public string duelText = "Fight for the ball!";
    public string wonText = "Your ball!";
    public string lostText = "Opponents won the ball";

    public bool Running { get; private set; }

    bool duelPlayerWon;

    void Awake()
    {
        if (ball == null) ball = FindFirstObjectByType<Ball>();
        if (hud == null) hud = FindFirstObjectByType<HUDController>();
        if (switcher == null) switcher = FindFirstObjectByType<PlayerSwitcher>();
        if (lineups == null || lineups.Length == 0)
            lineups = FindObjectsByType<TeamLineup>(FindObjectsSortMode.None);
        if (duelPanel != null) duelPanel.SetActive(false);
    }

    public IEnumerator Run()
    {
        if (sprinterA == null || sprinterB == null || ball == null) yield break;
        Running = true;

        foreach (TeamLineup l in lineups) if (l != null) l.Lineup();

        RhythmPaddle paddleA = ResolveSprinter(sprinterA);
        RhythmPaddle paddleB = ResolveSprinter(sprinterB);
        if (paddleA == null || paddleB == null) { Running = false; yield break; }

        BallHandler a = paddleA.GetComponent<BallHandler>();
        BallHandler b = paddleB.GetComponent<BallHandler>();

        int aIndex = switcher != null ? switcher.players.IndexOf(a) : -1;
        if (switcher != null)
        {
            if (aIndex >= 0) switcher.Select(aIndex);
            switcher.Locked = true;
        }
        SetHuman(a, false);
        ball.ResetToCenter();
        ball.PickupLocked = true;

        Message(readyText, 99f);
        float whistleAt = Time.time + Random.Range(readyTime.x, readyTime.y);
        bool falseStart = false;
        while (Time.time < whistleAt)
        {
            if (!falseStart && !PauseMenu.IsPaused && StrokePressed())
            {
                falseStart = true;
                Message(falseStartText, 99f);
            }
            yield return null;
        }

        Message(goText, 1f);
        GameSounds.PlayWhistle();
        Vector2 spot = new Vector2(0f, Random.Range(-throwInSpread, throwInSpread));
        ball.ThrowIn(spot, throwInHeight);
        paddleA.Begin(ball.transform, false, falseStart ? falseStartPenalty : 0f);
        paddleB.Begin(ball.transform, true, 0f);

        BallHandler first = null;
        while (first == null)
        {
            if (Arrived(a)) first = a;
            else if (Arrived(b)) first = b;
            yield return null;
        }

        paddleA.End();
        paddleB.End();

        BallHandler other = first == a ? b : a;
        BallHandler winner = first;
        if (Vector2.Distance(other.ReachCenter, ball.transform.position) <= duelDistance)
        {
            Stop(a);
            Stop(b);
            yield return StartCoroutine(Duel());
            winner = duelPlayerWon ? a : b;
        }

        ball.GiveTo(winner);
        Message(winner == a ? wonText : lostText, 1.5f);

        if (switcher != null)
        {
            switcher.Locked = false;
            if (aIndex >= 0) switcher.Select(aIndex);
        }
        else SetHuman(a, true);

        Running = false;
    }

    // ---------- Plaukiko parinkimas ----------
    RhythmPaddle ResolveSprinter(RhythmPaddle preferred)
    {
        BallHandler h = preferred.GetComponent<BallHandler>();
        if (Available(h)) return preferred;

        TeamSide team = h != null ? h.team : TeamSide.A;
        BallHandler best = null;
        float bestDist = float.MaxValue;

        foreach (BallHandler c in BallHandler.All)
        {
            if (c == null || c.team != team || !Available(c) || IsKeeper(c)) continue;
            float d = ((Vector2)c.transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = c; }
        }

        if (best == null) return null;

        RhythmPaddle paddle = best.GetComponent<RhythmPaddle>();
        if (paddle == null)
        {
            paddle = best.gameObject.AddComponent<RhythmPaddle>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(preferred), paddle);
        }
        return paddle;
    }

    static bool Available(BallHandler h)
    {
        if (h == null || !h.isActiveAndEnabled) return false;
        SquadMember m = h.GetComponent<SquadMember>();
        return m == null || (!m.OnBench && !m.IsLeaving);
    }

    bool IsKeeper(BallHandler h)
    {
        Goalkeeper gk = h.GetComponent<Goalkeeper>();
        if (gk != null && gk.IsGoalkeeping) return true;

        foreach (TeamLineup l in lineups)
            if (l != null && l.team == h.team && l.goalkeeper == h.transform) return true;
        return false;
    }

    // ---------- Kova del kamuolio ----------
    IEnumerator Duel()
    {
        Message(duelText, duelTimeout);
        if (duelPanel != null) duelPanel.SetActive(true);
        if (duelGreenZone != null)
            duelGreenZone.sizeDelta = new Vector2(greenZone * duelBarWidth, duelGreenZone.sizeDelta.y);

        float start = Time.time;
        float playerScore = 1f;
        while (Time.time - start < duelTimeout)
        {
            float p = Mathf.PingPong((Time.time - start) * duelMarkerSpeed, 1f);
            if (duelMarker != null)
                duelMarker.anchoredPosition = new Vector2((p - 0.5f) * duelBarWidth, duelMarker.anchoredPosition.y);

            if (!PauseMenu.IsPaused && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                playerScore = Mathf.Abs(p - 0.5f);
                break;
            }
            yield return null;
        }

        float aiScore = Random.Range(0f, 0.5f) * (1.15f - aiDuelSkill);
        duelPlayerWon = playerScore < aiScore || (playerScore == aiScore && Random.value < 0.5f);

        yield return new WaitForSeconds(0.6f);
        if (duelPanel != null) duelPanel.SetActive(false);
    }

    // ---------- Pagalbiniai ----------
    bool Arrived(BallHandler h)
    {
        return ball.Height <= h.reachHeight &&
               Vector2.Distance(h.ReachCenter, ball.transform.position) <= h.reachRadius;
    }

    static bool StrokePressed()
    {
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame);
    }

    static void Stop(BallHandler h)
    {
        Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    static void SetHuman(BallHandler h, bool on)
    {
        h.playerControlled = on;
        KayakController k = h.GetComponent<KayakController>();
        if (k != null)
        {
            k.playerControlled = on;
            k.SetAIInput(0f, 0f);
        }
    }

    void Message(string text, float duration)
    {
        if (hud != null) hud.ShowMessage(text, duration);
    }
}