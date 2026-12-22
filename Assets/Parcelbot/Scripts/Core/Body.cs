using System;

public struct Pad
{
    public bool jump, duck;
}

public struct Traits
{
    public float jump, airJump, glide, slide;
    public int airJumps;

    public static Traits Default => new() { jump = Body.JumpSpeed, airJump = Body.AirJumpSpeed, glide = 1f, slide = 1f, airJumps = 1 };
}

public enum Bump { None, Crash, Fell }

public struct Body
{
    public const float JumpSpeed = 13f, AirJumpSpeed = 11f, Gravity = 34f, ReleaseScale = 2.2f, DuckScale = 3.5f, BounceSpeed = 13.5f;
    public const float Half = 0.26f, StandHeight = 1.12f, DuckHeight = 0.58f, StepUp = 0.35f, Reach = 1.45f, SlideTime = 0.45f, SlideBoost = 1.25f, CableBoost = 1.15f;
    const float Coyote = 0.08f, Buffer = 0.1f;

    public float x, y, vy, slide, coyote, buffer;
    public int airJumps, slab, item, cable;
    public bool grounded, ducking, wasJump, wasDuck, usedAirJump, airJumped, bounced, grabbed, landed, jumped;

    public static Body At(float x, float y) => new() { x = x, y = y, grounded = true, cable = -1, airJumps = 1 };

    public float Height => ducking ? DuckHeight : StandHeight;
    public bool Sliding => slide > 0f && ducking;
    public float SpeedScale => cable >= 0 ? CableBoost : Sliding ? SlideBoost : 1f;

    public Bump Step(Course c, Pad pad, float speed, float dt, in Traits t)
    {
        bool press = pad.jump && !wasJump, duckPress = pad.duck && !wasDuck;
        wasJump = pad.jump;
        wasDuck = pad.duck;
        airJumped = bounced = grabbed = landed = jumped = false;
        buffer = press ? Buffer : MathF.Max(0f, buffer - dt);
        slide = MathF.Max(0f, slide - dt);

        x += speed * SpeedScale * dt;

        if (cable >= 0)
        {
            var line = c.items[cable];
            airJumps = t.airJumps;
            if (press) { vy = t.jump * 0.9f; cable = -1; buffer = 0f; jumped = true; }
            else if (duckPress) { vy = -2f; cable = -1; }
            else if (x > line.x + line.length) { vy = 5f; cable = -1; }
            else { y = line.y + line.drop * (x - line.x) / line.length - Reach; vy = 0f; return Bump.None; }
        }

        slab = c.SlabAt(x + Half, slab);
        var s = c.slabs[slab];
        bool over = x + Half >= s.x0 && x - Half <= s.x1;
        if (!over && slab > 0 && x - Half <= c.slabs[slab - 1].x1) { s = c.slabs[slab - 1]; over = true; }
        if (over && slab > 0 && x - Half < s.x0 && y < s.y - StepUp)
        {
            var prev = c.slabs[slab - 1];
            if (prev.x1 >= s.x0 - 0.01f || x + Half > s.x0 + 0.12f) return Bump.Crash;
        }

        if (grounded)
        {
            airJumps = t.airJumps;
            coyote = Coyote;
            if (!over || y > s.y + 0.02f) grounded = false;
            else y = s.y;
        }
        else coyote = MathF.Max(0f, coyote - dt);

        ducking = pad.duck && grounded;
        if (duckPress && grounded) slide = SlideTime * t.slide;

        if (buffer > 0f)
        {
            if (grounded || coyote > 0f) { vy = t.jump; grounded = ducking = false; coyote = buffer = slide = 0f; jumped = true; }
            else if (press && airJumps > 0) { vy = t.airJump; airJumps--; buffer = 0f; usedAirJump = airJumped = jumped = true; }
        }

        if (!grounded)
        {
            float g = Gravity;
            if (vy > 0f && !pad.jump) g *= ReleaseScale;
            if (vy < 0f && pad.jump) g *= t.glide;
            if (pad.duck) g *= DuckScale;
            float before = y;
            vy -= g * dt;
            y += vy * dt;
            if (over && vy <= 0f && before >= s.y - StepUp && y <= s.y)
            {
                y = s.y;
                vy = 0f;
                grounded = landed = true;
                airJumps = t.airJumps;
                ducking = pad.duck;
                if (pad.duck) slide = SlideTime * t.slide;
            }
            else if (y < s.y - 6f) return Bump.Fell;
        }
        return Bump.None;
    }

    public bool Touches(in Item i, float grow = 0f)
    {
        i.Box(out float x0, out float x1, out float y0, out float y1);
        return x + Half + grow > x0 && x - Half - grow < x1 && y + Height + grow > y0 && y - grow < y1;
    }

    public bool Bounces(in Item i) => i.kind == Kind.Drone && vy < 0f && y > i.y - 0.15f;

    public void Bounce(in Traits t)
    {
        vy = BounceSpeed;
        y += 0.05f;
        grounded = false;
        airJumps = t.airJumps;
        bounced = true;
    }

    public bool CanGrab(in Item i)
    {
        if (i.kind != Kind.Cable || cable >= 0 || grounded || x < i.x || x > i.x + i.length - 0.5f) return false;
        float hand = y + Reach, line = i.y + i.drop * (x - i.x) / i.length;
        return vy < 3f && MathF.Abs(hand - line) < 0.3f;
    }
}
