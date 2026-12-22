using System;
using NUnit.Framework;

public class RunTests
{
    const float Dt = 1f / 120f;

    static Course Flat(params Item[] items)
    {
        var c = new Course();
        c.slabs.Add(new Slab { x0 = -20f, x1 = 500f, y = 0f });
        c.items.AddRange(items);
        return c;
    }

    static Run Make(Course c, int batteries = 1, int shields = 0) => new(new RunSetup { course = c, batteries = batteries, shields = shields });

    static void Play(Run r, float seconds, Func<Run, Pad> pad = null)
    {
        for (float t = 0f; t < seconds && !r.over; t += Dt) r.Tick(pad?.Invoke(r) ?? default, Dt);
    }

    [Test]
    public void HoldingJumpGoesHigherThanTapping()
    {
        float Apex(float hold)
        {
            var r = Make(Flat());
            float top = 0f;
            Play(r, 1f, x => { top = MathF.Max(top, x.body.y); return new Pad { jump = x.time < hold }; });
            return top;
        }
        Assert.Greater(Apex(0.5f), Apex(0.05f) + 0.6f);
    }

    [Test]
    public void SecondJumpWorksOnce()
    {
        var r = Make(Flat());
        Play(r, 0.9f, x => new Pad { jump = x.time < 0.25f || (x.time > 0.3f && x.time < 0.5f) || (x.time > 0.55f && x.time < 0.6f) });
        Assert.AreEqual(1, r.airJumps);
    }

    [Test]
    public void HittingAChimneyEndsAnEndlessRun()
    {
        var r = Make(Flat(new Item { kind = Kind.Tall, x = 8f }));
        Play(r, 3f);
        Assert.IsTrue(r.over);
        Assert.IsFalse(r.finished);
    }

    [Test]
    public void ShieldTakesTheHit()
    {
        var r = Make(Flat(new Item { kind = Kind.Tall, x = 8f }), 1, 1);
        Play(r, 3f);
        Assert.IsFalse(r.over);
        Assert.AreEqual(0, r.shields);
    }

    [Test]
    public void DuckingClearsWhatHangs()
    {
        var c = Flat(new Item { kind = Kind.Hang, x = 8f, y = 0.74f });
        var standing = Make(c);
        Play(standing, 3f);
        var ducking = Make(c);
        Play(ducking, 3f, _ => new Pad { duck = true });
        Assert.IsTrue(standing.over);
        Assert.IsFalse(ducking.over);
    }

    [Test]
    public void SlidingBreaksCrates()
    {
        var r = Make(Flat(new Item { kind = Kind.Crate, x = 8f }));
        Play(r, 2f, x => new Pad { duck = x.body.x > 6.4f });
        Assert.AreEqual(1, r.broken);
        Assert.IsFalse(r.over);
    }

    [Test]
    public void FallingOnADroneBounces()
    {
        var r = Make(Flat(new Item { kind = Kind.Drone, x = 5.2f, y = 0.8f }));
        Play(r, 2f, x => new Pad { jump = x.time < 0.3f });
        Assert.AreEqual(1, r.bounces);
        Assert.IsFalse(r.over);
    }

    [Test]
    public void CablesCarryTheBotAcross()
    {
        var c = new Course();
        c.slabs.Add(new Slab { x0 = -20f, x1 = 6f });
        c.slabs.Add(new Slab { x0 = 22f, x1 = 90f });
        c.items.Add(new Item { kind = Kind.Cable, x = 7f, y = 3.3f, length = 13f, drop = -0.6f });
        var r = Make(c);
        Play(r, 4f, x => new Pad { jump = x.body.x > 5f && x.body.x < 12f && x.body.cable < 0 });
        Assert.AreEqual(1, r.cables);
        Assert.IsFalse(r.over);
        Assert.Greater(r.body.x, 23f);
    }

    [Test]
    public void FallingCostsOneBatteryAndPutsYouBack()
    {
        var c = new Course();
        c.slabs.Add(new Slab { x0 = -20f, x1 = 6f });
        c.slabs.Add(new Slab { x0 = 10f, x1 = 90f });
        var r = Make(c, 3);
        Play(r, 3f);
        Assert.AreEqual(2, r.batteries);
        Assert.IsTrue(r.body.grounded);
        Assert.Greater(r.body.x, 10f);
    }

    [Test]
    public void RocketIgnoresEverything()
    {
        var r = Make(Flat(new Item { kind = Kind.Power, x = 3f, y = 0.5f, variant = (int)Power.Rocket }, new Item { kind = Kind.Tall, x = 9f }, new Item { kind = Kind.Tall, x = 14f }));
        Play(r, 2f);
        Assert.IsFalse(r.over);
        Assert.AreEqual(0, r.hits);
    }

    [Test]
    public void DoubleCountsParcelsTwice()
    {
        var r = Make(Flat(new Item { kind = Kind.Power, x = 3f, y = 0.5f, variant = (int)Power.Double }, new Item { kind = Kind.Parcel, x = 6f, y = 0.6f }));
        Play(r, 2f);
        Assert.AreEqual(2, r.parcels);
    }

    [Test]
    public void FiveCellsBeatABoss()
    {
        var items = new Item[5];
        for (int i = 0; i < 5; i++) items[i] = new Item { kind = Kind.Cell, x = 4f + i * 2f, y = 0.8f };
        var r = new Run(new RunSetup { course = Flat(items), cellsNeeded = 5 });
        Play(r, 4f);
        Assert.IsTrue(r.finished);
    }

    [Test]
    public void TrialsNeverEndOnAHit()
    {
        var r = new Run(new RunSetup { mode = Mode.Trial, course = Flat(new Item { kind = Kind.Tall, x = 8f }) });
        Play(r, 3f);
        Assert.IsFalse(r.over);
        Assert.AreEqual(1, r.hits);
    }
}
