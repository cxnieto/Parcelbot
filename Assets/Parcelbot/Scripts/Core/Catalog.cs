using System;

public class BotSpec
{
    public string name, blurb;
    public int price;
    public string[] primary, secondary;
}

public struct DailySpec
{
    public int seed, bot, district, twist;
    public string Twist => Catalog.Twists[twist];
}

public static class Catalog
{
    public const int PaintPrice = 120, MaxLevel = 5;
    public static readonly string[] Districts = { "ROOFTOPS", "MARKET ROW", "THE DOCKS", "GLASSHOUSES", "CLOCKTOWER" };
    public static readonly string[] Bosses = { "PIGEON KING", "THE SWEEPER", "OLD PINCHER", "SNAPDRAGON", "THE CUCKOO" };
    public static readonly string[] PowerNames = { "Magnet", "Shield", "Rocket", "Double", "Slow time" };
    public static readonly string[] Twists = { "Fast start", "One spare battery", "Magnet all night", "Double tips" };
    public static readonly string[] Decals = { "None", "Stripe", "Star", "Fragile" };
    public const int DecalPrice = 180;

    static BotSpec B(string n, string blurb, int price, string[] p, string[] s) => new() { name = n, blurb = blurb, price = price, primary = p, secondary = s };

    public static readonly BotSpec[] Bots =
    {
        B("PIP", "Carries a spare battery on every shift.", 0, new[] { "3FA79B", "E24A4A", "3B6FB5", "B9C4CF" }, new[] { "F28A3C", "FFF1D6", "FFC04D", "4C5872" }),
        B("HOP", "Springs. The second jump is as high as the first.", 300, new[] { "F08CA0", "9BE0B8", "FFC04D", "7A5A86" }, new[] { "4A3560", "1F7A7A", "E24A4A", "FFE67A" }),
        B("TUG", "Starts every run with a shield.", 600, new[] { "E24A4A", "4E9A4A", "4C5872", "E6C68B" }, new[] { "FFC04D", "FFF1D6", "F28A3C", "7A4B32" }),
        B("WHIRL", "Hold jump on the way down to glide.", 900, new[] { "7FC4E8", "F28A3C", "9BE0B8", "FFF1D6" }, new[] { "FFF1D6", "4A3560", "F08CA0", "3B6FB5" }),
        B("MAG", "Pulls in parcels and tips from close by.", 1500, new[] { "FFC04D", "3B6FB5", "E24A4A", "A3CF57" }, new[] { "243A6B", "FFC04D", "FFF1D6", "2F6142" }),
        B("DASH", "Longer slides and half again the tips.", 2400, new[] { "4A3560", "1B1626", "E24A4A", "3FA79B" }, new[] { "A3CF57", "FFC04D", "FFFFFF", "FFE67A" }),
    };

    public static int UpgradePrice(int level) => 100 + level * 100;

    public static float PowerTime(Power p, int level) => p switch
    {
        Power.Magnet => 6f + level * 1.5f,
        Power.Rocket => 2.5f + level * 0.5f,
        Power.Double => 7f + level * 2f,
        Power.Slow => 4f + level,
        _ => 0f,
    };

    public static void Fit(RunSetup s, int bot, int[] upgrades)
    {
        var t = Traits.Default;
        if (bot == 0 && s.mode == Mode.Shift) s.batteries++;
        if (bot == 1) t.airJump = Body.JumpSpeed;
        if (bot == 2) s.shields++;
        if (bot == 3) t.glide = 0.35f;
        if (bot == 4) s.magnet = 1.7f;
        if (bot == 5) { t.slide = 1.6f; s.tipScale *= 1.5f; }
        s.traits = t;
        for (int i = 0; i < 5; i++) s.powerTime[i] = PowerTime((Power)i, upgrades[i]);
        if (upgrades[1] >= 3) s.shields++;
        if (upgrades[1] >= 5) s.shields++;
    }

    public static DailySpec Daily(DateTime day)
    {
        int key = day.Year * 10000 + day.Month * 100 + day.Day;
        var r = new Random(key);
        return new DailySpec { seed = key, bot = r.Next(Bots.Length), district = r.Next(5), twist = r.Next(Twists.Length) };
    }

    public static RunSetup ForShift(Shift s, int bot, int[] up)
    {
        var r = new RunSetup { mode = Mode.Shift, course = Shifts.Build(s), speed = s.speed, batteries = 3, cellsNeeded = s.Boss ? Shifts.CellsNeeded : 0 };
        Fit(r, bot, up);
        return r;
    }

    public static RunSetup ForEndless(int seed, int bot, int[] up)
    {
        var st = new Stream(seed, 0);
        var r = new RunSetup { mode = Mode.Endless, stream = st, course = st.course, speed = Pace.Start, batteries = 1 };
        Fit(r, bot, up);
        return r;
    }

    public static RunSetup ForDaily(DailySpec d)
    {
        float start = d.twist == 0 ? 10f : Pace.Start;
        var st = new Stream(d.seed, d.district, start);
        var r = new RunSetup { mode = Mode.Daily, stream = st, course = st.course, speed = start, batteries = d.twist == 1 ? 2 : 1 };
        Fit(r, d.bot, new int[5]);
        if (d.twist == 2) r.magnet = 2.6f;
        if (d.twist == 3) r.tipScale *= 2f;
        return r;
    }

    public static RunSetup ForTrial(int district, int bot)
    {
        var r = new RunSetup { mode = Mode.Trial, course = Trials.Build(district), speed = Trials.Speed, batteries = 1 };
        Fit(r, bot, new int[5]);
        r.shields = 0;
        return r;
    }
}
