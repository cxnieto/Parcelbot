using System;
using NUnit.Framework;

public class CourseTests
{
    static Traits NoAir { get { var t = Traits.Default; t.airJumps = 0; return t; } }

    [Test]
    public void EveryDeliveryCanBeFinishedAndItsOrderMet([Range(0, 29)] int id)
    {
        var s = Shifts.All[id];
        var c = Shifts.Build(s);
        var traits = s.order == Order.NoAirJump ? NoAir : Traits.Default;
        var r = Solver.Solve(c, s.speed, s.order, traits, c.finish);
        Assert.IsTrue(r.ok, $"{s.Code} stuck at {r.x:0} of {c.finish:0}");
        if (s.Boss) Assert.GreaterOrEqual(r.cells, Shifts.CellsNeeded, s.Code);
        else if (s.order != Order.NoHit && s.order != Order.NoAirJump) Assert.GreaterOrEqual(r.metric, s.amount, s.Code);
    }

    [Test]
    public void TheParcelGoalIsReachable([Range(0, 29)] int id)
    {
        var s = Shifts.All[id];
        if (s.Boss) return;
        var c = Shifts.Build(s);
        var r = Solver.Solve(c, s.speed, s.order, Traits.Default, c.finish, 500, null, true);
        Assert.IsTrue(r.ok);
        Assert.GreaterOrEqual(r.parcels, Shifts.ParcelGoal(c), s.Code);
        Assert.GreaterOrEqual(c.Count(Kind.Parcel), 5, s.Code);
    }

    [Test]
    public void TrialsCanBeFinished([Range(0, 4)] int district)
    {
        var c = Trials.Build(district);
        Assert.IsTrue(Solver.Solve(c, Trials.Speed, Order.NoHit, Traits.Default, c.finish).ok);
    }

    [Test]
    public void EndlessStaysFair([Range(1, 12)] int seed)
    {
        var s = new Stream(seed, seed % 5);
        s.Extend(1500f);
        var r = Solver.Solve(s.course, 0f, Order.NoHit, Traits.Default, 1400f, 500, t => Pace.Speed(t));
        Assert.IsTrue(r.ok, $"seed {seed} stuck at {r.x:0}");
    }

    [Test]
    public void SameSeedSameRoute()
    {
        var a = new Stream(77, 2);
        var b = new Stream(77, 2);
        a.Extend(900f);
        for (float x = 150f; x <= 900f; x += 50f) b.Extend(x);
        b.Extend(900f);
        Assert.AreEqual(a.course.items.Count, b.course.items.Count);
        for (int i = 0; i < a.course.items.Count; i++) Assert.AreEqual(a.course.items[i].x, b.course.items[i].x, 1e-3f);
    }
}
