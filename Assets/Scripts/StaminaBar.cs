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

    float value = 1f;
    bool exhausted;
    float lastNotFullTime = -10f;

    public void SetValue(float stamina, bool isExhausted)
    {
        value = Mathf.Clamp01(stamina);
        exhausted = isExhausted;
    }

    void LateUpdate()
    {
        if (value < 0.999f) lastNotFullTime = Time.time;
        bool visible = Time.time - lastNotFullTime < hideDelay;

        if (background != null) background.enabled = visible;
        if (fill != null) fill.enabled = visible;
        if (!visible) return;

        if (follow != null) transform.position = (Vector2)follow.position + offset;
        transform.rotation = Quaternion.identity;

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
}