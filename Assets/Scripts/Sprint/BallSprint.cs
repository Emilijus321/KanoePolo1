using System.Collections;
using TMPro;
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
    public TMP_Text rhythmText;
    public GameObject duelPanel;
    public RectTransform duelMarker;
    public RectTransform duelGreenZone;
    public float duelBarWidth = 600f;

    [Header("Garsai")]
    public AudioSource audioSource;
    public AudioClip whistleClip;

    [Header("Uzrasai")]
    public string readyText = "Pasiruo\u0161ti...";
    public string falseStartText = "Falstartas!";
    public string goText = "PIRMYN!";
    public string duelText = "Kova d\u0117l kamuolio!";
    public string wonText = "Kamuolys j\u016bs\u0173!";
    public string lostText = "Kamuol\u012f pa\u0117m\u0117 var\u017eovai";

    public bool Running { get; private set; }

    bool duelPlayerWon;

    void Awake()
    {
        if (ball == null) ball = FindFirstObjectByType<Ball>();
        if (hud == null) hud = FindFirstObjectByType<HUDController>();
        if (switcher == null) switcher = FindFirstObjectByType<PlayerSwitcher>();
        if (lineups == null || lineups.Length == 0)
            lineups = FindObjectsByType<TeamLineup>(FindObjectsSortMode.None);
        if (rhythmText != null) rhythmText.gameObject.SetActive(false);
        if (duelPanel != null) duelPanel.SetActive(false);
    }

    public IEnumerator Run()
    {
        if (sprinterA == null || sprinterB == null || ball == null) yield break;
        Running = true;

        BallHandler a = sprinterA.GetComponent<BallHandler>();
        BallHandler b = sprinterB.GetComponent<BallHandler>();

        foreach (TeamLineup l in lineups) if (l != null) l.Lineup();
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
        if (audioSource != null && whistleClip != null) audioSource.PlayOneShot(whistleClip);
        Vector2 spot = new Vector2(0f, Random.Range(-throwInSpread, throwInSpread));
        ball.ThrowIn(spot, throwInHeight);
        sprinterA.Begin(ball.transform, false, falseStart ? falseStartPenalty : 0f);
        sprinterB.Begin(ball.transform, true, 0f);
        if (rhythmText != null) rhythmText.gameObject.SetActive(true);

        BallHandler first = null;
        while (first == null)
        {
            UpdateRhythmText();
            if (Arrived(a)) first = a;
            else if (Arrived(b)) first = b;
            yield return null;
        }

        sprinterA.End();
        sprinterB.End();
        if (rhythmText != null) rhythmText.gameObject.SetActive(false);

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

    void UpdateRhythmText()
    {
        if (rhythmText == null) return;
        rhythmText.text = "<color=#FF8A00>A</color> ir <color=#FF8A00>D</color> paeiliui ritmu     Serija x" +
                          sprinterA.Combo + "\n" + sprinterA.LastFeedback;
    }
}