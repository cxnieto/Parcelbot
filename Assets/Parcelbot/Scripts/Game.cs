using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Game : MonoBehaviour
{
    const float Dt = 1f / 120f;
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
    int trial, stageDistrict = -2, bestBefore;
    float debt, overTime, rumble;
    bool showroom;

    static Profile P => Save.Data;

    void Start()
    {
        Application.targetFrameRate = 120;
        world = gameObject.AddComponent<World>();
        world.Init(Camera.main);
        bot = new GameObject("Bot").AddComponent<BotView>();
        hud = new Hud();
        menu = new Menu(this);
        menu.Home();
    }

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

    public void StartDaily(DailySpec d)
    {
        shift = null;
        again = () => StartDaily(d);
        Dress(d.bot);
        bestBefore = P.dailyKey == Save.Today ? P.dailyBest : 0;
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
        debt = overTime = 0f;
        stageDistrict = -2;
        state = State.Play;
        world.Load(run.course, run.gone, boss);
        hud.Begin(run, shift, bestBefore);
    }

    static Pad Read()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        return new Pad
        {
            jump = (k != null && (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed)) || (m != null && m.leftButton.isPressed) || (g != null && g.buttonSouth.isPressed),
            duck = (k != null && (k.sKey.isPressed || k.downArrowKey.isPressed)) || (m != null && m.rightButton.isPressed) || (g != null && (g.buttonEast.isPressed || g.leftStick.down.isPressed || g.dpad.down.isPressed)),
        };
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool esc = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
        bool east = g != null && g.buttonEast.wasPressedThisFrame;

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
                if (esc) { Pause(true); break; }
                Play(dt);
                break;

            case State.Paused:
                if (esc) Pause(false);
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
        if (g != null && Options.Rumble) g.SetMotorSpeeds(rumble * 0.6f, rumble);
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

    void Play(float dt)
    {
        debt += dt;
        var pad = Read();
        while (debt >= Dt && !run.over)
        {
            debt -= Dt;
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
        bot.Frame(run.body, lost ? 0f : won ? run.BaseSpeed * Mathf.Clamp01(1.1f - overTime) : run.Speed, dt, !lost, run.safe > 0f && !run.On(Power.Rocket) && !ended, run.On(Power.Rocket));
        bot.Shield(ended ? 0 : run.shields);
        world.Frame(run.body.x, run.body.y, run.Speed, dt, won && run.setup.cellsNeeded > 0);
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
        var report = P.Finish(run, shift, trial, Save.Today);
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
        hud.Pause(on, () => Pause(false), () => again(), Leave);
    }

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
                case Cue.Bounce: bot.Kick(1f); world.Burst(at, PixelUi.Orange, 14, 5f); world.Shake(0.25f); break;
                case Cue.Tip: world.Burst(at, PixelUi.Lemon, 4, 2.4f, 0.12f); break;
                case Cue.Parcel: world.Burst(at, PixelUi.Hex("E0AE6E"), 9, 3.4f); break;
                case Cue.Gold: world.Burst(at, PixelUi.Amber, 26, 6f); hud.Banner("GOLD PARCEL", "+25 tips", 1.4f); break;
                case Cue.Power: world.Burst(at, PixelUi.Mint, 16, 4.5f); break;
                case Cue.Break: world.Burst(at + Vector3.up * 0.4f, PixelUi.Hex("C98F54"), 18, 6f, 0.22f); world.Shake(0.2f); break;
                case Cue.Shield: world.Burst(at, PixelUi.Hex("7FC4E8"), 20, 5f); world.Shake(0.4f); rumble = 0.5f; break;
                case Cue.Cell: world.Burst(at, PixelUi.Mint, 16, 5f); world.Burst(world.BossPoint, PixelUi.Lemon, 24, 7f, 0.26f); world.HurtBoss(); world.Shake(0.35f); break;
                case Cue.Hit: case Cue.Fall: world.Burst(feet + Vector3.up * 0.6f, PixelUi.Red, 16, 5f, 0.2f); world.Shake(0.7f); rumble = 0.9f; break;
                case Cue.Finish: for (int c = 0; c < 4; c++) world.Burst(feet + new Vector3(3f + c, 3f, 0f), new[] { PixelUi.Red, PixelUi.Mint, PixelUi.Lemon, PixelUi.Orange }[c], 14, 7f, 0.2f); break;
                case Cue.Dead: run.body.vy = 9f; world.Shake(1f); rumble = 1f; break;
                case Cue.District: hud.Banner(Catalog.Districts[run.district], $"{run.Meters:0} m", 2.2f); Sound.Music(Songs[run.district]); break;
            }
        }
        run.cues.Clear();
    }

    void OnDisable() => Gamepad.current?.SetMotorSpeeds(0f, 0f);

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
