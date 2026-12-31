using System.Collections.Generic;
using UnityEngine;

public class BotView : MonoBehaviour
{
    static readonly string[] Names = { "Pip", "Hop", "Tug", "Whirl", "Mag", "Dash" };
    static readonly float[] Side = { 0.34f, 0.3f, 0.38f, 0.4f, 0.31f, 0.29f };
    static readonly float[] Badge = { 0.88f, 0.9f, 0.74f, 0.9f, 0.76f, 0.64f };

    readonly List<Transform> wheels = new();
    Transform pose, body, rotor, decal, bubble;
    Material primary, secondary;
    int bot = -1;
    float squash, spin, lean;

    public void Dress(int b, int paint, int sticker)
    {
        if (!pose)
        {
            pose = new GameObject("Pose").transform;
            pose.SetParent(transform, false);
            primary = new Material(Art.Flat);
            secondary = new Material(Art.Flat);
        }
        var spec = Catalog.Bots[b];
        primary.SetColor("_BaseColor", PixelUi.Hex(spec.primary[paint]));
        secondary.SetColor("_BaseColor", PixelUi.Hex(spec.secondary[paint]));
        if (b != bot)
        {
            bot = b;
            for (int i = pose.childCount - 1; i >= 0; i--) DestroyImmediate(pose.GetChild(i).gameObject);
            wheels.Clear();
            rotor = decal = null;
            body = Part("Bot_" + Names[b], Vector3.zero);
            body.GetComponent<MeshRenderer>().sharedMaterials = new[] { Art.Palette, primary, secondary };
            if (b is 0 or 4) wheels.Add(Part("Wheel", new Vector3(0f, 0.3f, 0f)));
            if (b == 5) foreach (float x in new[] { -0.3f, 0.3f }) wheels.Add(Part("Wheel", new Vector3(x, 0.27f, 0f)));
            if (b == 3) rotor = Part("Rotor", new Vector3(0f, 1.47f, 0f));
        }
        if (decal) DestroyImmediate(decal.gameObject);
        if (sticker == 0) return;
        decal = Part("Decal_" + sticker, new Vector3(-0.02f, Badge[b], -Side[b]));
    }

    Transform Part(string mesh, Vector3 at)
    {
        var go = new GameObject(mesh, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(pose, false);
        go.transform.localPosition = at;
        go.GetComponent<MeshFilter>().sharedMesh = Art.Mesh(mesh);
        go.GetComponent<MeshRenderer>().sharedMaterial = Art.Palette;
        return go.transform;
    }

    public void Kick(float s) => squash = s;

    public void Frame(in Body b, float speed, float dt, bool alive, bool blink, bool rocket)
    {
        transform.position = new Vector3(World.Snap(b.x), b.y, 0f);
        squash = Mathf.MoveTowards(squash, 0f, dt * 2.4f);
        float duck = b.ducking ? 0.56f : 1f, sy = duck * (1f - squash * 0.35f), sx = (b.ducking ? 1.14f : 1f) * (1f + squash * 0.2f);
        if (bot == 1 && b.grounded && !b.ducking) sy *= 0.93f + Mathf.Abs(Mathf.Sin(b.x * 1.6f)) * 0.14f;
        pose.localScale = Vector3.Lerp(pose.localScale, new Vector3(sx, sy, sx), 1f - Mathf.Exp(-dt * 30f));
        float want = rocket ? -28f : b.cable >= 0 ? Mathf.Sin(b.x * 0.9f) * 12f : b.grounded ? (b.Sliding ? 10f : -3f) : Mathf.Clamp(b.vy * 1.5f, -16f, 14f);
        lean = Mathf.Lerp(lean, want, 1f - Mathf.Exp(-dt * 14f));
        if (!alive) lean += dt * 520f;
        pose.localRotation = Quaternion.Euler(0f, 0f, lean);
        spin -= speed / 0.3f * Mathf.Rad2Deg * dt;
        foreach (var w in wheels) w.localRotation = Quaternion.Euler(0f, 0f, spin);
        if (rotor) rotor.localRotation = Quaternion.Euler(0f, spin * 1.7f, 0f);
        bool show = !blink || Time.time * 14f % 1f > 0.4f;
        if (pose.gameObject.activeSelf != show) pose.gameObject.SetActive(show);
    }

    public void Shield(int n)
    {
        if (!bubble)
        {
            bubble = Part("Bubble", Vector3.zero);
            bubble.SetParent(transform, false);
        }
        bubble.gameObject.SetActive(n > 0);
        bubble.localPosition = new Vector3(0f, 0.72f, 0.1f);
        bubble.localRotation = Quaternion.Euler(0f, 0f, Time.time * 60f);
        bubble.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 4f) * 0.04f);
    }
}
