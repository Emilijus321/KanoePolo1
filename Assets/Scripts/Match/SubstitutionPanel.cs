using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SubstitutionPanel : MonoBehaviour
{
    [Header("Elementai")]
    public GameObject root;
    public TMP_Text titleText;
    public TMP_Text timerText;
    public Button[] optionButtons;
    public TMP_Text[] optionLabels;

    [Header("Nustatymai")]
    public float autoChooseTime = 10f;
    public string titleFormat = "{0} pavargo \u2013 kas kei\u010dia?";
    public string timerFormat = "Automati\u0161kai po {0} s";

    public bool IsOpen { get; private set; }

    readonly List<SquadMember> options = new List<SquadMember>();
    Action<SquadMember> onChosen;
    SquadMember fallback;
    float timeLeft;

    void Awake()
    {
        for (int i = 0; i < optionButtons.Length; i++)
        {
            int index = i;
            if (optionButtons[i] != null) optionButtons[i].onClick.AddListener(() => Choose(index));
        }
        Hide();
    }

    public void Show(string outgoingName, List<SquadMember> choices, SquadMember auto, Action<SquadMember> callback)
    {
        options.Clear();
        options.AddRange(choices);
        onChosen = callback;
        fallback = auto;
        timeLeft = autoChooseTime;
        IsOpen = true;

        if (root != null) root.SetActive(true);
        if (titleText != null) titleText.text = string.Format(titleFormat, outgoingName);

        for (int i = 0; i < optionButtons.Length; i++)
        {
            bool has = i < options.Count;
            if (optionButtons[i] != null) optionButtons[i].gameObject.SetActive(has);
            if (!has || optionLabels == null || i >= optionLabels.Length || optionLabels[i] == null) continue;

            float main = options[i].Fatigue != null ? options[i].Fatigue.Main : 1f;
            optionLabels[i].text = (i + 1) + ". " + options[i].name + "   " + Mathf.RoundToInt(main * 100f) + "%";
        }
    }

    void Update()
    {
        if (!IsOpen || PauseMenu.IsPaused) return;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) Choose(0);
            else if (kb.digit2Key.wasPressedThisFrame) Choose(1);
            else if (kb.digit3Key.wasPressedThisFrame) Choose(2);
        }
        if (!IsOpen) return;

        timeLeft -= Time.deltaTime;
        if (timerText != null) timerText.text = string.Format(timerFormat, Mathf.CeilToInt(Mathf.Max(0f, timeLeft)));
        if (timeLeft <= 0f) Finish(fallback);
    }

    void Choose(int index)
    {
        if (!IsOpen || index < 0 || index >= options.Count) return;
        Finish(options[index]);
    }

    void Finish(SquadMember chosen)
    {
        Action<SquadMember> callback = onChosen;
        Hide();
        callback?.Invoke(chosen);
    }

    void Hide()
    {
        IsOpen = false;
        onChosen = null;
        if (root != null) root.SetActive(false);
    }
    public void Cancel()
    {
        Hide();
    }
}