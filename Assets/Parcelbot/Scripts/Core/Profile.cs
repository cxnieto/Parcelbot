using System;
using System.Collections.Generic;

[Serializable]
public class Profile
{
    public int tips, bot, best, bestMeters, runs, dailyBest, dailyKey, dailies, lastDaily, deaths, bosses;
    public int lifeTips, lifeParcels, lifeBounces, lifeBroken, lifeCables, lifeGold, lifePowers, lifeJumps, bestStreak;
    public float lifeMeters;
    public int[] stars = new int[30], upgrades = new int[5], paints = { 1, 1, 1, 1, 1, 1 }, paint = new int[6], decals = { 1, 1, 1, 1, 1, 1 }, decal = new int[6];
    public bool[] bots = { true, false, false, false, false, false };
    public float[] trials = new float[5];
    public List<string> trophies = new();

    public int Stars { get { int n = 0; foreach (int s in stars) n += s; return n; } }

    public int DistrictStars(int d)
    {
        int n = 0;
        for (int i = 0; i < 6; i++) n += stars[d * 6 + i];
        return n;
    }

    public bool Unlocked(int id) => id == 0 || stars[id - 1] > 0;
    public bool DistrictOpen(int d) => Unlocked(d * 6);

    bool Spend(int price)
    {
        if (tips < price) return false;
        tips -= price;
        return true;
    }

    public void Earn(int n)
    {
        if (n <= 0) return;
        tips += n;
        lifeTips += n;
    }

    public bool BuyBot(int i)
    {
        if (bots[i] || !Spend(Catalog.Bots[i].price)) return false;
        return bots[i] = true;
    }

    public bool OwnsPaint(int b, int p) => (paints[b] & (1 << p)) != 0;
    public bool OwnsDecal(int b, int p) => (decals[b] & (1 << p)) != 0;

    public bool BuyPaint(int b, int p)
    {
        if (OwnsPaint(b, p) || !Spend(Catalog.PaintPrice)) return false;
        paints[b] |= 1 << p;
        return true;
    }

    public bool BuyDecal(int b, int p)
    {
        if (OwnsDecal(b, p) || !Spend(Catalog.DecalPrice)) return false;
        decals[b] |= 1 << p;
        return true;
    }

    public bool Upgrade(int i)
    {
        if (upgrades[i] >= Catalog.MaxLevel || !Spend(Catalog.UpgradePrice(upgrades[i]))) return false;
        upgrades[i]++;
        return true;
    }

    public RunReport Finish(Run r, Shift shift, int trial, int today)
    {
        var o = new RunReport { payout = r.Payout };
        runs++;
        lifeMeters += r.Meters;
        lifeParcels += r.parcels;
        lifeBounces += r.bounces;
        lifeBroken += r.broken;
        lifeCables += r.cables;
        lifeGold += r.gold;
        lifePowers += r.powers;
        lifeJumps += r.jumps;
        bestStreak = Math.Max(bestStreak, r.bestStreak);
        if (!r.finished && r.setup.mode != Mode.Trial) deaths++;
        switch (r.setup.mode)
        {
            case Mode.Shift:
                o.stars = r.Stars(shift);
                int gained = Math.Max(0, o.stars - stars[shift.Id]);
                if (shift.Boss && r.finished && stars[shift.Id] == 0) bosses++;
                stars[shift.Id] = Math.Max(stars[shift.Id], o.stars);
                o.payout += gained * 40;
                break;
            case Mode.Endless:
                o.record = r.Score > best;
                best = Math.Max(best, r.Score);
                bestMeters = Math.Max(bestMeters, (int)r.Meters);
                break;
            case Mode.Daily:
                if (dailyKey != today) { dailyKey = today; dailyBest = 0; }
                o.record = r.Score > dailyBest;
                dailyBest = Math.Max(dailyBest, r.Score);
                if (lastDaily != today) { lastDaily = today; dailies++; o.payout += 100; }
                break;
            case Mode.Trial:
                if (!r.finished) break;
                o.record = trials[trial] <= 0f || r.time < trials[trial];
                int before = trials[trial] > 0f ? Trials.Medal(trial, trials[trial]) : 0;
                if (o.record) trials[trial] = r.time;
                o.stars = Trials.Medal(trial, r.time);
                o.payout += Math.Max(0, o.stars - before) * 60;
                break;
        }
        Earn(o.payout);
        o.trophies = Trophies.Check(this, r);
        return o;
    }
}

public class RunReport
{
    public int payout, stars;
    public bool record;
    public List<Trophy> trophies;
}

