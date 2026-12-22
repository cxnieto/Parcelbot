using System;

public enum Order { NoHit, NoAirJump, Bounce, Break, Gold, Cable, Streak }

public class Shift
{
    public int district, index, seed;
    public string client, note;
    public Order order;
    public int amount;
    public float speed, seconds;

    public bool Boss => index == 5;
    public int Id => district * 6 + index;
    public string Code => Boss ? "BOSS" : $"{district + 1}-{index + 1}";

    public string OrderText => order switch
    {
        Order.NoHit => "Do not get hit",
        Order.NoAirJump => "No double jumps",
        Order.Bounce => $"Bounce on {amount} drones",
        Order.Break => $"Slide through {amount} crates",
        Order.Gold => "Find the gold parcel",
        Order.Cable => amount == 1 ? "Ride a cable" : $"Ride {amount} cables",
        _ => $"Reach a x{amount} streak",
    };
}

public static class Shifts
{
    public const int CellsNeeded = 5, PerDistrict = 6;

    static Shift S(int d, int i, int seed, string client, string note, Order order, int amount) => new()
    {
        district = d, index = i, seed = seed, client = client, note = note, order = order, amount = amount,
        speed = 7.6f + d * 0.65f + i * 0.16f, seconds = i == 5 ? 60f : 34f + i * 2.5f + d * 2f,
    };

    public static readonly Shift[] All =
    {
        S(0, 0, 101, "Mrs. Peel", "It is only soup. Please hurry, it is only warm soup.", Order.NoHit, 0),
        S(0, 1, 102, "Otto", "Kick the crates. I packed them badly on purpose.", Order.Break, 3),
        S(0, 2, 103, "Nurse Fig", "Steady hands. The jars in there have opinions.", Order.NoHit, 0),
        S(0, 3, 104, "The Twins", "We bet you cannot do it with one jump. Each.", Order.NoAirJump, 0),
        S(0, 4, 105, "Mr. Quill", "I pay by the flourish. Do not stop collecting.", Order.Streak, 20),
        S(0, 5, 106, "Pigeon King", "These roofs are mine. So is that box.", Order.NoHit, 0),

        S(1, 0, 201, "Auntie Bo", "Bring the noodles. Break whatever is in the way.", Order.Break, 5),
        S(1, 1, 202, "Percy", "The patrol drones hate me. Step on a few.", Order.Bounce, 2),
        S(1, 2, 203, "Lamp Seller", "Mind the lanterns. Every one is hand made.", Order.NoHit, 0),
        S(1, 3, 204, "Mrs. Peel", "The soup was cold. Fewer theatrics this time.", Order.NoAirJump, 0),
        S(1, 4, 205, "Coin Uncle", "Pick up everything. I will know.", Order.Streak, 28),
        S(1, 5, 206, "The Sweeper", "Street closes at nine. It is nine.", Order.NoHit, 0),

        S(2, 0, 301, "Captain Rue", "Take the cable. The pier is mostly holes.", Order.Cable, 1),
        S(2, 1, 302, "Dov", "Something gold went missing here. Not by me.", Order.Gold, 1),
        S(2, 2, 303, "Net Mender", "Hop the drones like stepping stones.", Order.Bounce, 3),
        S(2, 3, 304, "Otto", "Same as before. Worse crates.", Order.Break, 6),
        S(2, 4, 305, "Night Clerk", "The form says undamaged. I check.", Order.NoHit, 0),
        S(2, 5, 306, "Old Pincher", "Nothing leaves my dock.", Order.NoHit, 0),

        S(3, 0, 401, "Professor Moss", "Seeds inside. They dislike being shaken.", Order.NoHit, 0),
        S(3, 1, 402, "Ivy", "Swing on the lines, leave the vines alone.", Order.Cable, 2),
        S(3, 2, 403, "Beekeeper", "The gold one is honey. Bring it too.", Order.Gold, 1),
        S(3, 3, 404, "Percy", "They found me again. More drones, please.", Order.Bounce, 4),
        S(3, 4, 405, "The Twins", "Fifty in a row, or it did not happen. Fine, thirty six.", Order.Streak, 36),
        S(3, 5, 406, "Snapdragon", "You smell like cardboard. Delicious.", Order.NoHit, 0),

        S(4, 0, 501, "Clock Nurse", "Bring the spare gear. Mind the working ones.", Order.Break, 6),
        S(4, 1, 502, "Mr. Quill", "Forty four without a pause. Then we talk.", Order.Streak, 44),
        S(4, 2, 503, "Captain Rue", "Cables again. I have a type.", Order.Cable, 2),
        S(4, 3, 504, "Tin Widow", "He hid the gold parcel up here. Typical.", Order.Gold, 1),
        S(4, 4, 505, "Mrs. Peel", "Last soup of the night. Not one drop.", Order.NoHit, 0),
        S(4, 5, 506, "The Cuckoo", "One minute to midnight. Run.", Order.NoHit, 0),
    };

