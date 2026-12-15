using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public enum Kind { Chimney, AirCon, Vent, Drone, Parcel }

    public Kind Type { get; private set; }
    public Rect LocalBox { get; private set; }
    public bool Collected { get; set; }
    float baseY, phase;

    public static Obstacle Create(Transform parent, Kind kind, float x, float groundY, float height = 0f)
    {
        var go = new GameObject(kind.ToString());
        go.transform.SetParent(parent, false);
        var o = go.AddComponent<Obstacle>();
        o.Type = kind;
        o.phase = Random.value * 6f;

        switch (kind)
        {
            case Kind.Chimney:
                Art.Place("Art", go.transform, Art.Get("chimney", 160f, 0f), Vector3.zero, 6);
                o.LocalBox = new Rect(-0.36f, 0f, 0.72f, 1.42f);
                break;
            case Kind.AirCon:
                Art.Place("Art", go.transform, Art.Get("ac", 200f, 0f), Vector3.zero, 6);
                o.LocalBox = new Rect(-0.55f, 0f, 1.1f, 0.78f);
                break;
            case Kind.Vent:
                Art.Place("Art", go.transform, Art.Get("vent", 200f, 0f), Vector3.zero, 6);
                o.LocalBox = new Rect(-0.22f, 0f, 0.44f, 0.5f);
                break;
            case Kind.Drone:
                Art.Place("Art", go.transform, Art.Get("drone", 200f), Vector3.zero, 7);
                o.LocalBox = new Rect(-0.36f, -0.25f, 0.72f, 0.4f);
                height = 1.33f;
                break;
            case Kind.Parcel:
                Art.Place("Art", go.transform, Art.Get("parcel", 160f), Vector3.zero, 8);
                o.LocalBox = new Rect(-0.3f, -0.3f, 0.6f, 0.6f);
                break;
        }

        o.LocalBox = new Rect(o.LocalBox.x * Bot.Scale, o.LocalBox.y * Bot.Scale, o.LocalBox.width * Bot.Scale, o.LocalBox.height * Bot.Scale);
        go.transform.localScale = Vector3.one * Bot.Scale;
        o.baseY = groundY + (kind == Kind.Drone ? height * Bot.Scale : height);
        go.transform.position = new Vector3(x, o.baseY, 0f);
        return o;
    }

    public Rect WorldBox
    {
        get
        {
            Vector2 p = transform.position;
            return new Rect(p.x + LocalBox.x, p.y + LocalBox.y, LocalBox.width, LocalBox.height);
        }
    }

    void Update()
    {
        if (Type != Kind.Drone && Type != Kind.Parcel) return;
        float t = Time.time * (Type == Kind.Drone ? 4f : 3f) + phase;
        Vector3 p = transform.position;
        p.y = baseY + Mathf.Sin(t) * (Type == Kind.Drone ? 0.06f : 0.12f);
        transform.position = p;
        if (Type == Kind.Parcel) transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.8f) * 8f);
    }
}