public class Trophy
{
    public string id, name, text;
    public Func<Profile, Run, bool> test;
}

public static class Trophies
{
    static Trophy T(string id, string name, string text, Func<Profile, Run, bool> test) => new() { id = id, name = name, text = text, test = test };

    static int Medal(Profile p, int least)
    {
        int n = 0;
        for (int i = 0; i < 5; i++) if (p.trials[i] > 0f && Trials.Medal(i, p.trials[i]) >= least) n++;
        return n;
    }

    static int Owned(Profile p)
    {
        int n = 0;
        foreach (bool b in p.bots) if (b) n++;
        return n;
    }

    static int Extras(int[] masks)
    {
        int n = 0;
        foreach (int m in masks) for (int i = 1; i < 4; i++) if ((m & (1 << i)) != 0) n++;
        return n;
    }

    public static readonly Trophy[] All =
    {
        T("first", "Clocked in", "Finish a delivery", (p, r) => p.Stars > 0),
        T("stars15", "Good courier", "Earn 15 stars", (p, r) => p.Stars >= 15),
        T("stars45", "Great courier", "Earn 45 stars", (p, r) => p.Stars >= 45),
        T("stars90", "Top courier", "Earn all 90 stars", (p, r) => p.Stars >= 90),
        T("boss1", "Bird control", "Beat the Pigeon King", (p, r) => p.stars[5] > 0),
        T("boss2", "Clean street", "Beat the Sweeper", (p, r) => p.stars[11] > 0),
        T("boss3", "Crab dinner", "Beat Old Pincher", (p, r) => p.stars[17] > 0),
        T("boss4", "Pruned", "Beat Snapdragon", (p, r) => p.stars[23] > 0),
        T("boss5", "Past midnight", "Beat the Cuckoo", (p, r) => p.stars[29] > 0),
        T("run500", "Warm wheels", "Roll 500 m in Endless", (p, r) => p.bestMeters >= 500),
        T("run1500", "City tour", "Roll 1,500 m in Endless", (p, r) => p.bestMeters >= 1500),
        T("run2500", "Full circle", "Visit all five districts in one run", (p, r) => p.bestMeters >= 2500),
        T("score5", "Five digits", "Score 10,000 in Endless", (p, r) => p.best >= 10000),
        T("km42", "Marathon", "Roll 42 km in total", (p, r) => p.lifeMeters >= 42000f),
        T("parcels", "Full truck", "Collect 500 parcels", (p, r) => p.lifeParcels >= 500),
        T("gold", "Signed for", "Find 10 gold parcels", (p, r) => p.lifeGold >= 10),
        T("bounce", "Air rage", "Bounce on 50 drones", (p, r) => p.lifeBounces >= 50),
        T("bounce3", "No floor", "Bounce on 6 drones in one run", (p, r) => r != null && r.bounces >= 6),
        T("crates", "Fragile", "Break 100 crates", (p, r) => p.lifeBroken >= 100),
        T("cables", "Line work", "Ride 40 cables", (p, r) => p.lifeCables >= 40),
        T("streak15", "On a roll", "Reach a x25 streak", (p, r) => p.bestStreak >= 25),
        T("streak40", "Sort master", "Reach a x100 streak", (p, r) => p.bestStreak >= 100),
        T("powers", "Overcharged", "Pick up 50 power ups", (p, r) => p.lifePowers >= 50),
        T("clean", "Not a scratch", "Finish a delivery from 3-1 on without a hit", (p, r) => r != null && r.setup.mode == Mode.Shift && r.finished && r.Flawless && r.course.slabs[0].district >= 2),
        T("bots", "Fleet", "Own every robot", (p, r) => Owned(p) >= 6),
        T("maxed", "Tinkerer", "Max out an upgrade", (p, r) => Array.Exists(p.upgrades, u => u >= Catalog.MaxLevel)),
        T("paint", "Fresh coat", "Buy 5 paints or decals", (p, r) => Extras(p.paints) + Extras(p.decals) >= 5),
        T("trial", "On time", "Win a medal in every time trial", (p, r) => Medal(p, 1) >= 5),
        T("trialgold", "Ahead of time", "Win gold in every time trial", (p, r) => Medal(p, 3) >= 5),
        T("daily", "Regular route", "Play 7 daily routes", (p, r) => p.dailies >= 7),
    };

    public static List<Trophy> Check(Profile p, Run r)
    {
        var fresh = new List<Trophy>();
        foreach (var t in All)
        {
            if (p.trophies.Contains(t.id) || !t.test(p, r)) continue;
            p.trophies.Add(t.id);
            fresh.Add(t);
        }
        return fresh;
    }
}
