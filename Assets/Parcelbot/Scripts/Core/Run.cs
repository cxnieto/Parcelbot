using System;
using System.Collections.Generic;

public enum Mode { Shift, Endless, Daily, Trial }
public enum Cue { Jump, AirJump, Land, Slide, Bounce, Grab, Parcel, Tip, Gold, Power, Cell, Break, Shield, Hit, Fall, Dead, Finish, District }

public class RunSetup
{
    public Mode mode;
    public Course course;
    public Stream stream;
    public float speed = 8f, tipScale = 1f, magnet;
    public int batteries = 1, shields, cellsNeeded;
    public Traits traits = Traits.Default;
    public float[] powerTime = { 8f, 0f, 3.5f, 10f, 5f };
}

public class Run
{
    public const float RocketHeight = 3.2f, SafeTime = 1.5f, StreakWindow = 2.2f;

    public readonly RunSetup setup;
    public readonly Course course;
    public readonly HashSet<int> gone = new();
    public readonly List<(Cue cue, int item)> cues = new();
    public readonly float[] power = new float[5];
    public Body body;
    public float time, safe, slow, magnetRange;
    public int batteries, shields, parcels, tips, gold, cells, bounces, broken, cables, streak, bestStreak, hits, slides, jumps, airJumps, district, powers;
    public bool over, finished;
    float streakTime, stall;
    int lo;

    public Run(RunSetup s)
    {
        setup = s;
        course = s.course;
        batteries = s.batteries;
        shields = s.shields;
        body = Body.At(0f, course.slabs[0].y);
        body.airJumps = s.traits.airJumps;
        district = course.slabs[0].district;
    }

    public bool On(Power p) => power[(int)p] > 0f;
    public float BaseSpeed => setup.stream != null ? Pace.Speed(time, setup.speed) : setup.speed;
    public float Speed => BaseSpeed * (On(Power.Rocket) ? 1.7f : stall > 0f ? 0.45f : 1f);
    public float Meters => MathF.Max(0f, body.x);
    public int Score => Pace.Score(Meters, parcels);
    public float Progress => course.finish > 1e6f ? 0f : Math.Clamp(body.x / course.finish, 0f, 1f);
    public bool Flawless => hits == 0;

    void Say(Cue c, int item = -1) => cues.Add((c, item));

    public void Tick(Pad pad, float dt)
    {
        if (over) return;
        if (On(Power.Slow)) dt *= 0.6f;
        time += dt;
        safe = MathF.Max(0f, safe - dt);
        stall = MathF.Max(0f, stall - dt);
        for (int i = 0; i < power.Length; i++) power[i] = MathF.Max(0f, power[i] - dt);
        streakTime -= dt;
        if (streakTime <= 0f) streak = 0;
        setup.stream?.Extend(body.x + 90f);

        if (On(Power.Rocket)) Fly(dt);
        else Roll(pad, dt);
        if (over) return;

        int d = course.slabs[course.SlabAt(body.x, body.slab)].district;
        if (d != district) { district = d; Say(Cue.District); }
        Items(dt);
        if (over || body.x < course.finish) return;
        over = true;
        finished = setup.cellsNeeded == 0 || cells >= setup.cellsNeeded;
        Say(finished ? Cue.Finish : Cue.Dead);
    }

    void Fly(float dt)
    {
        body.x += Speed * dt;
        body.slab = course.SlabAt(body.x, body.slab);
        float target = course.slabs[body.slab].y + RocketHeight;
        body.y += (target - body.y) * MathF.Min(1f, dt * 8f);
        body.vy = 0f;
        body.grounded = body.ducking = false;
        body.cable = -1;
        body.airJumps = setup.traits.airJumps;
        safe = MathF.Max(safe, 0.9f);
    }

    void Roll(Pad pad, float dt)
    {
        bool slid = body.slide > 0f;
        var bump = body.Step(course, pad, Speed, dt, setup.traits);
        if (body.jumped) { jumps++; Say(body.airJumped ? Cue.AirJump : Cue.Jump); }
        if (body.airJumped) airJumps++;
        if (body.landed) Say(Cue.Land);
        if (!slid && body.slide > 0f) { slides++; Say(Cue.Slide); }
        if (bump == Bump.Fell || (bump == Bump.Crash && body.y < course.slabs[body.slab].y - Body.StepUp)) Fall();
    }

    void Fall()
    {
        Say(Cue.Fall);
        if (!Spend()) return;
        int i = body.slab;
        while (i < course.slabs.Count - 1 && course.slabs[i].x1 < body.x + 1f) i++;
        var s = course.slabs[i];
        body.x = MathF.Max(body.x, s.x0 + 0.6f);
        body.y = s.y + 2.4f;
        body.vy = 0f;
        body.cable = -1;
        body.slab = i;
        body.grounded = body.ducking = false;
        body.airJumps = setup.traits.airJumps;
    }

