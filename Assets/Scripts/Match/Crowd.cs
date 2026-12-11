using System.Collections.Generic;
using UnityEngine;

public class Crowd : MonoBehaviour
{
    [Header("Sirgalio kadrai (Cheer, pirmas kadras = sedi)")]
    public Sprite[] cheerFrames;
    public float cheerFps = 10f;
    public int cheerLoopFrom = 3;

    [Header("Tribunu paveikslelis (pikseliais)")]
    public float imageSize = 256f;
    public float pixelsPerUnit = 64f;
    public float[] seatColumns = { 37.5f, 48.5f, 58.5f, 69.5f, 80.5f, 90.5f, 101.5f, 112.5f, 142.5f, 153.5f, 164.5f, 174.5f, 185.5f, 196.5f, 206.5f, 217.5f };
    public float[] seatRows = { 79f, 104f, 128f, 152f, 176f };
    public float hipBelowSeatTop = 9f;
    public float rowLeft = 30f;
    public float rowRight = 226f;

    [Header("Sirgaliai")]
    [Range(0f, 1f)] public float fill = 0.7f;
    public float fanWorldScale = 0.75f;
    public float fanBodyBottomPx = 16f;
    public float sinkPx = 3f;
    public float standRisePx = 6f;
    public float maskHeightPx = 40f;
    [Range(0f, 1f)] public float shirtStartFraction = 0.48f;
    public Color[] shirtColors =
    {
        new Color(0.85f, 0.15f, 0.15f),
        new Color(0.95f, 0.8f, 0.15f),
        new Color(0.15f, 0.6f, 0.25f),
        new Color(0.15f, 0.35f, 0.85f),
        new Color(1f, 1f, 1f),
        new Color(0.25f, 0.25f, 0.28f),
        new Color(0.95f, 0.5f, 0.1f),
        new Color(0.55f, 0.25f, 0.7f)
    };

    [Header("Ivartis")]
    [Range(0f, 1f)] public float cheerChance = 0.85f;
    public float maxCheerDelay = 0.5f;
    public float cheerTime = 3f;
    public float standTime = 0.15f;

    [Header("Ramus judejimas")]
    public float minFidgetGap = 2f;
    public float maxFidgetGap = 7f;
    public float fidgetTime = 0.2f;
    [Range(0f, 1f)] public float fidgetRise = 0.35f;

