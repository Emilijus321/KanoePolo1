using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HalfTimePanel : MonoBehaviour
{
    [Header("Elementai")]
    public GameObject root;
    public TMP_Text timerText;
    public Button skipButton;

    [Header("Keitimai")]
    public Squad squad;
    public Button[] fieldButtons;
    public TMP_Text[] fieldLabels;
    public Button[] benchButtons;
    public TMP_Text[] benchLabels;
    public Color normalColor = new Color(0.18f, 0.2f, 0.24f);
    public Color selectedColor = new Color(1f, 0.54f, 0f);

    public bool IsOpen { get; private set; }

    readonly List<SquadMember> field = new List<SquadMember>();
    SquadMember selected;
    bool skipped;

    void Awake()
    {
        if (skipButton != null) skipButton.onClick.AddListener(() => skipped = true);

        for (int i = 0; i < fieldButtons.Length; i++)
        {
            int index = i;
            if (fieldButtons[i] != null) fieldButtons[i].onClick.AddListener(() => SelectField(index));
        }
        for (int i = 0; i < benchButtons.Length; i++)
        {
            int index = i;
            if (benchButtons[i] != null) benchButtons[i].onClick.AddListener(() => ChooseBench(index));
        }

        if (root != null) root.SetActive(false);
    }

    public IEnumerator Run(float duration)
    {
        IsOpen = true;
        skipped = false;
        selected = null;
        if (root != null) root.SetActive(true);
        Refresh();

        float timeLeft = duration;
        while (timeLeft > 0f && !skipped)
        {
            if (!PauseMenu.IsPaused)
            {
                timeLeft -= Time.deltaTime;
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.enterKey.wasPressedThisFrame) skipped = true;
            }

            if (timerText != null)
            {
                int s = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
                timerText.text = (s / 60) + ":" + (s % 60).ToString("00");
            }

            UpdateLabels();
            yield return null;
        }

        if (root != null) root.SetActive(false);
        IsOpen = false;
    }

    // ---------- Keitimai ----------

    void SelectField(int index)
    {
        if (index >= field.Count) return;
        selected = selected == field[index] ? null : field[index];
        Refresh();
    }

    void ChooseBench(int index)
    {
        if (selected == null || squad == null || index >= squad.bench.Count || squad.bench[index] == null) return;
        squad.SwapNow(selected, squad.bench[index]);
        selected = null;
        Refresh();
    }

    void Refresh()
    {
        field.Clear();
        if (squad != null) field.AddRange(squad.FieldMembers());

        for (int i = 0; i < fieldButtons.Length; i++)
        {
            bool has = i < field.Count;
            if (fieldButtons[i] == null) continue;
            fieldButtons[i].gameObject.SetActive(has);
            if (has) SetColor(fieldButtons[i], field[i] == selected ? selectedColor : normalColor);
        }

        int benchCount = squad != null ? squad.bench.Count : 0;
        for (int i = 0; i < benchButtons.Length; i++)
        {
            if (benchButtons[i] == null) continue;
            benchButtons[i].gameObject.SetActive(i < benchCount && squad.bench[i] != null);
            SetColor(benchButtons[i], normalColor);
        }

        UpdateLabels();
    }

    void UpdateLabels()
    {
        for (int i = 0; i < fieldLabels.Length && i < field.Count; i++)
            SetLabel(fieldLabels[i], field[i]);

        if (squad == null) return;
        for (int i = 0; i < benchLabels.Length && i < squad.bench.Count; i++)
            SetLabel(benchLabels[i], squad.bench[i]);
    }

    static void SetLabel(TMP_Text label, SquadMember m)
    {
        if (label == null || m == null) return;
        float main = m.Fatigue != null ? m.Fatigue.Main : 1f;
        label.text = m.name + "   " + Mathf.RoundToInt(main * 100f) + "%";
    }

    static void SetColor(Button b, Color c)
    {
        Image img = b.GetComponent<Image>();
        if (img != null) img.color = c;
    }
}