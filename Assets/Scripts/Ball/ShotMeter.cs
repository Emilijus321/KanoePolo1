using UnityEngine;
public class ShotMeter : MonoBehaviour
{
    public Transform follow;
    public Vector2 offset = new Vector2(1.4f, 0.6f);
    public SpriteRenderer background;
    public SpriteRenderer fill;
    public SpriteRenderer perfectZone;
    public float height = 1.4f;
    public float width = 0.22f;
    public float showResultTime = 0.7f;

    [Header("Spalvos")]
    public Color chargingColor = Color.white;
    public Color perfectColor = new Color(0.2f, 0.9f, 0.3f);
    public Color goodColor = new Color(1f, 0.85f, 0.2f);
    public Color okColor = new Color(1f, 0.55f, 0.1f);
    public Color poorColor = new Color(0.9f, 0.2f, 0.2f);

    float value;
    float hideAt = -1f;
    bool showing;

    void Start()
    {
        SetVisible(false);
    }

    public void SetPerfectZone(float perfectFrom)
    {
        if (perfectZone == null) return;
        float zoneHeight = height * (1f - perfectFrom);
        perfectZone.transform.localScale = new Vector3(width * 1.4f, zoneHeight, 1f);
        perfectZone.transform.localPosition = new Vector3(0f, height / 2f - zoneHeight / 2f, 0f);
    }

    public void ShowCharging(float meter, bool late)
    {
        value = Mathf.Clamp01(meter);
        fill.color = late ? poorColor : chargingColor;
        hideAt = -1f;
        SetVisible(true);
    }

    public void ShowResult(ShotQuality quality)
    {
        switch (quality)
        {
            case ShotQuality.Perfect: fill.color = perfectColor; break;
            case ShotQuality.Good: fill.color = goodColor; break;
            case ShotQuality.Ok: fill.color = okColor; break;
            default: fill.color = poorColor; break;
        }
        hideAt = Time.time + showResultTime;
        SetVisible(true);
    }

    public void Hide()
    {
        SetVisible(false);
    }

    void LateUpdate()
    {
        if (!showing) return;

        if (hideAt > 0f && Time.time >= hideAt)
        {
            SetVisible(false);
            return;
        }

        if (follow != null) transform.position = (Vector2)follow.position + offset;
        transform.rotation = Quaternion.identity;

        background.transform.localScale = new Vector3(width, height, 1f);
        background.transform.localPosition = Vector3.zero;

        float h = height * value;
        fill.transform.localScale = new Vector3(width * 0.7f, h, 1f);
        fill.transform.localPosition = new Vector3(0f, -height / 2f + h / 2f, 0f);
    }

    void SetVisible(bool visible)
    {
        showing = visible;
        if (background != null) background.enabled = visible;
        if (fill != null) fill.enabled = visible;
        if (perfectZone != null) perfectZone.enabled = visible;
    }
}
