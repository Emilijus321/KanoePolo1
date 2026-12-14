using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class UIBuild
{
    public static TMP_FontAsset Font;
    public static Sprite PanelSprite;

    public static RectTransform Empty(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Box(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool rounded = true)
    {
        RectTransform rt = Empty(parent, name, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (rounded && PanelSprite != null)
        {
            img.sprite = PanelSprite;
            img.type = PanelSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        }
        return rt;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static TextMeshProUGUI Label(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
    {
        RectTransform rt = Empty(parent, "Text", pos, size);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (Font != null) t.font = Font;
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    public static Button CreateButton(Transform parent, string text, Vector2 pos, Vector2 size, Color color, Action onClick, float fontSize)
    {
        RectTransform rt = Box(parent, "Button", pos, size, color);
        Image img = rt.GetComponent<Image>();
        img.raycastTarget = true;

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.82f, 0.82f, 0.82f);
        cb.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        b.colors = cb;

        if (onClick != null) b.onClick.AddListener(() => onClick());
        if (!string.IsNullOrEmpty(text))
            Label(rt, text, Vector2.zero, size, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        return b;
    }
}