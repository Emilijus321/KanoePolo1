using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class VestColor : MonoBehaviour
{
    [Tooltip("Liemenės spalva (pagrindinis atspalvis).")]
    public Color vestColor = new Color(0.78f, 0.16f, 0.16f);

    [Tooltip("Kiek pikselis turi būti 'mėlynesnis' už raudoną ir žalią, kad būtų laikomas liemene.")]
    [Range(0.1f, 0.6f)] public float blueThreshold = 0.25f;

    const float referenceBlue = 141f / 255f;
    static readonly Dictionary<(Sprite, Color), Sprite> recolored = new();
    static readonly HashSet<Sprite> generated = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache()
    {
        recolored.Clear();
        generated.Clear();
    }

    SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        Sprite current = sr.sprite;
        if (current == null || generated.Contains(current)) return;
        sr.sprite = GetRecolored(current);
    }

    Sprite GetRecolored(Sprite original)
    {
        var key = (original, vestColor);
        if (recolored.TryGetValue(key, out Sprite done) && done != null) return done;

        Texture2D src = original.texture;
        if (!src.isReadable)
        {
            Debug.LogWarning($"VestColor: paveikslėliui '{src.name}' neįjungtas Read/Write.");
            recolored[key] = original;
            return original;
        }

        Rect r = original.rect;
        int x = (int)r.x, y = (int)r.y, w = (int)r.width, h = (int)r.height;
        Color[] pixels = src.GetPixels(x, y, w, h);

        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            if (c.a <= 0f || c.b < 0.08f) continue;

            float other = Mathf.Max(c.r, c.g);
            if (c.b - other > blueThreshold * c.b)
            {
                float k = c.b / referenceBlue; 
                pixels[i] = new Color(vestColor.r * k, vestColor.g * k, vestColor.b * k, c.a);
            }
        }

        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = src.name + "_vest"
        };
        tex.SetPixels(pixels);
        tex.Apply();

        Vector2 pivot = new Vector2(original.pivot.x / r.width, original.pivot.y / r.height);
        Sprite result = Sprite.Create(tex, new Rect(0, 0, w, h), pivot,
                                      original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        result.name = original.name + "_vest";

        recolored[key] = result;
        generated.Add(result);
        return result;
    }
}