using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class HUDController : MonoBehaviour
{
    [Header("Duomenu saltiniai")]
    public GameManager game;
    public ScoreManager score;
    public RulesManager rules;

    [Header("Rezultatu juosta")]
    public TMP_Text clockText;         
    public TMP_Text periodText;         
    public Image teamAColorImage;      
    public TMP_Text teamAText;
    public TMP_Text scoreText;         
    public TMP_Text teamBText;
    public Image teamBColorImage;

    [Header("Atakos laikas")]
    public TMP_Text shotClockText;      
    public Image shotClockBox;         

    [Header("Pranesimai")]
    public TMP_Text messageText;

    [Header("Spalvos")]
    public Color teamAColor = new Color(0.18f, 0.42f, 0.85f);
    public Color teamBColor = new Color(0.85f, 0.2f, 0.2f);
    public string separatorColor = "#FF8A00";
    public float lowShotClock = 10f;
    public Color shotBoxColor = new Color(0.08f, 0.09f, 0.11f, 0.9f);
    public Color shotBoxLowColor = new Color(0.85f, 0.15f, 0.15f, 0.95f);

    float messageHideAt = -1f;

    void Awake()
    {
        if (messageText != null) messageText.enabled = false;
    }

    void Update()
    {
        if (game != null)
        {
            if (clockText != null) clockText.text = FormatClock(game.TimeLeft);
            if (periodText != null) periodText.text = Ordinal(game.CurrentPeriod);
        }

        if (score != null)
        {
            if (teamAText != null) teamAText.text = score.teamAName;
            if (teamBText != null) teamBText.text = score.teamBName;
            if (scoreText != null)
                scoreText.text = score.ScoreA + " <color=" + separatorColor + ">:</color> " + score.ScoreB;
        }

        if (teamAColorImage != null) teamAColorImage.color = teamAColor;
        if (teamBColorImage != null) teamBColorImage.color = teamBColor;

        if (rules != null)
        {
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, rules.ShotClock));
            if (shotClockText != null) shotClockText.text = seconds.ToString();
            if (shotClockBox != null)
                shotClockBox.color = rules.ShotClock <= lowShotClock ? shotBoxLowColor : shotBoxColor;
        }

        if (messageText != null && messageText.enabled && Time.unscaledTime >= messageHideAt)
            messageText.enabled = false;
    }

    public void ShowMessage(string text, float duration)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageText.enabled = true;
        messageHideAt = duration > 0f ? Time.unscaledTime + duration : float.MaxValue;
    }

    static string FormatClock(float seconds)
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
    static string Ordinal(int n)
    {
        if (n == 1) return "1ST";
        if (n == 2) return "2ND";
        if (n == 3) return "3RD";
        return n + "TH";
    }
}