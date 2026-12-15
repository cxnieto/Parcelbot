using UnityEngine;

public class Parallax : MonoBehaviour
{
    public float factor = 0.2f;
    Transform a, b;
    float width;

    public static Parallax Create(string art, Transform parent, float y, float width, int order, float factor)
    {
        var root = new GameObject("Layer_" + art).transform;
        root.SetParent(parent, false);
        var layer = root.gameObject.AddComponent<Parallax>();
        Sprite s = Art.Get(art, 1920f / width, 0f);
        layer.a = Art.Place("A", root, s, new Vector3(0f, y, 0f), order).transform;
        layer.b = Art.Place("B", root, s, new Vector3(width, y, 0f), order).transform;
        layer.width = width;
        layer.factor = factor;
        return layer;
    }

    public void Scroll(float distance)
    {
        float shift = distance * factor;
        foreach (Transform t in new[] { a, b })
        {
            Vector3 p = t.localPosition;
            p.x -= shift;
            if (p.x <= -width) p.x += width * 2f;
            t.localPosition = p;
        }
    }
}
