using System.Collections.Generic;
using UnityEngine;

public static class Art
{
    static readonly Dictionary<string, Sprite> cache = new();
    static Material additive;

    public static Sprite Get(string name, float pixelsPerUnit = 128f, float pivotY = 0.5f)
    {
        string key = $"{name}:{pixelsPerUnit}:{pivotY}";
        if (cache.TryGetValue(key, out Sprite s)) return s;
        var tex = Resources.Load<Texture2D>("Art/" + name);
        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, pivotY), pixelsPerUnit, 0, SpriteMeshType.FullRect);
        s.name = name;
        cache[key] = s;
        return s;
    }

    public static Material Glow
    {
        get
        {
            if (additive) return additive;
            additive = new Material(Shader.Find("Sprites/Default")) { mainTexture = Resources.Load<Texture2D>("Art/soft") };
            return additive;
        }
    }

    public static SpriteRenderer Place(string name, Transform parent, Sprite s, Vector3 local, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = s;
        r.sortingOrder = order;
        return r;
    }
}