    class Fan
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector3 sitPosition;
        public float riseDistance;
        public int color;
        public float rise;
        public float cheerStart = -1f;
        public float cheerEnd = -1f;
        public float nextFidget;
        public float fidgetEnd;
        public float fpsScale = 1f;
    }

    readonly List<Fan> fans = new List<Fan>();
    Sprite[][] framesByColor;
    Sprite maskSprite;

    void OnEnable() { Ball.GoalScored += OnGoal; }
    void OnDisable() { Ball.GoalScored -= OnGoal; }

    void Start()
    {
        if (cheerFrames == null || cheerFrames.Length == 0) return;

        BuildColoredFrames();
        maskSprite = CreateMaskSprite();

        foreach (Transform child in transform)
        {
            SpriteRenderer stand = child.GetComponent<SpriteRenderer>();
            if (stand != null) FillStand(stand);
        }
    }

    void BuildColoredFrames()
    {
        framesByColor = new Sprite[shirtColors.Length][];
        for (int c = 0; c < shirtColors.Length; c++)
        {
            framesByColor[c] = new Sprite[cheerFrames.Length];
            for (int f = 0; f < cheerFrames.Length; f++)
                framesByColor[c][f] = Recolor(cheerFrames[f], shirtColors[c]);
        }
    }

    Sprite Recolor(Sprite source, Color shirt)
    {
        Rect r = source.textureRect;
        int w = (int)r.width;
        int h = (int)r.height;
        Color[] pixels = source.texture.GetPixels((int)r.x, (int)r.y, w, h);
        int shirtStartRow = Mathf.RoundToInt(h * shirtStartFraction);

        for (int y = 0; y < h; y++)
        {
            if (h - 1 - y < shirtStartRow) continue;
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                Color p = pixels[i];
                if (p.a < 0.5f) continue;
                float min = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
                if (min < 0.45f || p.b < p.r) continue;

                float light = Mathf.Clamp01((p.r + p.g + p.b) / 3f * 1.1f);
                pixels[i] = new Color(shirt.r * light, shirt.g * light, shirt.b * light, p.a);
            }
        }

        Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
    }

    Sprite CreateMaskSprite()
    {
        Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] white = new Color[16];
        for (int i = 0; i < white.Length; i++) white[i] = Color.white;
        texture.SetPixels(white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 4f);
    }

    void FillStand(SpriteRenderer stand)
    {
        float fanLocalScale = fanWorldScale / Mathf.Max(0.01f, stand.transform.lossyScale.x);
        float fanPx = fanLocalScale / pixelsPerUnit;
        float half = imageSize / 2f;

        foreach (float row in seatRows)
        {
            float cutY = (half - (row + hipBelowSeatTop)) / pixelsPerUnit;

            GameObject maskObject = new GameObject("RowMask");
            maskObject.transform.SetParent(stand.transform, false);
            maskObject.transform.localPosition = new Vector3(((rowLeft + rowRight) / 2f - half) / pixelsPerUnit, cutY, 0f);
            maskObject.transform.localScale = new Vector3((rowRight - rowLeft) / pixelsPerUnit, (maskHeightPx + standRisePx) * fanPx, 1f);
            SpriteMask mask = maskObject.AddComponent<SpriteMask>();
            mask.sprite = maskSprite;

            foreach (float column in seatColumns)
            {
                if (Random.value > fill) continue;

                GameObject fanObject = new GameObject("Fan");
                fanObject.transform.SetParent(stand.transform, false);
                Vector3 sit = new Vector3((column - half) / pixelsPerUnit, cutY + (fanBodyBottomPx - sinkPx) * fanPx, 0f);
                fanObject.transform.localPosition = sit;
                fanObject.transform.localScale = new Vector3(fanLocalScale, fanLocalScale, 1f);

                SpriteRenderer sr = fanObject.AddComponent<SpriteRenderer>();
                sr.sortingLayerID = stand.sortingLayerID;
                sr.sortingOrder = stand.sortingOrder + 1;
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                sr.flipX = Random.value < 0.5f;

                Fan fan = new Fan
                {
                    transform = fanObject.transform,
                    renderer = sr,
                    sitPosition = sit,
                    riseDistance = standRisePx * fanPx,
                    color = Random.Range(0, shirtColors.Length),
                    nextFidget = Time.time + Random.Range(minFidgetGap, maxFidgetGap)
                };
                sr.sprite = framesByColor[fan.color][0];
                fans.Add(fan);
            }
        }
    }

    void OnGoal(Goal goal)
    {
        float now = Time.time;
        foreach (Fan fan in fans)
        {
            if (Random.value > cheerChance) continue;
            fan.cheerStart = now + Random.Range(0f, maxCheerDelay);
            fan.cheerEnd = fan.cheerStart + cheerTime + Random.Range(-0.5f, 0.5f);
            fan.fpsScale = Random.Range(0.85f, 1.15f);
        }
    }

    void Update()
    {
        if (framesByColor == null) return;

        float now = Time.time;
        int frameCount = cheerFrames.Length;
        int loopFrom = Mathf.Clamp(cheerLoopFrom, 1, frameCount - 1);

        foreach (Fan fan in fans)
        {
            bool cheering = now >= fan.cheerStart && now < fan.cheerEnd;

            if (!cheering && now >= fan.nextFidget)
            {
                fan.fidgetEnd = now + fidgetTime;
                fan.nextFidget = now + Random.Range(minFidgetGap, maxFidgetGap);
            }

            float target = cheering ? 1f : (now < fan.fidgetEnd ? fidgetRise : 0f);
            fan.rise = Mathf.MoveTowards(fan.rise, target, Time.deltaTime / standTime);
            fan.transform.localPosition = fan.sitPosition + Vector3.up * (fan.rise * fan.riseDistance);

            int frame = 0;
            if (cheering && frameCount > 1)
            {
                int step = (int)((now - fan.cheerStart) * cheerFps * fan.fpsScale);
                if (step < frameCount - 1) frame = step + 1;
                else frame = loopFrom + (step - (frameCount - 1)) % (frameCount - loopFrom);
            }
            fan.renderer.sprite = framesByColor[fan.color][frame];
        }
    }
}
