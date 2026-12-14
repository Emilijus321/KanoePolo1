using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TournamentScreen : MonoBehaviour
{
    public static bool OpenHub;

    [Header("Scenos")]
    public string matchSceneName = "SampleScene";
    public string menuSceneName = "MainMenu";

    [Header("Isvaizda")]
    public TMP_FontAsset font;
    public Sprite panelSprite;
    public Color background = new Color(0.05f, 0.08f, 0.13f);
    public Color panelColor = new Color(0.1f, 0.14f, 0.21f, 0.95f);
    public Color headerColor = new Color(0.16f, 0.22f, 0.32f);
    public Color buttonColor = new Color(0.18f, 0.25f, 0.36f);
    public Color accent = new Color(1f, 0.54f, 0f);
    public Color userColor = new Color(1f, 0.82f, 0.29f);
    public Color qualifyColor = new Color(0.3f, 0.78f, 0.42f);
    public Color mutedColor = new Color(0.65f, 0.7f, 0.78f);

    [Header("Burtai")]
    public float drawStepDelay = 0.35f;

    enum View { Round1, Round2, Knockout, Standings }

    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    static readonly Color Silver = new Color(0.8f, 0.82f, 0.86f);
    static readonly Color Bronze = new Color(0.85f, 0.55f, 0.3f);

    RectTransform screen;
    string selectedCode;
    Button startButton;
    TextMeshProUGUI selectedLabel;
    readonly List<KeyValuePair<string, Image>> cards = new List<KeyValuePair<string, Image>>();
    bool skipDraw;
    string lastResult;

    // ---------- Paleidimas ----------
    void Start()
    {
        Time.timeScale = 1f;
        UIBuild.Font = font;
        UIBuild.PanelSprite = panelSprite;
        BuildCanvas();

        if (Tournament.Current == null) Tournament.Load();

        if (OpenHub && Tournament.Current != null)
        {
            OpenHub = false;
            lastResult = ResultLine(LastUserMatch());
            ShowHub(DefaultView());
        }
        else if (Tournament.Current != null) ShowResume();
        else ShowCountrySelect();
    }

    void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("TournamentCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = (RectTransform)canvasObject.transform;
        UIBuild.Stretch(UIBuild.Box(root, "Background", Vector2.zero, Vector2.zero, background, false));
        screen = UIBuild.Empty(root, "Screen", Vector2.zero, new Vector2(1920f, 1080f));

        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    void Clear()
    {
        StopAllCoroutines();
        cards.Clear();
        for (int i = screen.childCount - 1; i >= 0; i--) Destroy(screen.GetChild(i).gameObject);
    }

    void Title(string title, string subtitle)
    {
        UIBuild.Label(screen, title, new Vector2(0f, 480f), new Vector2(1800f, 70f), 52f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        if (!string.IsNullOrEmpty(subtitle))
            UIBuild.Label(screen, subtitle, new Vector2(0f, 425f), new Vector2(1800f, 44f), 30f, accent);
    }

    Button MakeButton(Transform parent, string text, Vector2 pos, Vector2 size, System.Action onClick, bool highlight = false)
    {
        return UIBuild.CreateButton(parent, text, pos, size, highlight ? accent : buttonColor, onClick, 28f);
    }

    RectTransform Flag(Transform parent, string code, Vector2 pos, Vector2 size)
    {
        RectTransform r = UIBuild.Box(parent, "Flag", pos, size, Color.white, false);
        Image img = r.GetComponent<Image>();
        Sprite s = Flags.Get(code);
        if (s != null) img.sprite = s;
        else
        {
            Country c = Countries.Get(code);
            img.color = c != null ? c.vest : Color.gray;
        }
        return r;
    }

    // ---------- Issaugotas turnyras ----------
    void ShowResume()
    {
        Clear();
        TournamentState t = Tournament.Current;
        Title("CANOE POLO WORLD CHAMPIONSHIP", "Saved tournament");

        RectTransform p = UIBuild.Box(screen, "Panel", new Vector2(0f, 60f), new Vector2(820f, 360f), panelColor);
        Flag(p, t.userCode, new Vector2(0f, 100f), new Vector2(120f, 80f));
        UIBuild.Label(p, Countries.Name(t.userCode), new Vector2(0f, 20f), new Vector2(760f, 56f), 40f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        string status = t.stage == TournamentStage.Finished
            ? "Finished " + Ordinal(Tournament.FinalPlace(t.userCode))
            : StageName(t.stage);
        UIBuild.Label(p, status, new Vector2(0f, -40f), new Vector2(760f, 44f), 30f, mutedColor);

        MakeButton(screen, "CONTINUE", new Vector2(0f, -200f), new Vector2(420f, 80f), () => ShowHub(DefaultView()), true);
        MakeButton(screen, "NEW TOURNAMENT", new Vector2(0f, -300f), new Vector2(420f, 80f), ShowConfirmNew);
        MakeButton(screen, "MAIN MENU", new Vector2(0f, -400f), new Vector2(420f, 80f), GoToMenu);
    }

    void ShowConfirmNew()
    {
        Clear();
        Title("NEW TOURNAMENT", null);
        UIBuild.Label(screen, "Start a new tournament?\nYour current tournament will be lost.", new Vector2(0f, 80f), new Vector2(1200f, 140f), 38f, Color.white);
        MakeButton(screen, "YES, START NEW", new Vector2(-230f, -120f), new Vector2(400f, 80f), ShowCountrySelect, true);
        MakeButton(screen, "CANCEL", new Vector2(230f, -120f), new Vector2(400f, 80f), ShowResume);
    }

    // ---------- Salies pasirinkimas ----------
    void ShowCountrySelect()
    {
        Clear();
        selectedCode = null;
        Title("CHOOSE YOUR COUNTRY", "24 nations - Canoe Polo World Championship");

        List<Country> list = new List<Country>(Countries.All);
        list.Sort((a, b) => b.rating.CompareTo(a.rating));

        const int cols = 6;
        Vector2 size = new Vector2(290f, 120f);
        for (int i = 0; i < list.Count; i++)
        {
            Country c = list[i];
            string code = c.code;
            int col = i % cols;
            int row = i / cols;
            Vector2 pos = new Vector2((col - (cols - 1) * 0.5f) * 305f, 270f - row * 140f);

            Button b = UIBuild.CreateButton(screen, "", pos, size, buttonColor, () => Select(code), 26f);
            Flag(b.transform, code, new Vector2(-92f, 0f), new Vector2(84f, 56f));
            UIBuild.Label(b.transform, c.name, new Vector2(52f, 18f), new Vector2(170f, 40f), 25f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
            UIBuild.Label(b.transform, "Rating " + c.rating, new Vector2(52f, -22f), new Vector2(170f, 34f), 21f, mutedColor, TextAlignmentOptions.Left);
            cards.Add(new KeyValuePair<string, Image>(code, b.GetComponent<Image>()));
        }

        selectedLabel = UIBuild.Label(screen, "Select a country", new Vector2(0f, -310f), new Vector2(1400f, 50f), 32f, mutedColor);
        startButton = MakeButton(screen, "START TOURNAMENT", new Vector2(0f, -410f), new Vector2(460f, 84f), StartTournament, true);
        startButton.interactable = false;
        MakeButton(screen, "BACK", new Vector2(-700f, -410f), new Vector2(260f, 84f),
            Tournament.Current != null ? (System.Action)ShowResume : GoToMenu);
    }

    void Select(string code)
    {
        selectedCode = code;
        foreach (KeyValuePair<string, Image> kv in cards) kv.Value.color = kv.Key == code ? accent : buttonColor;
        selectedLabel.text = "You will play as " + Countries.Name(code);
        selectedLabel.color = Color.white;
        startButton.interactable = true;
    }

    void StartTournament()
    {
        if (string.IsNullOrEmpty(selectedCode)) return;
        Tournament.StartNew(selectedCode);
        lastResult = null;
        ShowDraw();
    }

    // ---------- Burtai ----------
    void ShowDraw()
    {
        Clear();
        skipDraw = false;
        Title("GROUP DRAW", "Teams are drawn from 4 pots by strength");
        TextMeshProUGUI potLabel = UIBuild.Label(screen, "", new Vector2(0f, 360f), new Vector2(800f, 50f), 34f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);

        List<GroupData> groups = Tournament.Current.round1;
        RectTransform[] boxes = new RectTransform[groups.Count];
        for (int g = 0; g < groups.Count; g++)
        {
            int col = g % 3;
            int row = g / 3;
            boxes[g] = GroupBox(new Vector2((col - 1) * 600f, row == 0 ? 130f : -200f), new Vector2(560f, 300f), "GROUP " + groups[g].name);
        }

        Button skip = MakeButton(screen, "SKIP", new Vector2(760f, -440f), new Vector2(240f, 70f), () => skipDraw = true);
        StartCoroutine(RunDraw(boxes, potLabel, skip));
    }

    IEnumerator RunDraw(RectTransform[] boxes, TextMeshProUGUI potLabel, Button skip)
    {
        int[] filled = new int[boxes.Length];
        foreach (DrawStep step in Tournament.Current.draw)
        {
            potLabel.text = "POT " + (step.pot + 1);
            int slot = filled[step.group]++;
            float width = boxes[step.group].sizeDelta.x - 40f;
            RectTransform row = TeamRow(boxes[step.group], step.code, new Vector2(0f, 90f - slot * 58f), width);

            if (skipDraw) continue;

            float t = 0f;
            while (t < 0.15f)
            {
                t += Time.deltaTime;
                row.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, t / 0.15f);
                yield return null;
            }
            row.localScale = Vector3.one;
            yield return new WaitForSeconds(drawStepDelay);
        }

        potLabel.text = "DRAW COMPLETE";
        Destroy(skip.gameObject);
        MakeButton(screen, "CONTINUE", new Vector2(0f, -440f), new Vector2(420f, 80f), () => ShowHub(View.Round1), true);
    }

    RectTransform GroupBox(Vector2 pos, Vector2 size, string title)
    {
        RectTransform p = UIBuild.Box(screen, title, pos, size, panelColor);
        RectTransform h = UIBuild.Box(p, "Header", new Vector2(0f, size.y * 0.5f - 24f), new Vector2(size.x, 48f), headerColor);
        UIBuild.Label(h, title, Vector2.zero, new Vector2(size.x - 32f, 48f), 28f, accent, TextAlignmentOptions.Left, FontStyles.Bold);
        return p;
    }

    RectTransform TeamRow(Transform parent, string code, Vector2 pos, float width)
    {
        RectTransform r = UIBuild.Empty(parent, code, pos, new Vector2(width, 52f));
        Flag(r, code, new Vector2(-width * 0.5f + 36f, 0f), new Vector2(60f, 40f));
        bool user = code == Tournament.UserCode;
        UIBuild.Label(r, Countries.Name(code), new Vector2(30f, 0f), new Vector2(width - 100f, 50f), 28f,
            user ? userColor : Color.white, TextAlignmentOptions.Left, user ? FontStyles.Bold : FontStyles.Normal);
        return r;
    }

    // ---------- Turnyro langas ----------
    void ShowHub(View v)
    {
        Clear();
        TournamentState t = Tournament.Current;
        if (t == null)
        {
            ShowCountrySelect();
            return;
        }

        Title("CANOE POLO WORLD CHAMPIONSHIP", StageName(t.stage));

        string[] names = { "ROUND 1", "ROUND 2", "KNOCKOUT", "STANDINGS" };
        for (int i = 0; i < names.Length; i++)
        {
            View target = (View)i;
            MakeButton(screen, names[i], new Vector2(-450f + i * 300f, 350f), new Vector2(280f, 60f), () => ShowHub(target), target == v);
        }

        switch (v)
        {
            case View.Round1: DrawGroups(t.round1, 3, "Group stage"); break;
            case View.Round2: DrawGroups(t.round2, 2, "Second round starts after the group stage"); break;
            case View.Knockout: DrawKnockout(); break;
            case View.Standings: DrawStandings(); break;
        }

        BottomBar(v);
    }

    View DefaultView()
    {
        switch (Tournament.Current.stage)
        {
            case TournamentStage.Round1: return View.Round1;
            case TournamentStage.Round2: return View.Round2;
            case TournamentStage.Finished: return View.Standings;
            default: return View.Knockout;
        }
    }

    void DrawGroups(List<GroupData> groups, int cols, string emptyText)
    {
        if (groups.Count == 0)
        {
            UIBuild.Label(screen, emptyText, new Vector2(0f, 20f), new Vector2(1400f, 60f), 34f, mutedColor);
            return;
        }

        Vector2 size = cols == 3 ? new Vector2(590f, 290f) : new Vector2(800f, 250f);
        float spacingX = cols == 3 ? 610f : 830f;
        for (int i = 0; i < groups.Count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            float x = (col - (cols - 1) * 0.5f) * spacingX;
            float y = 140f - row * (size.y + 20f);
            Table(groups[i], new Vector2(x, y), size);
        }
    }

    void Table(GroupData g, Vector2 pos, Vector2 size)
    {
        RectTransform p = GroupBox(pos, size, "GROUP " + g.name);
        float left = -size.x * 0.5f;
        float right = size.x * 0.5f;
        float y = size.y * 0.5f - 70f;

        string[] heads = { "P", "W", "D", "L", "GOALS", "PTS" };
        float[] xs = { right - 300f, right - 255f, right - 210f, right - 165f, right - 95f, right - 30f };
        for (int i = 0; i < heads.Length; i++)
            UIBuild.Label(p, heads[i], new Vector2(xs[i], y), new Vector2(80f, 30f), 20f, mutedColor);

        List<StandingRow> rows = Tournament.Standings(g);
        for (int r = 0; r < rows.Count; r++)
        {
            StandingRow s = rows[r];
            float ry = y - 44f - r * 46f;
            bool user = s.code == Tournament.UserCode;
            Color c = user ? userColor : Color.white;

            if (r < 2) UIBuild.Box(p, "Qualify", new Vector2(left + 5f, ry), new Vector2(6f, 38f), qualifyColor, false);
            UIBuild.Label(p, (r + 1).ToString(), new Vector2(left + 30f, ry), new Vector2(30f, 40f), 24f, mutedColor);
            Flag(p, s.code, new Vector2(left + 76f, ry), new Vector2(48f, 32f));
            UIBuild.Label(p, Countries.Name(s.code), new Vector2(left + 115f + 80f, ry), new Vector2(160f, 40f), 22f, c,
                TextAlignmentOptions.Left, user ? FontStyles.Bold : FontStyles.Normal);

            string[] vals = { s.played.ToString(), s.won.ToString(), s.drawn.ToString(), s.lost.ToString(), s.goalsFor + ":" + s.goalsAgainst, s.points.ToString() };
            for (int i = 0; i < vals.Length; i++)
                UIBuild.Label(p, vals[i], new Vector2(xs[i], ry), new Vector2(i == 4 ? 90f : 46f, 40f), 24f,
                    i == 5 ? c : Color.white, TextAlignmentOptions.Center, i == 5 ? FontStyles.Bold : FontStyles.Normal);
        }
    }

    void DrawKnockout()
    {
        if (Tournament.Current.stage < TournamentStage.Quarterfinals)
            UIBuild.Label(screen, "Knockout stage starts after the second round", new Vector2(0f, -345f), new Vector2(1400f, 44f), 28f, mutedColor);

        UIBuild.Label(screen, "QUARTERFINALS", new Vector2(-720f, 285f), new Vector2(320f, 40f), 24f, mutedColor, TextAlignmentOptions.Center, FontStyles.Bold);
        UIBuild.Label(screen, "SEMIFINALS", new Vector2(-340f, 285f), new Vector2(320f, 40f), 24f, mutedColor, TextAlignmentOptions.Center, FontStyles.Bold);
        UIBuild.Label(screen, "MEDAL MATCHES", new Vector2(50f, 285f), new Vector2(320f, 40f), 24f, mutedColor, TextAlignmentOptions.Center, FontStyles.Bold);
        UIBuild.Label(screen, "5TH - 8TH PLACE", new Vector2(640f, 285f), new Vector2(640f, 40f), 24f, mutedColor, TextAlignmentOptions.Center, FontStyles.Bold);

        KnockoutBox("QF1", "QUARTERFINAL 1", new Vector2(-720f, 200f));
        KnockoutBox("QF3", "QUARTERFINAL 3", new Vector2(-720f, 70f));
        KnockoutBox("QF2", "QUARTERFINAL 2", new Vector2(-720f, -80f));
        KnockoutBox("QF4", "QUARTERFINAL 4", new Vector2(-720f, -210f));
        KnockoutBox("SF1", "SEMIFINAL 1", new Vector2(-340f, 135f));
        KnockoutBox("SF2", "SEMIFINAL 2", new Vector2(-340f, -145f));
        KnockoutBox("FINAL", "FINAL", new Vector2(50f, 100f));
        KnockoutBox("BRONZE", "BRONZE MEDAL", new Vector2(50f, -150f));
        KnockoutBox("PS1", "5-8 SEMIFINAL 1", new Vector2(480f, 200f));
        KnockoutBox("PS2", "5-8 SEMIFINAL 2", new Vector2(480f, 70f));
        KnockoutBox("P5", "5TH PLACE", new Vector2(800f, 200f));
        KnockoutBox("P7", "7TH PLACE", new Vector2(800f, 70f));
    }

    void KnockoutBox(string label, string title, Vector2 pos)
    {
        MatchRecord m = Tournament.FindMatch(label);
        RectTransform p = UIBuild.Box(screen, label, pos, new Vector2(300f, 110f), panelColor);
        UIBuild.Label(p, title + (m != null && m.overtime ? "   GG" : ""), new Vector2(0f, 38f), new Vector2(280f, 28f), 18f, accent, TextAlignmentOptions.Left, FontStyles.Bold);
        KnockoutLine(p, m, m != null ? m.home : null, m != null && m.played ? m.homeGoals.ToString() : "", new Vector2(0f, 4f));
        KnockoutLine(p, m, m != null ? m.away : null, m != null && m.played ? m.awayGoals.ToString() : "", new Vector2(0f, -34f));
    }

    void KnockoutLine(RectTransform p, MatchRecord m, string code, string score, Vector2 pos)
    {
        bool played = m != null && m.played;
        bool won = played && m.Winner == code;
        bool user = code != null && code == Tournament.UserCode;
        Color c = code == null ? mutedColor : user ? userColor : (played && !won ? mutedColor : Color.white);

        if (code != null) Flag(p, code, pos + new Vector2(-118f, 0f), new Vector2(42f, 28f));
        UIBuild.Label(p, code != null ? Countries.Name(code) : "TBD", pos + new Vector2(-10f, 0f), new Vector2(170f, 34f), 22f, c,
            TextAlignmentOptions.Left, won ? FontStyles.Bold : FontStyles.Normal);
        UIBuild.Label(p, score, pos + new Vector2(118f, 0f), new Vector2(50f, 34f), 24f, c, TextAlignmentOptions.Center, FontStyles.Bold);
    }

    void DrawStandings()
    {
        TournamentState t = Tournament.Current;
        if (t.stage != TournamentStage.Finished)
        {
            UIBuild.Label(screen, "Final standings will be available after the final", new Vector2(0f, 20f), new Vector2(1400f, 60f), 34f, mutedColor);
            return;
        }

        int place = Tournament.FinalPlace(t.userCode);
        UIBuild.Label(screen, Countries.Name(t.userCode) + " finished " + Ordinal(place), new Vector2(0f, 275f), new Vector2(1400f, 56f), 40f,
            place <= 3 ? MedalColor(place) : userColor, TextAlignmentOptions.Center, FontStyles.Bold);

        for (int i = 0; i < t.finalRanking.Count; i++)
        {
            int col = i / 12;
            int row = i % 12;
            string code = t.finalRanking[i];
            bool user = code == t.userCode;
            Vector2 pos = new Vector2(col == 0 ? -430f : 430f, 215f - row * 48f);

            Color rowColor = user ? new Color(userColor.r, userColor.g, userColor.b, 0.25f) : panelColor;
            RectTransform r = UIBuild.Box(screen, code, pos, new Vector2(780f, 44f), rowColor, false);
            UIBuild.Label(r, Ordinal(i + 1), new Vector2(-330f, 0f), new Vector2(90f, 40f), 24f, MedalColor(i + 1), TextAlignmentOptions.Center, FontStyles.Bold);
            Flag(r, code, new Vector2(-250f, 0f), new Vector2(48f, 32f));
            UIBuild.Label(r, Countries.Name(code), Vector2.zero, new Vector2(440f, 40f), 26f, user ? userColor : Color.white,
                TextAlignmentOptions.Left, user ? FontStyles.Bold : FontStyles.Normal);
        }
    }

    void BottomBar(View v)
    {
        TournamentState t = Tournament.Current;
        RectTransform bar = UIBuild.Box(screen, "BottomBar", new Vector2(0f, -440f), new Vector2(1840f, 110f), headerColor);
        MatchRecord next = Tournament.NextUserMatch();

        string info;
        if (t.stage == TournamentStage.Finished)
            info = "Tournament finished - " + Countries.Name(t.userCode) + " " + Ordinal(Tournament.FinalPlace(t.userCode));
        else if (next != null)
            info = "NEXT: " + MatchTitle(next) + "   " + Countries.Name(next.home) + " vs " + Countries.Name(next.away);
        else
            info = Countries.Name(t.userCode) + " has no more matches";

        UIBuild.Label(bar, info, new Vector2(-420f, 14f), new Vector2(960f, 44f), 28f, Color.white, TextAlignmentOptions.Left, FontStyles.Bold);
        if (!string.IsNullOrEmpty(lastResult))
            UIBuild.Label(bar, "Last result: " + lastResult, new Vector2(-420f, -26f), new Vector2(960f, 34f), 22f, mutedColor, TextAlignmentOptions.Left);

        if (t.stage == TournamentStage.Finished)
            MakeButton(bar, "NEW TOURNAMENT", new Vector2(450f, 0f), new Vector2(330f, 72f), ShowConfirmNew, true);
        else if (next != null)
        {
            MakeButton(bar, "PLAY", new Vector2(330f, 0f), new Vector2(220f, 72f), PlayMatch, true);
            MakeButton(bar, "SIMULATE", new Vector2(570f, 0f), new Vector2(220f, 72f), SimulateUserMatch);
        }
        else
            MakeButton(bar, "SIMULATE TO END", new Vector2(450f, 0f), new Vector2(330f, 72f), SimulateRest, true);

        MakeButton(bar, "MAIN MENU", new Vector2(800f, 0f), new Vector2(200f, 72f), GoToMenu);
    }

    // ---------- Veiksmai ----------
    void PlayMatch()
    {
        if (Tournament.BeginNextUserMatch() == null) return;
        TournamentMatch.Pending = true;
        SceneManager.LoadScene(matchSceneName);
    }

    void SimulateUserMatch()
    {
        MatchRecord m = Tournament.BeginNextUserMatch();
        if (m == null) return;

        MatchRecord sim = new MatchRecord { home = m.home, away = m.away, knockout = m.knockout };
        MatchSimulator.Play(sim);
        Tournament.ReportUserResult(sim.homeGoals, sim.awayGoals, sim.overtime);
        lastResult = ResultLine(Tournament.GetMatch(m.id));
        ShowHub(DefaultView());
    }

    void SimulateRest()
    {
        Tournament.SimulateToEnd(false);
        ShowHub(DefaultView());
    }

    void GoToMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }

    // ---------- Tekstai ----------
    static MatchRecord LastUserMatch()
    {
        MatchRecord last = null;
        foreach (MatchRecord m in Tournament.Current.matches)
            if (m.played && m.Involves(Tournament.UserCode) && (last == null || m.round >= last.round)) last = m;
        return last;
    }
    static string StageName(TournamentStage stage)
    {
        switch (stage)
        {
            case TournamentStage.Round1: return "Group stage";
            case TournamentStage.Round2: return "Second round";
            case TournamentStage.Quarterfinals: return "Quarterfinals";
            case TournamentStage.Semifinals: return "Semifinals";
            case TournamentStage.Finals: return "Medal matches";
            default: return "Tournament finished";
        }
    }

    public static string MatchTitle(MatchRecord m)
    {
        if (!m.knockout)
        {
            int round = m.stage == TournamentStage.Round1 ? m.round : m.round - 3;
            return "Group " + m.group + " - Round " + round;
        }
        if (m.label.StartsWith("QF")) return "Quarterfinal";
        if (m.label.StartsWith("SF")) return "Semifinal";
        if (m.label.StartsWith("PS")) return "5th-8th place semifinal";
        switch (m.label)
        {
            case "P5": return "5th place match";
            case "P7": return "7th place match";
            case "BRONZE": return "Bronze medal match";
            case "FINAL": return "Final";
        }
        return m.label;
    }

    static string ResultLine(MatchRecord m)
    {
        if (m == null) return "";
        return Countries.Name(m.home) + " " + m.homeGoals + ":" + m.awayGoals + " " + Countries.Name(m.away) + (m.overtime ? " (golden goal)" : "");
    }

    static string Ordinal(int n)
    {
        if (n <= 0) return "-";
        int mod100 = n % 100;
        string suffix = mod100 >= 11 && mod100 <= 13 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th";
        return n + suffix;
    }

    static Color MedalColor(int place)
    {
        return place == 1 ? Gold : place == 2 ? Silver : place == 3 ? Bronze : Color.white;
    }
}
