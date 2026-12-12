using UnityEngine;

public class StaminaBar : MonoBehaviour
{
    public Transform follow;
    public Vector2 offset = new Vector2(0f, -1.2f);
    public SpriteRenderer background;
    public SpriteRenderer fill;
    public float width = 1.4f;
    public float height = 0.16f;
    public float hideDelay = 1f;

    [Header("Spalvos")]
    public Color highColor = new Color(0.2f, 0.85f, 0.3f);
    public Color midColor = new Color(1f, 0.8f, 0.2f);
    public Color lowColor = new Color(0.9f, 0.25f, 0.2f);
    public Color exhaustedColor = new Color(0.5f, 0.5f, 0.5f);

    [Header("Pagrindine stamina (ratas)")]
    public bool alwaysShowRing = true;
    public SpriteRenderer mainRing;
    public float ringSize = 0.45f;
    public Vector2 ringOffset = new Vector2(-1f, 0f);
    public int ringResolution = 48;
    [Range(0f, 0.9f)] public float ringHole = 0.3f;
    [Range(0f, 1f)] public float ringLine = 0.82f;
    public Color ringBackColor = new Color(0f, 0f, 0f, 0.45f);
    public Color ringLineColor = Color.white;

    float value = 1f;
    float limit = 1f;
    bool exhausted;
    float lastNotFullTime = -10f;

    Texture2D ringTexture;
    Color[] ringPixels;
    int drawnStep = -1;

    public void SetValue(float stamina, bool isExhausted)
    {
        SetValue(stamina, 1f, isExhausted);
    }

    public void SetValue(float stamina, float maxStamina, bool isExhausted)
    {
        value = Mathf.Clamp01(stamina);
        limit = Mathf.Clamp01(maxStamina);
        exhausted = isExhausted;
    }

    void LateUpdate()
    {
        if (follow != null) transform.position = (Vector2)follow.position + offset;
        transform.rotation = Quaternion.identity;

        if (value < limit - 0.001f) lastNotFullTime = Time.time;
        bool barVisible = Time.time - lastNotFullTime < hideDelay;

        if (background != null) background.enabled = barVisible;
        if (fill != null) fill.enabled = barVisible;

        if (alwaysShowRing || barVisible) UpdateRing();
        if (mainRing != null) mainRing.enabled = alwaysShowRing || barVisible;

        if (!barVisible) return;

        background.transform.localScale = new Vector3(width, height, 1f);
        background.transform.localPosition = Vector3.zero;

        float w = width * value;
        fill.transform.localScale = new Vector3(w, height * 0.7f, 1f);
        fill.transform.localPosition = new Vector3(-width / 2f + w / 2f, 0f, 0f);

        if (exhausted) fill.color = exhaustedColor;
        else if (value > 0.5f) fill.color = highColor;
        else if (value > 0.25f) fill.color = midColor;
        else fill.color = lowColor;
    }

    // ---------- Ratas ----------

    void UpdateRing()
    {
        if (mainRing == null)
        {
            if (fill == null) return;
            GameObject ringObject = new GameObject("MainRing");
            ringObject.transform.SetParent(transform, false);
            mainRing = ringObject.AddComponent<SpriteRenderer>();
            mainRing.sortingLayerID = fill.sortingLayerID;
            mainRing.sortingOrder = fill.sortingOrder;
        }

        int res = Mathf.Max(8, ringResolution);
        if (ringTexture == null)
        {
            ringTexture = new Texture2D(res, res, TextureFormat.RGBA32, false);
            ringTexture.filterMode = FilterMode.Point;
            ringTexture.wrapMode = TextureWrapMode.Clamp;
            ringPixels = new Color[res * res];
            mainRing.sprite = Sprite.Create(ringTexture, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), res / ringSize);
        }

        mainRing.transform.localPosition = ringOffset;
        mainRing.transform.localScale = Vector3.one;

        int step = Mathf.RoundToInt(limit * 100f);
        if (step == drawnStep) return;
        drawnStep = step;

        Color fillColor = limit > 0.5f ? highColor : (limit > 0.25f ? midColor : lowColor);
        float center = (res - 1) / 2f;
        float outer = res / 2f;
        float inner = outer * ringHole;
        float line = outer * ringLine;

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color c = Color.clear;

                if (r <= outer && r >= inner)
                {
                    float angle = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    if (angle < 0f) angle += 360f;
                    bool filled = limit > 0f && angle / 360f <= limit;

                    c = filled ? fillColor : ringBackColor;
                    if (filled && Mathf.Abs(r - line) < 0.7f) c = ringLineColor;
                }
                ringPixels[y * res + x] = c;
            }
        }

        ringTexture.SetPixels(ringPixels);
        ringTexture.Apply();
    }
}