    static Shape Wanted(Order o) => o switch
    {
        Order.Bounce => Shape.Drone,
        Order.Break => Shape.Crate,
        Order.Gold => Shape.DroneGap,
        Order.Cable => Shape.CableGap,
        _ => Shape.Low,
    };

    public static Course Build(Shift s)
    {
        var c = new Course();
        int tier = Math.Min(5, s.district + (s.index + 2) / 2);
        var w = new Weaver(c, s.seed, s.district, tier);
        w.Begin(s.speed * 1.6f);
        float end = s.speed * s.seconds;
        int n = 0;
        var wanted = Wanted(s.order);
        while (w.x < end)
        {
            n++;
            if (s.Boss)
            {
                if (n % 3 == 0) { w.Charge(n % 6 == 0); w.Rest(s.speed); }
                else if (n % 3 == 1) w.Bombs(s.speed);
                else w.Add(w.Pick(), s.speed);
            }
            else if (n % 3 == 0 && wanted != Shape.Low) w.Add(wanted, s.speed);
            else w.Add(s.order == Order.NoAirJump ? Single(w) : w.Pick(), s.speed);
            w.Rest(s.speed);
            if (n % 9 == 5) w.PowerUp((s.seed + n) % 5, s.speed);
        }
        w.End(s.speed * 2.4f);
        return c;
    }

    static Shape Single(Weaver w)
    {
        Shape p;
        do p = w.Pick(); while (p == Shape.LongGap);
        return p;
    }

    public static int ParcelGoal(Course c) => (int)MathF.Ceiling(c.Count(Kind.Parcel) * 0.7f);
}

public static class Pace
{
    public const float Start = 7f, Max = 15f, Gain = 0.18f, DistrictLength = 500f;
    public const int ParcelValue = 25;

    public static float Speed(float seconds, float start = Start) => MathF.Min(Max, start + MathF.Max(0f, seconds) * Gain);
    public static int Tier(float meters) => Math.Min(5, 1 + (int)(meters / 180f));
    public static int Score(float meters, int parcels) => (int)MathF.Floor(MathF.Max(0f, meters)) + Math.Max(0, parcels) * ParcelValue;
}

public class Stream
{
    public readonly Course course = new();
    readonly Weaver weaver;
    readonly Random rng;
    readonly float start;
    int n;
    float time;

    public Stream(int seed, int firstDistrict, float startSpeed = Pace.Start)
    {
        rng = new Random(seed * 31 + 7);
        start = startSpeed;
        first = firstDistrict;
        weaver = new Weaver(course, seed, firstDistrict, 1);
        weaver.Begin(startSpeed * 2f);
        Extend(120f);
    }

    readonly int first;

    public void Extend(float until)
    {
        while (weaver.x < until)
        {
            float speed = Pace.Speed(time, start), before = weaver.x;
            int d = (first + (int)(weaver.x / Pace.DistrictLength)) % 5;
            if (d != weaver.district) { weaver.Flush(); weaver.district = d; }
            weaver.tier = Pace.Tier(weaver.x);
            weaver.Add(weaver.Pick(), speed);
            weaver.Rest(speed);
            if (++n % 10 == 6) weaver.PowerUp(rng.Next(5), speed);
            time += (weaver.x - before) / speed;
        }
        weaver.Flush();
    }
}

public static class Trials
{
    public const float Speed = 9.5f, Seconds = 45f;
    static readonly float[] Scale = { 0.97f, 1.03f, 1.14f };

    public static float Limit(int district, int tier) => Build(district).finish / Speed * Scale[Math.Max(0, Math.Min(2, tier))];

    public static Course Build(int district)
    {
        var c = new Course();
        var w = new Weaver(c, 9000 + district * 17, district, 4);
        w.Begin(Speed * 1.6f);
        while (w.x < Speed * Seconds) { w.Add(w.Pick(), Speed); w.Rest(Speed); }
        w.End(Speed * 2f);
        return c;
    }

    public static int Medal(int district, float time)
    {
        for (int i = 0; i < 3; i++) if (time <= Limit(district, i)) return 3 - i;
        return 0;
    }
}
