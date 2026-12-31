using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class World : MonoBehaviour
{
    const float Tile = 4f, Behind = 16f, Ahead = 26f, Distance = 28f, Fov = 20.1f, Post = 2.6f;
    static readonly string[] Turns = { "", "b", "c" };
    static readonly string[] Powers = { "Magnet", "Shield", "Rocket", "Double", "Slow" };

    static readonly Color[,] Skies =
    {
        { Hex("1D1B3A"), Hex("6A3F6E"), Hex("E08A6A"), Hex("8A5A72") },
        { Hex("3A2350"), Hex("B4506A"), Hex("FFB070"), Hex("D47A68") },
        { Hex("17244A"), Hex("3B6FA0"), Hex("9FD0DC"), Hex("6C9FBC") },
        { Hex("2A5A78"), Hex("7FC4C8"), Hex("E6F0B8"), Hex("A8D6C0") },
        { Hex("140F24"), Hex("3A2450"), Hex("7A4470"), Hex("4E3060") },
    };

    static Color Hex(string h) => PixelUi.Hex(h);

    readonly Dictionary<int, GameObject> items = new();
    readonly Dictionary<long, GameObject> tiles = new(), backs = new();
    readonly List<int> spareItems = new();
    readonly List<long> spare = new();
    Camera cam;
    Material sky;
    ParticleSystem sparks;
    Transform boss, mailbox;
    SpriteRenderer moon;
    readonly SpriteRenderer[] clouds = new SpriteRenderer[7];
    Course course;
    HashSet<int> gone;
    float camY, shake, mood = -1f, bossHurt;
    int bossId = -1, tall;
    Vector3 bossAt;

    public void Init(Camera c)
    {
        cam = c;
        cam.fieldOfView = Fov;
        cam.nearClipPlane = 5f;
        cam.farClipPlane = 120f;
        sky = new Material(Resources.Load<Material>("Art/M_Sky"));
        RenderSettings.skybox = sky;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 27f;
        RenderSettings.fogEndDistance = 80f;
        BuildSparks();
        BuildSky();
        Pixelate();
    }

    public static void Pixelate()
    {
        if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset rp) return;
        rp.upscalingFilter = UpscalingFilterSelection.Point;
        rp.renderScale = Mathf.Clamp(Options.Heights[Options.Pixel] / (float)Mathf.Max(1, Screen.height), 0.1f, 1f);
    }

    /// The side of a screen pixel, in metres, where the robot rolls.
    static float Pixel => 2f * Distance * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) / Options.Heights[Options.Pixel];

    /// The camera and the robot move on the same grid, or the robot trembles by a pixel.
    public static float Snap(float x) => Mathf.Round(x / Pixel) * Pixel;

    void BuildSky()
    {
        SpriteRenderer Put(string name, int order)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(cam.transform, false);
            (r.sprite, r.sortingOrder) = (PixelUi.Sprite(name), order);
            return r;
        }
        moon = Put("moon", -20);
        for (int i = 0; i < clouds.Length; i++) clouds[i] = Put("cloud" + i % 3, -19 + i % 3);
    }

    /// Moon and clouds are pictures far behind the city: one pixel of theirs is one pixel of the screen.
    void Sky(float x)
    {
        const float far = 115f;
        float px = Pixel * far / Distance;
        int h = Options.Heights[Options.Pixel], w = h * Screen.width / Mathf.Max(1, Screen.height), size = Mathf.Max(1, h / 270);
        void At(SpriteRenderer r, float across, float up)
        {
            var s = r.sprite.rect.size;
            r.transform.localPosition = new Vector3((Mathf.Round(across) + s.x % 2f * 0.5f) * px, (Mathf.Round(up) + s.y % 2f * 0.5f) * px, far);
            r.transform.localScale = Vector3.one * (r.sprite.pixelsPerUnit * px * size);
        }
        At(moon, w * 0.27f, h * 0.27f);
        float span = w + 180f * size;
        for (int i = 0; i < clouds.Length; i++)
        {
            float near = 0.6f + i % 3 * 0.35f;
            At(clouds[i], Mathf.Repeat(i * span / clouds.Length - (x * 1.6f + Time.time * 2f) * near * size, span) - span * 0.5f, h * (0.1f + i * 5 % 7 * 0.055f));
        }
    }

    void BuildSparks()
    {
        var go = new GameObject("Sparks");
        go.transform.SetParent(transform, false);
        sparks = go.AddComponent<ParticleSystem>();
        sparks.Stop();
        var main = sparks.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 1.6f;
        main.maxParticles = 400;
        main.playOnAwake = false;
        var e = sparks.emission;
        e.enabled = false;
        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("Art/M_Spark");
    }

    public void Burst(Vector3 at, Color color, int n, float force, float size = 0.16f)
    {
        for (int i = 0; i < n; i++)
        {
            var v = Random.insideUnitCircle * force;
            sparks.Emit(new ParticleSystem.EmitParams
            {
                position = at + (Vector3)(Random.insideUnitCircle * 0.25f) + Vector3.back * 0.6f,
                velocity = new Vector3(v.x, Mathf.Abs(v.y) * 1.2f, 0f),
                startLifetime = Random.Range(0.3f, 0.7f),
                startSize = size * Random.Range(0.7f, 1.3f),
                startColor = color,
            }, 1);
        }
    }

    public void Shake(float amount)
    {
        if (Options.Shake) shake = Mathf.Max(shake, amount);
    }

    public void Load(Course c, HashSet<int> taken, int bossDistrict = -1)
    {
        foreach (var g in items.Values) Art.Free(g);
        foreach (var g in tiles.Values) Art.Free(g);
        foreach (var g in backs.Values) Art.Free(g);
        items.Clear();
        tiles.Clear();
        backs.Clear();
        course = c;
        gone = taken;
        camY = c.slabs[0].y;
        mood = -1f;
        if (mailbox) Art.Free(mailbox.gameObject);
        mailbox = null;
        if (c.finish < 1e6f && bossDistrict < 0)
        {
            mailbox = Art.Get("Mailbox", transform).transform;
            mailbox.localPosition = new Vector3(c.finish + 6.2f, c.slabs[c.SlabAt(c.finish + 6f, 0)].y, 0.9f);
        }
        if (boss) Art.Free(boss.gameObject);
        boss = null;
        bossId = bossDistrict;
        if (bossId < 0) return;
        boss = Art.Get("Boss" + bossId, transform).transform;
        bossAt = new Vector3(16f, 6f, 4.5f);
    }

    public void HurtBoss() => bossHurt = 1f;
    public Vector3 BossPoint => bossAt;

    public void Frame(float x, float y, float speed, float dt, bool bossDown = false, float lead = 6.4f)
    {
        if (tall != Screen.height) { tall = Screen.height; Pixelate(); }
        int slab = course.SlabAt(x, 0);
        Tiles(x);
        Items(x, speed);
        Backs(x);
        Boss(x, dt, bossDown);
        Mood(course.slabs[slab].district, dt);

        float ground = course.slabs[slab].y;
        float want = Mathf.Max(ground, y - 2.2f);
        camY = Mathf.Lerp(camY, want, 1f - Mathf.Exp(-dt * 4f));
        shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
        float px = Pixel;
        var jolt = Random.insideUnitCircle * shake * 0.35f;
        cam.transform.SetPositionAndRotation(
            new Vector3(Snap(x) + Mathf.Round((lead + jolt.x) / px) * px, Mathf.Round((camY + 4.7f + jolt.y) / px) * px, -Distance),
            Quaternion.Euler(4.9f, 0f, 0f));
        Sky(x);
    }

    void Mood(int district, float dt)
    {
        float k = mood < 0f ? 1f : 1f - Mathf.Exp(-dt * 1.5f);
        mood = district;
        void Fade(string id, int c) => sky.SetColor(id, Color.Lerp(sky.GetColor(id), Skies[district, c], k));
        Fade("_Top", 0);
        Fade("_Mid", 1);
        Fade("_Low", 2);
        sky.SetFloat("_Stars", Mathf.Lerp(sky.GetFloat("_Stars"), district == 3 ? 0f : 1f, k));
        var tint = Color.Lerp(Skies[district, 1], Skies[district, 2], 0.45f);
        tint.a = 0.75f;
        foreach (var c in clouds) c.color = Color.Lerp(c.color, tint, k);
        moon.color = Color.Lerp(moon.color, district == 3 ? new Color(1f, 1f, 1f, 0.45f) : Color.white, k);
        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, Skies[district, 3], k);
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, Color.Lerp(Skies[district, 1], Color.white, 0.45f) * 0.72f, k);
    }

    void Tiles(float x)
    {
        int first = course.SlabAt(x - Behind, 0);
        for (int s = first; s < course.slabs.Count && course.slabs[s].x0 < x + Ahead; s++)
        {
            var slab = course.slabs[s];
            float len = slab.x1 - slab.x0;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / Tile));
            float w = len / n;
            int a = Mathf.Max(0, Mathf.FloorToInt((x - Behind - slab.x0) / w)), b = Mathf.Min(n - 1, Mathf.FloorToInt((x + Ahead - slab.x0) / w));
            for (int k = a; k <= b; k++)
            {
                long key = ((long)s << 24) | (uint)k;
                if (tiles.ContainsKey(key)) continue;
                var go = Art.Get("Ground" + slab.district + Turns[(k * 5 + s) % 3], transform);
                go.transform.localPosition = new Vector3(slab.x0 + (k + 0.5f) * w, slab.y, 0f);
                go.transform.localScale = new Vector3(w / Tile, 1f, 1f);
                tiles[key] = go;
            }
        }
        Trim(tiles, x, 12f);
    }

    void Trim(Dictionary<long, GameObject> set, float x, float room)
    {
        spare.Clear();
        foreach (var kv in set)
        {
            float px = kv.Value.transform.localPosition.x;
            if (px < x - Behind - room || px > x + Ahead + room) spare.Add(kv.Key);
        }
        foreach (long k in spare)
        {
            Art.Free(set[k]);
            set.Remove(k);
        }
    }

    void Backs(float x)
    {
        for (int layer = 0; layer < 3; layer++)
        {
            float step = layer == 0 ? 7.4f : layer == 1 ? 9.2f : 23f;
            for (int c = Mathf.FloorToInt((x - Behind) / step); c <= Mathf.CeilToInt((x + Ahead + 4f) / step); c++)
            {
                long key = ((long)(layer + 1) << 32) | (uint)(c + 100000);
                if (backs.ContainsKey(key)) continue;
                float at = c * step;
                int d = course.slabs[course.SlabAt(at, 0)].district, h = Mathf.Abs(c * 7919 + layer * 104729) % 97;
                var go = Art.Get(layer == 2 ? "Far" + d : $"B{d}_{"ABC"[(c * (layer + 1) + 3000 + layer) % 3]}", transform);
                go.transform.localPosition = layer == 2 ? new Vector3(at, -5f, 36f) : new Vector3(at + h % 5 * 0.25f, -7.2f + h % 4 * 0.8f, layer == 0 ? 9f + h % 3 * 1.6f : 20f + h % 4 * 1.5f);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                backs[key] = go;
            }
        }
        Trim(backs, x, 28f);
    }

    void Items(float x, float speed)
    {
        var list = course.items;
        for (int i = 0; i < list.Count; i++)
        {
            var it = list[i];
            if (it.x + it.length < x - Behind || it.x > x + Ahead) continue;
            bool hidden = gone.Contains(i) && it.kind != Kind.Cable;
            items.TryGetValue(i, out var go);
            if (hidden)
            {
                if (go) { Art.Free(go); items.Remove(i); }
                continue;
            }
            if (!go) items[i] = go = Spawn(it);
            Animate(go.transform, it, x, speed);
        }
        spareItems.Clear();
        foreach (var kv in items)
        {
            var it = list[kv.Key];
            if (it.x + it.length < x - Behind || it.x > x + Ahead) spareItems.Add(kv.Key);
        }
        foreach (int i in spareItems)
        {
            Art.Free(items[i]);
            items.Remove(i);
        }
    }

    GameObject Spawn(in Item it)
    {
        string name = it.kind switch
        {
            Kind.Low or Kind.Tall or Kind.Wide or Kind.Hang => $"D{it.variant}_{it.kind}",
            Kind.Crate => "Breakable",
            Kind.Gold => "GoldParcel",
            Kind.Power => "Power_" + Powers[it.variant],
            _ => it.kind.ToString(),
        };
        if (it.kind == Kind.Cable) return Rig(it);
        var go = Art.Get(name, transform);
        go.transform.localPosition = new Vector3(it.x, it.y, 0f);
        if (it.kind == Kind.Drone)
            foreach (float s in new[] { -0.7f, 0.7f }) Art.Get("DroneRotor", go.transform).transform.localPosition = new Vector3(s, 0.16f, 0f);
        if (it.kind == Kind.Hang)
        {
            var rope = Art.Get("CableLine", go.transform).transform;
            rope.localPosition = new Vector3(0f, 1.25f, 0f);
            rope.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rope.localScale = new Vector3(9f, 1f, 1f);
        }
        return go;
    }

    GameObject Rig(in Item it)
    {
        var root = new GameObject("Cable");
        root.transform.SetParent(transform, false);
        var line = Art.Get("CableLine", root.transform).transform;
        int a = course.SlabAt(it.x, 0), b = course.SlabAt(it.x + it.length, 0);
        if (course.slabs[a].x0 > it.x && a > 0) a--;
        var from = course.slabs[a];
        var to = course.slabs[Mathf.Min(course.slabs.Count - 1, Mathf.Max(b, a + 1))];
        float slope = it.drop / it.length, x0 = Mathf.Min(it.x, from.x1 - 0.4f), x1 = Mathf.Max(it.x + it.length, to.x0 + 0.5f);
        float y0 = it.y + slope * (x0 - it.x), y1 = it.y + slope * (x1 - it.x);
        line.localPosition = new Vector3(x0, y0, 0f);
        line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg);
        line.localScale = new Vector3(new Vector2(x1 - x0, y1 - y0).magnitude, 1f, 1f);
        void Pole(float x, float y, float ground)
        {
            var p = Art.Get("CablePost", root.transform).transform;
            p.localPosition = new Vector3(x, ground, 0.7f);
            p.localScale = new Vector3(1f, Mathf.Max(0.4f, (y - ground) / Post), 1f);
        }
        Pole(x0, y0, from.y);
        Pole(x1, y1, to.y);
        return root;
    }

    void Animate(Transform t, in Item it, float x, float speed)
    {
        float time = Time.time, wave = Mathf.Sin(time * 3f + it.x);
        switch (it.kind)
        {
            case Kind.Tip: t.localRotation = Quaternion.Euler(0f, time * 200f + it.x * 30f, 0f); break;
            case Kind.Parcel: case Kind.Gold:
                t.localPosition = new Vector3(it.x, it.y + wave * 0.1f, 0f);
                t.localRotation = Quaternion.Euler(-12f, time * 60f + it.x * 40f, 0f);
                break;
            case Kind.Power: case Kind.Cell:
                t.localPosition = new Vector3(it.x, it.y + wave * 0.12f, 0f);
                t.localRotation = Quaternion.Euler(0f, wave * 25f, 0f);
                t.localScale = Vector3.one * (it.kind == Kind.Cell ? 1.3f : 1f);
                break;
            case Kind.Drone:
                t.localPosition = new Vector3(it.x, it.y + wave * 0.05f, 0f);
                for (int i = 0; i < t.childCount; i++) t.GetChild(i).localRotation = Quaternion.Euler(0f, time * 1400f, 0f);
                break;
            case Kind.Hang: t.localRotation = Quaternion.Euler(0f, 0f, wave * 2.5f); break;
            case Kind.Bomb:
                float lead = (it.x - x) / Mathf.Max(1f, speed), k = Mathf.Clamp01((1.5f - lead) / 0.7f);
                var land = new Vector3(it.x, it.y, 0f);
                t.gameObject.SetActive(k > 0f);
                t.localPosition = Vector3.Lerp(bossAt, land, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.6f);
                t.localRotation = Quaternion.Euler(0f, 0f, (1f - k) * 500f);
                break;
        }
    }

    void Boss(float x, float dt, bool down)
    {
        if (!boss) return;
        bossHurt = Mathf.MoveTowards(bossHurt, 0f, dt * 1.6f);
        bool flies = bossId is 0 or 4;
        float ground = course.slabs[course.SlabAt(x + 11f, 0)].y;
        var want = new Vector3(x + 11.5f + Mathf.Sin(Time.time * 0.9f) * 1.4f, ground + (flies ? 4.6f : bossId == 3 ? 2.2f : 1.5f) + Mathf.Sin(Time.time * (flies ? 2.2f : 9f)) * (flies ? 0.5f : 0.08f), 4.5f);
        if (down) want += new Vector3(6f, -14f, 0f);
        bossAt = new Vector3(Mathf.Lerp(bossAt.x, want.x, 1f - Mathf.Exp(-dt * (down ? 1.2f : 9f))), Mathf.Lerp(bossAt.y, want.y, 1f - Mathf.Exp(-dt * (down ? 1.4f : 3f))), want.z);
        boss.localPosition = bossAt + (Vector3)(Random.insideUnitCircle * bossHurt * 0.35f);
        boss.localScale = Vector3.one * (1.25f + bossHurt * 0.15f);
        boss.localRotation = Quaternion.Euler(0f, -14f, down ? Time.time * -220f : Mathf.Sin(Time.time * 2f) * 4f - bossHurt * 18f);
    }
}
