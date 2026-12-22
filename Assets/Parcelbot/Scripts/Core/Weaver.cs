using System;

public enum Shape { Low, Tall, Wide, Crate, Hang, Drone, Gap, Rise, Fall, DroneGap, CableGap, LongGap, HopSlide, SlideHop, Stairs }

public class Weaver
{
    public const float AirTime = 2f * Body.JumpSpeed / Body.Gravity;

    readonly Random rng;
    readonly Course course;
    public float x, y;
    public int district, tier;
    int sinceGold;
    float slabStart;

    public Weaver(Course c, int seed, int district, int tier)
    {
        rng = new Random(seed);
        course = c;
        this.district = district;
        this.tier = tier;
    }

    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    void Put(Kind k, float dx, float dy, int variant = 0, float length = 0f, float drop = 0f) =>
        course.items.Add(new Item { kind = k, x = x + dx, y = y + dy, variant = variant, length = length, drop = drop });

    void Close()
    {
        if (x > slabStart) course.slabs.Add(new Slab { x0 = slabStart, x1 = x, y = y, district = district });
    }

    void Hop(float gap, float rise)
    {
        Close();
        x += gap;
        y += rise;
        slabStart = x;
    }

    public void Begin(float runway)
    {
        slabStart = x - 24f;
        x += runway;
    }

    public void End(float runway)
    {
        x += runway;
        course.finish = x - runway * 0.5f;
        x += 40f;
        Close();
        slabStart = x;
        course.Sort();
    }

    public void Flush()
    {
        Close();
        slabStart = x;
    }

    static int Need(Shape s) => s switch
    {
        Shape.Low or Shape.Crate => 0,
        Shape.Tall or Shape.Hang or Shape.Gap => 1,
        Shape.Wide or Shape.Rise or Shape.Fall or Shape.Drone => 2,
        Shape.DroneGap or Shape.CableGap or Shape.HopSlide => 3,
        _ => 4,
    };

    public Shape Pick()
    {
        while (true)
        {
            var s = (Shape)rng.Next(15);
            if (Need(s) <= tier) return s;
        }
    }

    void Arc(float at, float speed, int n, bool parcel)
    {
        float span = speed * AirTime * 0.7f;
        for (int i = 0; i < n; i++)
        {
            float u = n == 1 ? 0.5f : i / (n - 1f);
            float h = 0.9f + 1.7f * (1f - (2f * u - 1f) * (2f * u - 1f));
            Put(parcel && i == n / 2 ? Kind.Parcel : Kind.Tip, at + (u - 0.5f) * span, h);
        }
    }

    void Row(float from, float to, float h, int n)
    {
        for (int i = 0; i < n; i++) Put(Kind.Tip, from + (to - from) * i / Math.Max(1, n - 1), h);
    }

    public void Rest(float speed)
    {
        float len = speed * R(0.62f, 0.95f) * (1.15f - tier * 0.04f);
        double roll = rng.NextDouble();
        if (roll < 0.22) Put(Kind.Parcel, len * 0.5f, 0.7f);
        else if (roll < 0.5) Row(len * 0.2f, len * 0.75f, 0.6f, 3);
        x += len;
    }

    public void PowerUp(int kind, float speed)
    {
        x += speed * 0.3f;
        Put(Kind.Power, 0f, 1.1f, kind);
        x += speed * 0.4f;
    }

