using System;
using System.Collections.Generic;
using NUnit.Framework;

public class ProfileTests
{
    static Run Done(Shift s)
    {
        var r = new Run(Catalog.ForShift(s, 0, new int[5]));
        r.over = r.finished = true;
        return r;
    }

    [Test]
    public void ADeliveryOpensTheNextOne()
    {
        var p = new Profile();
        Assert.IsFalse(p.Unlocked(1));
        p.Finish(Done(Shifts.All[0]), Shifts.All[0], 0, 0);
        Assert.IsTrue(p.Unlocked(1));
        Assert.Greater(p.tips, 0);
        CollectionAssert.Contains(p.trophies, "first");
    }

    [Test]
    public void StarsNeverGoDown()
    {
        var p = new Profile();
        p.stars[0] = 3;
        p.Finish(Done(Shifts.All[0]), Shifts.All[0], 0, 0);
        Assert.AreEqual(3, p.stars[0]);
    }

    [Test]
    public void ShopTakesTipsOnce()
    {
        var p = new Profile { tips = 1000 };
        Assert.IsTrue(p.BuyBot(1));
        Assert.IsFalse(p.BuyBot(1));
        Assert.AreEqual(700, p.tips);
        Assert.IsTrue(p.BuyPaint(1, 2));
        Assert.IsTrue(p.Upgrade(0));
        Assert.AreEqual(700 - Catalog.PaintPrice - 100, p.tips);
        Assert.IsFalse(p.BuyBot(5));
    }

    [Test]
    public void DailyPaysOncePerDay()
    {
        var p = new Profile();
        var spec = Catalog.Daily(new DateTime(2026, 12, 21));
        var r = new Run(Catalog.ForDaily(spec));
        Assert.AreEqual(100, p.Finish(r, null, 0, 20261221).payout);
        Assert.AreEqual(0, p.Finish(r, null, 0, 20261221).payout);
        Assert.AreEqual(100, p.Finish(r, null, 0, 20261222).payout);
    }

    [Test]
    public void DailyIsTheSameAllDay()
    {
        var a = Catalog.Daily(new DateTime(2026, 5, 4, 1, 0, 0));
        var b = Catalog.Daily(new DateTime(2026, 5, 4, 23, 0, 0));
        Assert.AreEqual(a.seed, b.seed);
        Assert.AreEqual(a.bot, b.bot);
    }

    [Test]
    public void ThirtyDeliveriesAndThirtyTrophiesWithUniqueIds()
    {
        Assert.AreEqual(30, Shifts.All.Length);
        for (int i = 0; i < 30; i++) Assert.AreEqual(i, Shifts.All[i].Id);
        var ids = new HashSet<string>();
        foreach (var t in Trophies.All) Assert.IsTrue(ids.Add(t.id));
        Assert.AreEqual(30, ids.Count);
    }

    [Test]
    public void EveryRobotChangesSomething()
    {
        for (int b = 0; b < Catalog.Bots.Length; b++)
        {
            var plain = new RunSetup { mode = Mode.Shift, batteries = 3 };
            var fit = new RunSetup { mode = Mode.Shift, batteries = 3 };
            Catalog.Fit(fit, b, new int[5]);
            bool same = fit.batteries == plain.batteries && fit.shields == 0 && fit.magnet == 0f && fit.tipScale == 1f
                && fit.traits.airJump == plain.traits.airJump && fit.traits.glide == 1f && fit.traits.slide == 1f;
            Assert.IsFalse(same, Catalog.Bots[b].name);
        }
    }
}