    bool Spend()
    {
        hits++;
        streak = 0;
        safe = SafeTime;
        if (setup.mode == Mode.Trial) { stall = 1f; return true; }
        if (--batteries > 0) { Say(Cue.Hit); return true; }
        over = true;
        Say(Cue.Dead);
        return false;
    }

    void Items(float dt)
    {
        float reach = On(Power.Magnet) ? 5f : setup.magnet;
        magnetRange = reach;
        var list = course.items;
        while (lo < list.Count && list[lo].x + list[lo].length < body.x - 12f) lo++;
        for (int i = lo; i < list.Count; i++)
        {
            var it = list[i];
            if (it.x > body.x + 12f) break;
            if (gone.Contains(i)) continue;
            if (it.kind == Kind.Cable)
            {
                if (On(Power.Rocket) || !body.CanGrab(it)) continue;
                body.cable = i;
                body.slide = 0f;
                cables++;
                gone.Add(i);
                Say(Cue.Grab, i);
                continue;
            }
            if (it.Solid) { if (Strike(i, it)) return; continue; }
            bool pull = reach > 0f && it.kind is Kind.Parcel or Kind.Tip or Kind.Gold && Near(it, reach);
            if (!pull && !body.Touches(it, 0.12f)) continue;
            gone.Add(i);
            Collect(i, it);
        }
    }

    bool Near(in Item it, float r)
    {
        float dx = it.x - body.x, dy = it.y - body.y - 0.6f;
        return r > 0f && dx * dx + dy * dy < r * r;
    }

    bool Strike(int i, in Item it)
    {
        if (!body.Touches(it)) return false;
        if (On(Power.Rocket)) return false;
        if (body.Bounces(it))
        {
            body.Bounce(setup.traits);
            bounces++;
            gone.Add(i);
            Streak();
            Say(Cue.Bounce, i);
            return false;
        }
        if (it.kind == Kind.Crate && body.Sliding)
        {
            broken++;
            tips += Tips(2);
            gone.Add(i);
            body.slide = MathF.Max(body.slide, 0.2f);
            Streak();
            Say(Cue.Break, i);
            return false;
        }
        if (safe > 0f) return false;
        if (shields > 0)
        {
            shields--;
            safe = SafeTime;
            gone.Add(i);
            Say(Cue.Shield, i);
            return false;
        }
        Say(Cue.Hit, i);
        return !Spend();
    }

    int Tips(int n) => (int)MathF.Round(n * (On(Power.Double) ? 2f : 1f));

    void Streak()
    {
        streak++;
        streakTime = StreakWindow;
        bestStreak = Math.Max(bestStreak, streak);
    }

    void Collect(int i, in Item it)
    {
        switch (it.kind)
        {
            case Kind.Parcel: parcels += On(Power.Double) ? 2 : 1; Streak(); Say(Cue.Parcel, i); break;
            case Kind.Tip: tips += Tips(1); Streak(); Say(Cue.Tip, i); break;
            case Kind.Gold: gold++; tips += Tips(25); Streak(); Say(Cue.Gold, i); break;
            case Kind.Cell: cells++; Say(Cue.Cell, i); if (setup.cellsNeeded > 0 && cells >= setup.cellsNeeded) { over = finished = true; Say(Cue.Finish); } break;
            case Kind.Power:
                powers++;
                if (it.variant == (int)Power.Shield) shields = Math.Min(3, shields + 1);
                else power[it.variant] = setup.powerTime[it.variant];
                Say(Cue.Power, i);
                break;
        }
    }

    public int OrderCount(Order o) => o switch
    {
        Order.Bounce => bounces,
        Order.Break => broken,
        Order.Gold => gold,
        Order.Cable => cables,
        Order.Streak => bestStreak,
        _ => 0,
    };

    public bool OrderDone(Shift s) => s.order switch
    {
        Order.NoHit => Flawless,
        Order.NoAirJump => airJumps == 0,
        _ => OrderCount(s.order) >= s.amount,
    };

    public int Stars(Shift s)
    {
        if (!finished) return 0;
        bool haul = s.Boss ? batteries >= 2 : parcels >= Shifts.ParcelGoal(course);
        return 1 + (haul ? 1 : 0) + (OrderDone(s) ? 1 : 0);
    }

    public int Payout => (int)MathF.Round((tips + parcels * 3) * setup.tipScale);
}
