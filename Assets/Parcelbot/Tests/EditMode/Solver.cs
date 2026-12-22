using System;
using System.Collections.Generic;

public static class Solver
{
    const float Dt = 1f / 60f;
    const int Hold = 4;

    class Node
    {
        public Body body;
        public HashSet<int> gone;
        public int parcels, cells, metric;
        public int streak, best;
        public float streakTime;
        public bool Took(int i) => gone.Contains(i);
    }

    public struct Result
    {
        public bool ok;
        public float x;
        public int parcels, metric, cells;
    }

    public static Result Solve(Course c, float speed, Order goal, Traits traits, float until, int width = 500, Func<float, float> pace = null, bool haul = false)
    {
        var beam = new List<Node> { new() { body = Body.At(0f, c.slabs[0].y), gone = new HashSet<int>() } };
        beam[0].body.airJumps = traits.airJumps;
        var pads = new[] { new Pad(), new Pad { jump = true }, new Pad { duck = true } };
        float time = 0f, far = 0f;
        while (true)
        {
            var next = new Dictionary<(int, int, int), Node>();
            float v = pace != null ? pace(time) : speed;
            foreach (var n in beam)
                foreach (var pad in pads)
                {
                    var m = Advance(c, n, pad, v, traits, goal);
                    if (m == null) continue;
                    far = MathF.Max(far, m.body.x);
                    if (m.body.x >= until) return new Result { ok = true, x = m.body.x, parcels = m.parcels, metric = m.metric, cells = m.cells };
                    var b = m.body;
                    int flags = b.airJumps + (b.grounded ? 4 : 0) + (b.wasJump ? 8 : 0) + (b.wasDuck ? 16 : 0) + (b.cable >= 0 ? 32 : 0);
                    var key = ((int)MathF.Round(b.y * 5f), (int)MathF.Round(b.vy), flags);
                    if (!next.TryGetValue(key, out var old) || Value(m, haul) > Value(old, haul)) next[key] = m;
                }
            if (next.Count == 0) return new Result { x = far };
            beam = new List<Node>(next.Values);
            if (beam.Count > width)
            {
                beam.Sort((a, b) => Value(b, haul).CompareTo(Value(a, haul)));
                beam.RemoveRange(width, beam.Count - width);
            }
            time += Dt * Hold;
        }
    }

    static float Value(Node n, bool haul) => (haul ? n.parcels * 4 : n.metric * 4 + n.parcels * 0.2f) + n.cells * 4 + (n.body.grounded ? 0.6f : 0f) + n.body.airJumps * 0.3f + n.body.x * 0.01f;

    static Node Advance(Course c, Node from, Pad pad, float speed, Traits t, Order goal)
    {
        var n = new Node { body = from.body, gone = from.gone, parcels = from.parcels, metric = from.metric, cells = from.cells, streak = from.streak, best = from.best, streakTime = from.streakTime };
        for (int s = 0; s < Hold; s++)
        {
            n.streakTime -= Dt;
            if (n.streakTime <= 0f) n.streak = 0;
            if (n.body.Step(c, pad, speed, Dt, t) != Bump.None) return null;
            while (n.body.item < c.items.Count && c.items[n.body.item].x + c.items[n.body.item].length < n.body.x - 12f) n.body.item++;
            for (int i = n.body.item; i < c.items.Count; i++)
            {
                var it = c.items[i];
                if (it.x > n.body.x + 12f) break;
                if (it.kind == Kind.Cable)
                {
                    if (!n.body.CanGrab(it) || n.Took(i)) continue;
                    n.body.cable = i;
                    if (goal == Order.Cable) n.metric++;
                    Take(n, i);
                    continue;
                }
                if (!n.body.Touches(it, it.Solid ? 0f : 0.12f) || n.Took(i)) continue;
                if (it.Solid)
                {
                    if (n.body.Bounces(it)) { n.body.Bounce(t); if (goal == Order.Bounce) n.metric++; Combo(n, goal); Take(n, i); continue; }
                    if (it.kind == Kind.Crate && n.body.Sliding) { n.body.slide = MathF.Max(n.body.slide, 0.2f); if (goal == Order.Break) n.metric++; Combo(n, goal); Take(n, i); continue; }
                    return null;
                }
                if (it.kind == Kind.Power) { Take(n, i); continue; }
                if (it.kind == Kind.Parcel) n.parcels++;
                if (it.kind == Kind.Cell) n.cells++;
                if (it.kind == Kind.Gold && goal == Order.Gold) n.metric++;
                if (it.kind != Kind.Cell) Combo(n, goal);
                Take(n, i);
            }
        }
        return n;
    }

    static void Take(Node n, int i) => n.gone = new HashSet<int>(n.gone) { i };

    static void Combo(Node n, Order goal)
    {
        n.streak++;
        n.streakTime = Run.StreakWindow;
        n.best = Math.Max(n.best, n.streak);
        if (goal == Order.Streak) n.metric = n.best;
    }
}
