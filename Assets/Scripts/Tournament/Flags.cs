using System.Collections.Generic;
using UnityEngine;

public static class Flags
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache()
    {
        cache.Clear();
    }

    public static Sprite Get(string code)
    {
        if (string.IsNullOrEmpty(code)) return null;
        if (!cache.TryGetValue(code, out Sprite sprite))
        {
            sprite = Resources.Load<Sprite>("Flags/" + code);
            cache[code] = sprite;
        }
        return sprite;
    }
}