using UnityEngine;

[DefaultExecutionOrder(200)]
public class SetPieceMarker : MonoBehaviour
{
    // ---------- Nuorodos ----------
    [Header("Nuorodos (jei tuscia - suras pats)")]
    public Ball ball;
    public OutOfBounds outOfBounds;
    public PlayerSwitcher switcher;

    // ---------- Isvaizda ----------
    [Header("Isvaizda")]
    public Color waitColor = new Color(1f, 0.85f, 0.2f, 1f);
    public Color readyColor = new Color(0.3f, 1f, 0.4f, 1f);
    public float ringWidth = 0.15f;
    [Range(0f, 1f)] public float fillAlpha = 0.15f;
    public float pulseSpeed = 4f;
    [Range(0f, 1f)] public float minAlpha = 0.35f;
    public int sortingOrder = -3;

    SpriteRenderer ring;

    void Awake()
    {
        if (ball == null) ball = FindAnyObjectByType<Ball>();
        if (outOfBounds == null) outOfBounds = FindAnyObjectByType<OutOfBounds>();
        if (switcher == null) switcher = FindAnyObjectByType<PlayerSwitcher>();

        float radius = outOfBounds != null ? outOfBounds.spotRadius : 1.5f;
        ring = CreateRing("SetPieceRing", radius);
    }

    void LateUpdate()
    {
        bool show = OutOfBounds.SetPieceActive && IsMyTeam(OutOfBounds.SetPieceTeam);
        ring.enabled = show;
        if (!show) return;

        Vector2 spot = OutOfBounds.SetPieceSpot;
        float radius = outOfBounds != null ? outOfBounds.spotRadius : 1.5f;
        ring.transform.position = spot;

        float pulse = Mathf.Lerp(minAlpha, 1f, (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f);
        bool ready = TakerInside(spot, radius, OutOfBounds.SetPieceTeam);
        Color c = ready ? readyColor : waitColor;
        c.a *= ready ? 1f : pulse;
        ring.color = c;
    }

    // ---------- Pagalbiniai ----------
    bool IsMyTeam(TeamSide team)
    {
        return switcher == null || switcher.team == team;
    }

    bool TakerInside(Vector2 center, float radius, TeamSide team)
    {
        if (ball == null || ball.Owner == null || ball.Owner.team != team) return false;
        return Vector2.Distance(ball.Owner.transform.position, center) <= radius;
    }

    SpriteRenderer CreateRing(string ringName, float radius)
    {
        GameObject go = new GameObject(ringName);
        go.transform.SetParent(transform, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = BuildRingSprite(radius);
        sr.sortingOrder = sortingOrder;
        sr.enabled = false;
        return sr;
    }

    Sprite BuildRingSprite(float radius)
    {
        const int size = 256;
        float ppu = size / (radius * 2f);
        float outer = size * 0.5f - 1f;
        float inner = outer - Mathf.Max(1f, ringWidth * ppu);
        float center = (size - 1) * 0.5f;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float ringA = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                float fill = d < inner ? fillAlpha : 0f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Max(ringA, fill));
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
    }
}
