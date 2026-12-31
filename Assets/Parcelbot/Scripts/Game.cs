using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Game : MonoBehaviour
{
    const float Dt = 1f / 120f, Beat = 0.45f;
    static readonly string[] Songs = { "rooftops", "market", "docks", "glass", "clock" };

    enum State { Menu, Play, Paused, Falling, Over }

    State state;
    World world;
    Hud hud;
    Menu menu;
    BotView bot;
    Run run;
    Shift shift;
    Action again;
    Course stage;
    Body idle;
    int trial, day, stageDistrict = -2, bestBefore;
    float debt, overTime, rumble, humming, freeze, ready, lastX, lastY;
    bool showroom, mute, away;
    Pad kept;

    static Profile P => Save.Data;

    void Start()
    {
        InputSystem.onDeviceChange += Unplugged;
        world = gameObject.AddComponent<World>();
        world.Init(Camera.main);
        bot = new GameObject("Bot").AddComponent<BotView>();
        hud = new Hud();
        menu = new Menu(this);
        menu.Home();
    }

    void Unplugged(InputDevice d, InputDeviceChange c)
    {
        if (d is Gamepad && c is InputDeviceChange.Disconnected or InputDeviceChange.Removed) away = true;
    }

    void OnApplicationFocus(bool on) { if (!on) away = true; }

    public void Attract(int district)
    {
        Dress(P.bot);
        if (district < 0) district = stageDistrict >= 0 ? stageDistrict : 0;
        if (state == State.Menu && district == stageDistrict) return;
        state = State.Menu;
        stageDistrict = district;
        hud.Hide();
        stage = new Course();
        stage.slabs.Add(new Slab { x0 = -40f, x1 = 40000f, y = 0f, district = district });
        idle = Body.At(0f, 0f);
        world.Load(stage, new HashSet<int>());
        Sound.Music("menu");
    }

    public void Showcase(int b)
    {
        if (state == State.Paused) return;
        showroom = b >= 0;
        bot.transform.localScale = Vector3.one * (showroom ? 1.7f : 1f);
        Dress(showroom ? b : P.bot);
    }

    void Dress(int b) => bot.Dress(b, P.paint[b], P.decal[b]);

    public void StartShift(Shift s)
    {
        shift = s;
        again = () => StartShift(s);
        Dress(P.bot);
        Launch(Catalog.ForShift(s, P.bot, P.upgrades), s.Boss ? s.district : -1);
        hud.Banner(s.Boss ? Catalog.Bosses[s.district] : s.client, s.Boss ? "Grab the charge cells" : s.OrderText, 2.4f);
        Sound.Music(s.Boss ? "boss" : Songs[s.district]);
    }

    public void StartEndless()
    {
        shift = null;
        again = StartEndless;
        Dress(P.bot);
        bestBefore = P.best;
        Launch(Catalog.ForEndless(UnityEngine.Random.Range(1, 1000000), P.bot, P.upgrades));
        hud.Banner(Catalog.Districts[0], "Roll", 1.6f);
        Sound.Music(Songs[0]);
    }

    /// The route belongs to the night it was handed out, even if midnight passes on the way.
    public void StartDaily(DailySpec d, int night)
    {
        shift = null;
        day = night;
        again = () => StartDaily(d, night);
        Dress(d.bot);
        bestBefore = P.dailyKey == night ? P.dailyBest : 0;
        Launch(Catalog.ForDaily(d));
        hud.Banner("DAILY ROUTE", d.Twist, 2f);
        Sound.Music(Songs[d.district]);
    }

    public void StartTrial(int district)
    {
        shift = null;
        trial = district;
        again = () => StartTrial(district);
        Dress(P.bot);
        Launch(Catalog.ForTrial(district, P.bot));
        hud.Banner("GO", "Next star  " + Hud.Clock(Trials.Limit(district, 2 - Mathf.Min(2, P.trials[district] > 0f ? Trials.Medal(district, P.trials[district]) : 0))), 1.6f);
        Sound.Music(Songs[district]);
    }

    void Launch(RunSetup setup, int boss = -1)
    {
        menu.Close();
        showroom = false;
        bot.transform.localScale = Vector3.one;
        run = new Run(setup);
        debt = overTime = freeze = ready = 0f;
        (lastX, lastY) = (run.body.x, run.body.y);
        kept = default;
        mute = true;
        stageDistrict = -2;
        state = State.Play;
        world.Load(run.course, run.gone, boss);
        hud.Begin(run, shift, bestBefore);
    }

    // a tap that starts and ends between two frames still counts
    static bool Down(UnityEngine.InputSystem.Controls.ButtonControl b) => b.isPressed || b.wasPressedThisFrame;

    Pad Read()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        var p = new Pad
        {
            jump = (k != null && (Down(k.spaceKey) || Down(k.wKey) || Down(k.upArrowKey))) || (m != null && Down(m.leftButton)) || (g != null && Down(g.buttonSouth)),
            duck = (k != null && (Down(k.sKey) || Down(k.downArrowKey))) || (m != null && Down(m.rightButton)) || (g != null && (Down(g.buttonEast) || Down(g.leftStick.down) || Down(g.dpad.down))),
        };
        // the press that chose GO or RESUME is not a jump
        mute &= p.jump || p.duck;
        return mute ? default : p;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool esc = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
        bool east = g != null && g.buttonEast.wasPressedThisFrame;

        bool left = away;
        away = false;
        Sound.Quiet(state == State.Paused);

        switch (state)
        {
            case State.Menu:
                if (esc || east) menu.Back();
                idle.x += 4f * dt;
                bot.Frame(idle, 4f, dt, true, false, false);
                bot.Shield(0);
                world.Frame(idle.x, 0f, 4f, dt, false, showroom ? 5.2f : -0.75f);
                break;

            case State.Play:
                if (esc || left) { Pause(true); break; }
                if (ready > 0f) Ready(dt);
                else Play(dt);
                break;

            case State.Paused:
                if (!esc && !east) break;
                if (menu.Open) menu.Back();
                else Pause(false);
                break;

            case State.Falling:
                After(dt);
                break;

            case State.Over:
                if (esc || east) Leave();
                Scenery(dt * 0.25f, true);
                break;
        }
        hud.Frame(dt);

        rumble = Mathf.MoveTowards(rumble, 0f, dt * 2f);
        Hum(Options.Rumble && state != State.Paused ? rumble : 0f);
#if UNITY_EDITOR
        if (k != null && state == State.Play) Cheat(k);
        if (k != null && state is State.Menu or State.Over)
            for (int i = 0; i < 10; i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame) StartShift(Shifts.All[i < 5 ? i * 6 + (i == 2 ? 0 : i == 3 ? 1 : 2) : (i - 5) * 6 + 5]);
        if (k != null && state == State.Menu && k.f8Key.wasPressedThisFrame) { for (int i = 0; i < 29; i++) P.stars[i] = Mathf.Max(1, P.stars[i]); P.Earn(5000); menu.Home(); }
#endif
    }

