using System;
using System.Collections.Generic;

public enum Kind { Low, Tall, Wide, Hang, Drone, Crate, Bomb, Parcel, Tip, Gold, Power, Cell, Cable }
public enum Power { Magnet, Shield, Rocket, Double, Slow }

public struct Item
{
    public Kind kind;
    public float x, y, length, drop;
    public int variant;

    public bool Solid => kind <= Kind.Bomb;

    public void Box(out float x0, out float x1, out float y0, out float y1)
    {
        float w, h, b = 0f;
        switch (kind)
        {
            case Kind.Low: w = 0.24f; h = 0.6f; break;
            case Kind.Tall: w = 0.32f; h = 1.24f; break;
            case Kind.Wide: w = 0.68f; h = 0.88f; break;
            case Kind.Hang: w = 0.6f; h = 1.2f; break;
            case Kind.Drone: w = 0.5f; h = 0.2f; b = -0.2f; break;
            case Kind.Crate: w = 0.42f; h = 0.9f; break;
            case Kind.Bomb: w = 0.26f; h = 0.6f; break;
            default: w = 0.4f; h = 0.4f; b = -0.4f; break;
        }
        x0 = x - w;
        x1 = x + w;
        y0 = y + b;
        y1 = y + h;
    }
}

public struct Slab
{
    public float x0, x1, y;
    public int district;
}

public class Course
{
    public readonly List<Slab> slabs = new();
    public readonly List<Item> items = new();
    public float finish = float.MaxValue;

    public int Count(Kind k)
    {
        int n = 0;
        foreach (var i in items) if (i.kind == k) n++;
        return n;
    }

    public int SlabAt(float x, int hint)
    {
        int i = Math.Max(0, Math.Min(hint, slabs.Count - 1));
        while (i > 0 && slabs[i].x0 > x) i--;
        while (i < slabs.Count - 1 && slabs[i].x1 < x) i++;
        return i;
    }

    public void Sort() => items.Sort((a, b) => a.x.CompareTo(b.x));
}