    public void Add(Shape s, float speed)
    {
        float reach = speed * AirTime;
        bool parcel = rng.NextDouble() < 0.55;
        switch (s)
        {
            case Shape.Low:
            {
                int n = 1 + rng.Next(3);
                float w = 0.62f * n;
                for (int i = 0; i < n; i++) Put(Kind.Low, 0.31f + i * 0.62f, 0f, district);
                if (parcel) Arc(w * 0.5f, speed, 5, true);
                x += w;
                break;
            }
            case Shape.Tall:
            {
                int n = 1 + rng.Next(tier >= 3 ? 3 : tier >= 2 ? 2 : 1);
                for (int i = 0; i < n; i++) Put(Kind.Tall, 0.4f + i * 0.8f, 0f, district);
                Arc(n * 0.4f, speed, 5, parcel);
                x += 0.8f * n;
                break;
            }
            case Shape.Wide:
                Put(Kind.Wide, 0.75f, 0f, district);
                if (parcel) Arc(0.75f, speed, 3, true);
                x += 1.5f;
                break;
            case Shape.Crate:
            {
                int n = 1 + rng.Next(tier >= 2 ? 3 : 2);
                for (int i = 0; i < n; i++) Put(Kind.Crate, 0.45f + i * 0.92f, 0f);
                if (parcel) Put(Kind.Parcel, n * 0.92f + 0.9f, 0.4f);
                x += n * 0.92f + 1.2f;
                break;
            }
            case Shape.Hang:
            {
                int n = 1 + rng.Next(2);
                for (int i = 0; i < n; i++) Put(Kind.Hang, 0.75f + i * 1.5f, 0.74f, district);
                Row(0.2f, n * 1.5f - 0.2f, 0.35f, 3);
                if (parcel) Put(Kind.Parcel, n * 1.5f + 0.5f, 0.4f);
                x += n * 1.5f + 0.4f;
                break;
            }
            case Shape.Drone:
                Put(Kind.Drone, 0.5f, 1.05f);
                if (parcel) Put(Kind.Parcel, 0.5f + reach * 0.35f, 3.4f);
                else Row(-0.4f, 1.4f, 0.35f, 3);
                x += 1f;
                break;
            case Shape.Gap:
            {
                float g = reach * R(0.34f, 0.56f);
                Arc(g * 0.5f, speed, 5, parcel);
                Hop(g, 0f);
                break;
            }
            case Shape.Rise:
            {
                float g = reach * R(0.18f, 0.34f), up = y > 2.4f ? 0f : R(0.7f, 1.3f);
                if (parcel) Put(Kind.Parcel, g * 0.4f, 2.2f);
                Hop(g, up);
                x += speed * 0.25f;
                break;
            }
            case Shape.Fall:
            {
                float g = reach * R(0.3f, 0.5f), down = y < -1.4f ? 0f : -R(0.8f, 1.5f);
                Arc(g * 0.45f, speed, 3, parcel);
                Hop(g, down);
                x += speed * 0.35f;
                break;
            }
            case Shape.DroneGap:
            {
                int n = 1 + rng.Next(tier >= 4 ? 2 : 1);
                float step = reach * 0.62f;
                for (int i = 0; i < n; i++)
                {
                    Put(Kind.Drone, step * (i + 1), 0.35f);
                    Put(i == 0 && parcel ? Kind.Parcel : Kind.Tip, step * (i + 1), 2.6f);
                }
                if (Gold()) Put(Kind.Gold, step * n, 3.3f);
                Hop(step * (n + 1), 0f);
                x += speed * 0.3f;
                break;
            }
            case Shape.CableGap:
            {
                float len = speed * R(1.1f, 1.7f), start = reach * 0.3f, drop = -R(0.4f, 0.9f);
                Put(Kind.Cable, start, 3.3f, 0, len, drop);
                Row(start + 1.5f, start + len - 1f, 1.9f, 4);
                if (parcel) Put(Kind.Parcel, start + len * 0.5f, 1.7f);
                if (Gold()) Put(Kind.Gold, start + len * 0.7f, 3.9f);
                Hop(start + len + reach * 0.22f, 0f);
                x += speed * 0.35f;
                break;
            }
            case Shape.LongGap:
            {
                float g = reach * R(0.95f, 1.12f);
                Row(g * 0.25f, g * 0.75f, 2.3f, 4);
                Put(Gold() ? Kind.Gold : Kind.Parcel, g * 0.55f, 3.2f);
                Hop(g, 0f);
                x += speed * 0.35f;
                break;
            }
            case Shape.HopSlide:
                Put(Kind.Low, 0.3f, 0f, district);
                x += reach * 0.72f + speed * 0.28f;
                Put(Kind.Hang, 0.75f, 0.74f, district);
                if (parcel) Put(Kind.Parcel, 0.75f, 0.35f);
                x += 1.9f;
                break;
            case Shape.SlideHop:
                Put(Kind.Hang, 0.75f, 0.74f, district);
                x += 1.5f + speed * 0.3f;
                Put(Kind.Tall, 0.4f, 0f, district);
                Arc(0.4f, speed, 3, parcel);
                x += 0.8f;
                break;
            case Shape.Stairs:
                for (int i = 0; i < 3; i++)
                {
                    float g = reach * 0.24f;
                    if (i == 1 && parcel) Put(Kind.Parcel, g * 0.4f, 2.1f);
                    Hop(g, y > 2.2f ? -1f : 0.8f);
                    x += speed * 0.42f;
                }
                break;
        }
    }

    bool Gold()
    {
        if (++sinceGold < 3) return false;
        sinceGold = 0;
        return true;
    }

    public void Bombs(float speed)
    {
        int n = 1 + rng.Next(3);
        for (int i = 0; i < n; i++) Put(Kind.Bomb, 0.3f + i * 0.6f, 0f);
        x += n * 0.6f;
    }

    public void Charge(bool high) => Put(Kind.Cell, 0f, high ? 2.4f : 0.8f);
}