#if UNITY_EDITOR
    bool pilot;
    void Cheat(Keyboard k)
    {
        if (k.f5Key.wasPressedThisFrame) pilot = !pilot;
        if (k.f6Key.wasPressedThisFrame) run.power[(int)Power.Rocket] = 12f;
        if (k.f7Key.wasPressedThisFrame) run.batteries = 9;
        if (k.f9Key.wasPressedThisFrame) run.cells = Shifts.CellsNeeded - 1;
    }

    Pad Autopilot(Pad p)
    {
        if (!pilot) return p;
        var b = run.body;
        float reach = run.Speed * 0.3f;
        p = default;
        int s = run.course.SlabAt(b.x, b.slab);
        float edge = run.course.slabs[s].x1 - b.x;
        bool gap = s + 1 < run.course.slabs.Count && edge > 0f && edge < run.Speed * 0.09f;
        foreach (var it in run.course.items)
        {
            float d = it.x - b.x;
            if (!it.Solid || d < -0.9f || d > reach + 1f) continue;
            it.Box(out float x0, out float x1, out float y0, out _);
            bool high = y0 > b.y + Body.DuckHeight;
            if (high && x0 - b.x < 1.6f) p.duck = b.grounded || it.kind == Kind.Hang;
            else if (it.kind == Kind.Crate && b.grounded && x0 - b.x < 1.8f) p.duck = x0 - b.x < 1.4f;
            else if (!high && b.grounded && x0 - b.x < reach * 0.55f) gap = true;
        }
        p.jump = gap || (!b.grounded && b.vy > 0f);
        if (!b.grounded && b.vy < -4f && edge < 0f) p.jump = !b.wasJump;
        return p;
    }
