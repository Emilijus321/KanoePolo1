using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class TournamentMatch : MonoBehaviour
{
    public static bool Pending;

    public static bool IsTournament => Pending && Tournament.ActiveMatch != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Pending = false;
    }

    // ---------- Nuorodos ----------
    [Header("Nuorodos (jei tuscia - suras pats)")]
    public GameManager game;
    public ScoreManager score;
    public HUDController hud;

    // ---------- Turnyras ----------
    [Header("Turnyras")]
    public string tournamentSceneName = "Tournament";
    public float returnDelay = 4f;
    public int forfeitGoals = 5;

    // ---------- Spalvos ----------
    [Header("Spalvos")]
    public float colorClashDistance = 0.35f;
    public Color lightAlternate = new Color(0.93f, 0.93f, 0.93f);
    public Color darkAlternate = new Color(0.12f, 0.12f, 0.12f);

    MatchRecord match;
    string userCode;
    string opponentCode;
    bool userIsHome;
    bool reported;

    void Awake()
    {
        AIDifficulty.OpponentRating = -1f;
        if (game == null) game = FindAnyObjectByType<GameManager>();
        if (score == null) score = FindAnyObjectByType<ScoreManager>();
        if (hud == null) hud = FindAnyObjectByType<HUDController>();

        if (!IsTournament)
        {
            enabled = false;
            return;
        }

        match = Tournament.ActiveMatch;
        userCode = Tournament.UserCode;
        userIsHome = match.home == userCode;
        opponentCode = userIsHome ? match.away : match.home;

        Color userColor = VestOf(userCode);
        Color opponentColor = VestOf(opponentCode);
        if (Distance(userColor, opponentColor) < colorClashDistance)
            opponentColor = Luminance(userColor) > 0.6f ? darkAlternate : lightAlternate;

        if (score != null)
        {
            score.teamAName = userCode;
            score.teamBName = opponentCode;
        }
        if (hud != null)
        {
            hud.teamAColor = userColor;
            hud.teamBColor = opponentColor;
        }
        if (game != null) game.goldenGoal = match.knockout;

        AIDifficulty.OpponentRating = Countries.Rating(opponentCode);

        ApplyVests(TeamSide.A, userColor);
        ApplyVests(TeamSide.B, opponentColor);
    }

    void OnEnable()
    {
        if (game != null) game.MatchEnded += OnMatchEnded;
    }

    void OnDisable()
    {
        if (game != null) game.MatchEnded -= OnMatchEnded;
    }

    // ---------- Liemenes ----------
    void ApplyVests(TeamSide team, Color color)
    {
        foreach (BallHandler h in FindObjectsByType<BallHandler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (h.team != team || h.GetComponent<SpriteRenderer>() == null) continue;
            VestColor v = h.GetComponent<VestColor>();
            if (v == null) v = h.gameObject.AddComponent<VestColor>();
            v.vestColor = color;
        }
    }

    // ---------- Pabaiga ----------
    void OnMatchEnded()
    {
        if (!reported) StartCoroutine(ReturnToTournament());
    }

    IEnumerator ReturnToTournament()
    {
        reported = true;
        yield return new WaitForSecondsRealtime(returnDelay);

        int userGoals = score != null ? score.ScoreA : 0;
        int opponentGoals = score != null ? score.ScoreB : 0;

        if (game != null && game.ForfeitLoser.HasValue)
        {
            if (game.ForfeitLoser.Value == TeamSide.A)
            {
                userGoals = 0;
                opponentGoals = Mathf.Max(opponentGoals, forfeitGoals);
            }
            else
            {
                opponentGoals = 0;
                userGoals = Mathf.Max(userGoals, forfeitGoals);
            }
        }

        bool overtime = game != null && game.WentToOvertime;
        if (userIsHome) Tournament.ReportUserResult(userGoals, opponentGoals, overtime);
        else Tournament.ReportUserResult(opponentGoals, userGoals, overtime);

        Pending = false;
        Time.timeScale = 1f;
        TournamentScreen.OpenHub = true;
        SceneManager.LoadScene(tournamentSceneName);
    }

    // ---------- Pagalbiniai ----------
    static Color VestOf(string code)
    {
        Country c = Countries.Get(code);
        return c != null ? c.vest : Color.gray;
    }

    static float Distance(Color a, Color b)
    {
        return Vector3.Distance(new Vector3(a.r, a.g, a.b), new Vector3(b.r, b.g, b.b));
    }

    static float Luminance(Color c)
    {
        return 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
    }
}