#endif

    void Hum(float force)
    {
        if (force == humming) return;
        humming = force;
        Gamepad.current?.SetMotorSpeeds(force * 0.6f, force);
    }

    /// Three beats after a pause before the robot rolls again.
    void Ready(float dt)
    {
        ready -= dt;
        Read();
        hud.Banner(Mathf.CeilToInt(Mathf.Max(0.01f, ready) / Beat).ToString(), "", 0.1f);
        Scenery(0f, false);
    }

    void Play(float dt)
    {
        // what is pressed during a blow, or between two ticks, waits for the next tick
        var pad = Read();
        pad.jump |= kept.jump;
        pad.duck |= kept.duck;
        kept = pad;
        freeze -= dt;
        if (freeze <= 0f) debt += dt;
        while (debt >= Dt && !run.over)
        {
            debt -= Dt;
            kept = default;
            (lastX, lastY) = (run.body.x, run.body.y);
#if UNITY_EDITOR
            run.Tick(Autopilot(pad), Dt);
#else
            run.Tick(pad, Dt);
#endif
        }
        Cues();
        Scenery(dt, false);
        if (!run.over) return;
        state = State.Falling;
        overTime = 0f;
    }

    void Scenery(float dt, bool ended)
    {
        bool won = ended && run.finished, lost = ended && !run.finished && run.setup.mode != Mode.Trial;
        // the screen shows the point between the last two ticks, so nothing trembles at any refresh rate
        var body = run.body;
        if (!ended)
        {
            float k = Mathf.Clamp01(debt / Dt);
            body.x = Mathf.Lerp(lastX, body.x, k);
            if (Mathf.Abs(body.y - lastY) < 1f) body.y = Mathf.Lerp(lastY, body.y, k);
        }
        bot.Frame(body, lost ? 0f : won ? run.BaseSpeed * Mathf.Clamp01(1.1f - overTime) : run.Speed, dt, !lost, run.safe > 0f && !run.On(Power.Rocket) && !ended, run.On(Power.Rocket));
        bot.Shield(ended ? 0 : run.shields);
        world.Frame(body.x, body.y, run.Speed, dt, won && run.setup.cellsNeeded > 0);
        if (!ended && run.On(Power.Rocket)) world.Burst(bot.transform.position + new Vector3(-0.7f, 0.5f, 0f), PixelUi.Orange, 1, 1.5f, 0.24f);
        if (!ended && run.body.Sliding) world.Burst(bot.transform.position, PixelUi.Cream, 1, 1.4f, 0.12f);
    }

    void After(float dt)
    {
        overTime += dt;
        if (run.finished)
        {
            run.body.x += run.BaseSpeed * dt * Mathf.Clamp01(1.1f - overTime);
            var s = run.course.slabs[run.course.SlabAt(run.body.x, run.body.slab)];
            run.body.y = Mathf.MoveTowards(run.body.y, s.y, dt * 12f);
            run.body.grounded = run.body.y <= s.y + 0.01f;
            run.body.ducking = false;
            run.body.cable = -1;
        }
        else
        {
            run.body.vy -= Body.Gravity * dt;
            run.body.y += run.body.vy * dt;
        }
        Scenery(dt, true);
        if (overTime < (run.finished ? 1.3f : 1f)) return;
        state = State.Over;
        var report = P.Finish(run, shift, trial, run.setup.mode == Mode.Daily ? day : Save.Today);
        Save.Write();
        Action next = null;
        if (shift != null && run.finished && shift.Id < 29) next = () => { hud.Hide(); menu.Shifts((shift.Id + 1) / 6); };
        hud.Results(run, shift, report, trial, next, () => again(), Leave);
    }

    void Leave()
    {
        hud.Hide();
        if (shift != null) menu.Shifts(shift.district);
        else menu.Home();
    }

    void Pause(bool on)
    {
        state = on ? State.Paused : State.Play;
        ready = on ? 0f : Beat * 3f;
        mute = true;
        kept = default;
        hud.Pause(on, () => Pause(false), () => again(), () => { hud.Hide(); menu.Settings(() => Pause(true)); }, Leave);
    }

    void Buzz(float force) => rumble = Mathf.Max(rumble, force);

    void Cues()
    {
        foreach (var (cue, i) in run.cues)
        {
            Sound.For(cue, run.streak);
            var feet = new Vector3(run.body.x, run.body.y, 0f);
            var at = i >= 0 ? new Vector3(run.course.items[i].x, run.course.items[i].y, 0f) : feet;
            switch (cue)
            {
                case Cue.Jump: bot.Kick(-0.6f); world.Burst(feet, PixelUi.Cream, 4, 2f, 0.12f); break;
                case Cue.AirJump: bot.Kick(-0.6f); world.Burst(feet, PixelUi.Mint, 8, 2.6f); break;
                case Cue.Land: bot.Kick(1f); world.Burst(feet, PixelUi.Cream, 5, 2f, 0.12f); break;
                case Cue.Bounce: bot.Kick(1f); world.Burst(at, PixelUi.Orange, 14, 5f); world.Shake(0.25f); Buzz(0.3f); break;
                case Cue.Tip: world.Burst(at, PixelUi.Lemon, 4, 2.4f, 0.12f); break;
                case Cue.Parcel: world.Burst(at, PixelUi.Hex("E0AE6E"), 9, 3.4f); break;
                case Cue.Gold: world.Burst(at, PixelUi.Amber, 26, 6f); hud.Banner("GOLD PARCEL", "+25 tips", 1.4f); break;
                case Cue.Power: world.Burst(at, PixelUi.Mint, 16, 4.5f); break;
                case Cue.Break: world.Burst(at + Vector3.up * 0.4f, PixelUi.Hex("C98F54"), 18, 6f, 0.22f); world.Shake(0.2f); Buzz(0.4f); freeze = 0.03f; break;
                case Cue.Shield: world.Burst(at, PixelUi.Hex("7FC4E8"), 20, 5f); world.Shake(0.4f); Buzz(0.5f); freeze = 0.05f; break;
                case Cue.Cell: world.Burst(at, PixelUi.Mint, 16, 5f); world.Burst(world.BossPoint, PixelUi.Lemon, 24, 7f, 0.26f); world.HurtBoss(); world.Shake(0.35f); Buzz(0.6f); freeze = 0.05f; break;
                case Cue.Hit: case Cue.Fall: world.Burst(feet + Vector3.up * 0.6f, PixelUi.Red, 16, 5f, 0.2f); world.Shake(0.7f); Buzz(0.9f); freeze = 0.08f; break;
                case Cue.Finish: for (int c = 0; c < 4; c++) world.Burst(feet + new Vector3(3f + c, 3f, 0f), new[] { PixelUi.Red, PixelUi.Mint, PixelUi.Lemon, PixelUi.Orange }[c], 14, 7f, 0.2f); break;
                case Cue.Dead: run.body.vy = 9f; world.Shake(1f); rumble = 1f; break;
                case Cue.District: hud.Banner(Catalog.Districts[run.district], $"{run.Meters:0} m", 2.2f); Sound.Music(Songs[run.district]); break;
            }
        }
        run.cues.Clear();
    }

    void OnDisable()
    {
        InputSystem.onDeviceChange -= Unplugged;
        Gamepad.current?.SetMotorSpeeds(0f, 0f);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
