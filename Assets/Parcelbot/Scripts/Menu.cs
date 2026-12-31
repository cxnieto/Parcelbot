using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Menu
{
    public static readonly string[] BotIds = { "bot_pip", "bot_hop", "bot_tug", "bot_whirl", "bot_mag", "bot_dash" };
    static readonly string[] PowerIcons = { "magnet", "shield", "rocket", "double", "slow" };

    readonly Game game;
    readonly PixelUi ui;
    readonly Stack<Action> back = new();
    RectTransform page;
    Text tips;
    Action here, leave;
    int shelfBot;
    float resetTime;
    string focus;

    static Profile P => Save.Data;

    public Menu(Game g)
    {
        game = g;
        ui = new PixelUi("Menu", 4);
    }

    public bool Open => ui.Root.gameObject.activeSelf;
    public void Close() => ui.Root.gameObject.SetActive(false);

    /// The options over a paused run. Closing them calls done.
    public void Settings(Action done)
    {
        back.Clear();
        leave = done;
        ui.Root.gameObject.SetActive(true);
        Go(OptionsCard, false);
    }

    public void Home()
    {
        leave = null;
        back.Clear();
        ui.Root.gameObject.SetActive(true);
        Go(Main, false);
    }

    public void Shifts(int district)
    {
        leave = null;
        back.Clear();
        ui.Root.gameObject.SetActive(true);
        back.Push(Main);
        Go(() => Board(district), false);
    }

    void Go(Action screen, bool push = true)
    {
        if (push && here != null) back.Push(here);
        here = screen;
        focus = null;
        screen();
        PixelUi.Enter(page);
    }

    void Again()
    {
        focus = EventSystem.current.currentSelectedGameObject ? EventSystem.current.currentSelectedGameObject.name : null;
        here();
    }

    public void Back()
    {
        if (back.Count == 0 && leave == null) return;
        Sound.Click();
        if (back.Count > 0) { Go(back.Pop(), false); return; }
        Close();
        leave();
    }

    void Page(string title, bool teal = false, float dim = 0.55f)
    {
        game.Showcase(-1);
        PixelUi.Clear(ui.Root);
        var behind = ui.Group(ui.Root, "Behind");
        page = ui.Group(ui.Root, "Page");
        if (dim > 0f) ui.Shade(behind, dim);
        if (title != null) ui.Tape(page, title, PixelUi.TL, 80f, -50f, teal);
        tips = ui.Tips(page);
        tips.text = P.tips.ToString("N0");
        if (title != null) ui.Button(page, "BACK", PixelUi.BL, 80f, 40f, 260f, 92f, Back);
    }

    void Focus(Button fallback)
    {
        GameObject target = fallback ? fallback.gameObject : null;
        if (focus != null)
            foreach (var b in page.GetComponentsInChildren<Button>())
                if (b.name == focus && b.interactable) { target = b.gameObject; break; }
        EventSystem.current.SetSelectedGameObject(target);
    }

    void Main()
    {
        Page(null, false, 0f);
        game.Attract(-1);
        ui.Icon(page, "logo", PixelUi.TL, new Vector2(88f, -60f));
        ui.Label(page, "Night shift. Fragile city.", PixelUi.Small, PixelUi.TL, 104f, -240f, PixelUi.Hex("F4D8A0"), outline: true);
        var card = ui.Box(page, "label", PixelUi.BR, -80f, 70f, 620f, 340f).transform;
        var title = ui.Label(card, "", PixelUi.Mid, PixelUi.TL, 36f, -16f, PixelUi.Red);
        var text = ui.Lines(card, "", PixelUi.Small, PixelUi.TL, 36f, -100f, 550f, 180f, PixelUi.Ink);
        var foot = ui.Label(card, "", PixelUi.Small, PixelUi.BL, 36f, 18f, PixelUi.Brown);
        ui.Icon(card, "barcode", PixelUi.BR, new Vector2(-36f, 24f));
        var daily = Catalog.Daily(DateTime.Now);
        var rows = new (string name, string text, string foot, Action go)[]
        {
            ("SHIFT", "30 deliveries, five districts, very picky clients.", $"{P.Stars} / 90 stars", () => Go(() => Board(Current()))),
            ("ENDLESS", "One battery, no brakes. The city changes every 500 m.", $"Best {P.best:00000}", () => game.StartEndless()),
            ("DAILY ROUTE", "Same route for everyone, new one every night.", $"Today {(P.dailyKey == Save.Today ? P.dailyBest : 0):00000}", () => Go(DailyCard)),
            ("TIME TRIAL", "Crashes cost time, slides win it back.", "Five courses", () => Go(TrialBoard)),
            ("WORKSHOP", "Robots, paint and better power ups.", "Tips only", () => { shelfBot = P.bot; Go(Workshop); }),
            ("TROPHIES", "Thirty trophies and everything you have done.", $"{P.trophies.Count} / 30", () => Go(TrophyWall)),
            ("OPTIONS", "Sound, pixel size and comfort.", "", () => Go(OptionsCard)),
            ("QUIT", "The city will still be fragile tomorrow.", "", game.Quit),
        };
        string[] icons = { "icon_goldparcel", "icon_rocket", "icon_double", "icon_slow", BotIds[P.bot].Insert(0, "icon_") };
        Button first = null;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            var b = i == 0 ? ui.Tile(page, r.name, icons[0], r.foot, 96f, -322f, 784f, 196f, () => r.go(), true)
                : i < 5 ? ui.Tile(page, r.name, icons[i], r.foot, 96f + (i - 1) % 2 * 396f, -530f - (i - 1) / 2 * 148f, 388f, 140f, () => r.go())
                : ui.Button(page, r.name, PixelUi.TL, 96f + (i - 5) * 264f, -832f, 256f, 92f, () => r.go(), PixelUi.Small);
            b.GetComponent<Press>().onLit = () => { title.text = r.name; text.text = r.text; foot.text = r.foot; };
            first ??= b;
        }
        title.text = rows[0].name;
        text.text = rows[0].text;
        foot.text = rows[0].foot;
        Focus(first);
    }

    static int Current()
    {
        for (int d = 4; d > 0; d--) if (P.DistrictOpen(d)) return d;
        return 0;
    }

    void Board(int d)
    {
        Page("SHIFT BOARD");
        game.Attract(d);
        for (int i = 0; i < 5; i++)
        {
            int k = i;
            var b = ui.Button(page, Catalog.Districts[i], PixelUi.TL, 80f, -190f - i * 144f, 430f, 128f, () => { here = () => Board(k); Again(); }, PixelUi.Small);
            b.interactable = P.DistrictOpen(i);
            if (i == d) b.GetComponent<Image>().color = PixelUi.Amber;
        }
        Button first = null;
        for (int i = 0; i < 6; i++)
        {
            var s = global::Shifts.All[d * 6 + i];
            bool open = P.Unlocked(s.Id);
            var card = ui.Box(page, open ? "label" : "dark", PixelUi.TL, 560f + i % 3 * 430f, -190f - i / 3 * 380f, 400f, 350f);
            card.name = s.Code;
            ui.Label(card.transform, s.Code, PixelUi.Big, PixelUi.TL, 30f, -10f, open ? s.Boss ? PixelUi.Red : PixelUi.Ink : PixelUi.Mauve);
            if (!open) { ui.Icon(card.transform, "lock", PixelUi.C, new Vector2(0f, -40f)); continue; }
            ui.Label(card.transform, s.client, PixelUi.Small, PixelUi.TL, 30f, -140f, PixelUi.Brown);
            for (int k = 0; k < 3; k++) ui.Icon(card.transform, k < P.stars[s.Id] ? "star_on" : "star_off", PixelUi.TL, new Vector2(30f + k * 80f, -230f));
            var b = ui.Hot(card, () => Go(() => Slip(s)));
            if (first == null || P.stars[s.Id] == 0) first = b;
        }
        ui.Label(page, $"{Catalog.Districts[d]}  {P.DistrictStars(d)} / 18", PixelUi.Small, PixelUi.BR, -80f, 50f, PixelUi.Cream, TextAnchor.UpperRight, 700f, true);
        Focus(first);
    }

    void Slip(Shift s)
    {
        Page(null);
        var c = global::Shifts.Build(s);
        var card = ui.Box(page, "kraft", PixelUi.C, 0f, -20f, 1120f, 840f).transform;
        ui.Tape(card, s.Boss ? "BOSS  " + Catalog.Bosses[s.district] : "DELIVERY " + s.Code, PixelUi.TL, 60f, 40f);
        var label = ui.Box(card, "label", PixelUi.TC, 0f, -84f, 1000f, 560f).transform;
        ui.Label(label, s.client, PixelUi.Big, PixelUi.TL, 40f, -16f, PixelUi.Red);
        ui.Icon(label, s.Boss ? "icon_boss" + s.district : "barcode", PixelUi.TR, new Vector2(-40f, -36f));
        ui.Lines(label, $"\"{s.note}\"", PixelUi.Small, PixelUi.TL, 40f, -146f, s.Boss ? 700f : 900f, 130f, PixelUi.Ink);
        string[] goals = s.Boss
            ? new[] { $"Grab {(global::Shifts.CellsNeeded)} cells to break free", "Keep 2 batteries", "Do not get hit" }
            : new[] { "Deliver the parcel", $"Collect {(global::Shifts.ParcelGoal(c))} of {c.Count(Kind.Parcel)} parcels", s.OrderText };
        for (int i = 0; i < 3; i++)
        {
            ui.Icon(label, i < P.stars[s.Id] ? "star_on" : "star_off", PixelUi.TL, new Vector2(40f, -300f - i * 78f));
            ui.Label(label, goals[i], PixelUi.Small, PixelUi.TL, 130f, -306f - i * 78f, PixelUi.Ink);
        }
        var go = ui.Button(card, "GO", PixelUi.BL, 60f, 50f, 480f, 108f, () => game.StartShift(s));
        ui.Button(card, "BACK", PixelUi.BR, -60f, 50f, 480f, 108f, Back);
        Focus(go);
    }

    void DailyCard()
    {
        int day = Save.Today;
        var d = Catalog.Daily(DateTime.Now);
        Page(null);
        game.Attract(d.district);
        var card = ui.Box(page, "kraft", PixelUi.C, 0f, -20f, 1000f, 800f).transform;
        ui.Tape(card, "DAILY ROUTE", PixelUi.TL, 60f, 40f);
        var label = ui.Box(card, "label", PixelUi.TC, 0f, -84f, 880f, 520f).transform;
        ui.Label(label, DateTime.Now.ToString("dddd d MMMM"), PixelUi.Mid, PixelUi.TL, 40f, -20f, PixelUi.Red);
        ui.Icon(label, "icon_" + BotIds[d.bot], PixelUi.TR, new Vector2(-40f, -100f), 5);
        var rows = new[] { "Robot: " + Catalog.Bots[d.bot].name, "Starts at: " + Catalog.Districts[d.district], "Tonight: " + d.Twist, $"Best today: {(P.dailyKey == Save.Today ? P.dailyBest : 0):00000}", P.lastDaily == Save.Today ? "Bonus collected" : "First run pays 100 tips" };
        for (int i = 0; i < rows.Length; i++) ui.Label(label, rows[i], PixelUi.Small, PixelUi.TL, 40f, -120f - i * 74f, i == 4 ? PixelUi.Brown : PixelUi.Ink);
        var go = ui.Button(card, "GO", PixelUi.BL, 60f, 50f, 420f, 108f, () => game.StartDaily(d, day));
        ui.Button(card, "BACK", PixelUi.BR, -60f, 50f, 420f, 108f, Back);
        Focus(go);
    }

    void TrialBoard()
    {
        Page("TIME TRIAL", true);
        Button first = null;
        for (int i = 0; i < 5; i++)
        {
            int k = i;
            bool open = P.DistrictOpen(i);
            var card = ui.Box(page, open ? "label" : "dark", PixelUi.TL, 80f + i % 3 * 590f, -190f - i / 3 * 380f, 560f, 350f);
            card.name = Catalog.Districts[i];
            ui.Label(card.transform, Catalog.Districts[i], PixelUi.Mid, PixelUi.TL, 30f, -14f, open ? PixelUi.Red : PixelUi.Mauve);
            if (!open) { ui.Icon(card.transform, "lock", PixelUi.C, new Vector2(0f, -30f)); continue; }
            float t = P.trials[i];
            ui.Label(card.transform, "Best  " + Hud.Clock(t), PixelUi.Small, PixelUi.TL, 30f, -110f, PixelUi.Ink);
            int medal = t > 0f ? Trials.Medal(i, t) : 0;
            ui.Label(card.transform, medal == 3 ? "All stars" : "Next  " + Hud.Clock(Trials.Limit(i, 2 - medal)), PixelUi.Small, PixelUi.TL, 30f, -170f, PixelUi.Brown);
            for (int s = 0; s < 3; s++) ui.Icon(card.transform, s < medal ? "star_on" : "star_off", PixelUi.TL, new Vector2(30f + s * 80f, -244f));
            var b = ui.Hot(card, () => game.StartTrial(k));
            first ??= b;
        }
        Focus(first);
    }

    void Workshop()
    {
        Page("WORKSHOP", true, 0.2f);
        var spec = Catalog.Bots[shelfBot];
        bool own = P.bots[shelfBot];
        var card = ui.Box(page, "label", PixelUi.TL, 80f, -160f, 620f, 390f).transform;
        ui.Label(card, spec.name, PixelUi.Big, PixelUi.TL, 40f, -10f, PixelUi.Red);
        ui.Lines(card, spec.blurb, PixelUi.Small, PixelUi.TL, 40f, -134f, 550f, 120f, PixelUi.Ink);
        game.Showcase(shelfBot);
        var act = ui.Button(card, own ? P.bot == shelfBot ? "SELECTED" : "SELECT" : $"BUY {spec.price:N0}", PixelUi.BC, 0f, 26f, 540f, 96f, () =>
        {
            if (own) P.bot = shelfBot;
            else if (P.BuyBot(shelfBot)) P.bot = shelfBot;
            Done();
        });
        act.interactable = own ? P.bot != shelfBot : P.tips >= spec.price;
        Button first = null;
        for (int i = 0; i < 6; i++)
        {
            int k = i;
            var slot = ui.Box(page, P.bots[i] ? "label" : "dark", PixelUi.TL, 740f + i * 186f, -170f, 174f, 210f);
            slot.name = "slot" + i;
            ui.Icon(slot.transform, "icon_" + BotIds[i], PixelUi.TC, new Vector2(0f, -10f), 3);
            ui.Label(slot.transform, P.bots[i] ? Catalog.Bots[i].name : Catalog.Bots[i].price.ToString("N0"), PixelUi.Small, PixelUi.BC, 0f, 14f, P.bots[i] ? PixelUi.Ink : PixelUi.Amber, TextAnchor.MiddleCenter, 170f);
            if (i == shelfBot) slot.color = PixelUi.Amber;
            var b = ui.Hot(slot, () => { shelfBot = k; Again(); });
            if (i == shelfBot) first = b;
        }

        ui.Label(page, "PAINT 120", PixelUi.Small, PixelUi.TL, 740f, -396f, PixelUi.Cream, outline: true);
        ui.Label(page, "DECAL 180", PixelUi.Small, PixelUi.TL, 1310f, -396f, PixelUi.Cream, outline: true);
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            bool have = P.OwnsPaint(shelfBot, i);
            var s = ui.Box(page, "dark", PixelUi.TL, 740f + i * 132f, -460f, 120f, 108f);
            s.name = "paint" + i;
            var a = ui.Icon(s.transform, "white", PixelUi.TL, new Vector2(16f, -16f), 1);
            a.rectTransform.sizeDelta = new Vector2(88f, 44f);
            a.color = PixelUi.Hex(spec.primary[i]);
            var c = ui.Icon(s.transform, "white", PixelUi.TL, new Vector2(16f, -60f), 1);
            c.rectTransform.sizeDelta = new Vector2(88f, 22f);
            c.color = PixelUi.Hex(spec.secondary[i]);
            if (!have) ui.Icon(s.transform, "lock", PixelUi.C, Vector2.zero, 3);
            if (P.paint[shelfBot] == i) s.color = PixelUi.Amber;
            ui.Hot(s, () => { if (P.OwnsPaint(shelfBot, k) || (own && P.BuyPaint(shelfBot, k))) P.paint[shelfBot] = k; Done(); });

            bool sticker = P.OwnsDecal(shelfBot, i);
            var t = ui.Box(page, sticker ? "label" : "dark", PixelUi.TL, 1310f + i * 132f, -460f, 120f, 108f);
            t.name = "decal" + i;
            if (i == 2) ui.Icon(t.transform, "star_on", PixelUi.C, new Vector2(0f, 4f), 4);
            else ui.Label(t.transform, new[] { "-", "II", "", "!" }[i], PixelUi.Mid, PixelUi.C, 0f, 4f, sticker ? PixelUi.Red : PixelUi.Amber, TextAnchor.MiddleCenter, 100f);
            if (P.decal[shelfBot] == i) t.color = PixelUi.Amber;
            ui.Hot(t, () => { if (P.OwnsDecal(shelfBot, k) || (own && P.BuyDecal(shelfBot, k))) P.decal[shelfBot] = k; Done(); });
        }

        for (int i = 0; i < 5; i++)
        {
            int k = i, level = P.upgrades[i];
            float y = -596f - i * 82f;
            ui.Icon(page, "icon_" + PowerIcons[i], PixelUi.TL, new Vector2(740f, y), 3);
            ui.Label(page, Catalog.PowerNames[i], PixelUi.Small, PixelUi.TL, 830f, y - 4f, PixelUi.Cream, outline: true);
            for (int p = 0; p < 5; p++) ui.Icon(page, p < level ? "pip_on" : "pip_off", PixelUi.TL, new Vector2(1150f + p * 56f, y));
            bool max = level >= Catalog.MaxLevel;
            var b = ui.Button(page, max ? "MAX" : Catalog.UpgradePrice(level).ToString(), PixelUi.TL, 1470f, y + 6f, 330f, 76f, () => { P.Upgrade(k); Done(); }, PixelUi.Small);
            b.name = "up" + i;
            b.interactable = !max && P.tips >= Catalog.UpgradePrice(level);
        }
        Focus(first);

        void Done()
        {
            global::Trophies.Check(P, null);
            Save.Write();
            Again();
        }
    }

    void TrophyWall()
    {
        global::Trophies.Check(P, null);
        Page($"TROPHIES {P.trophies.Count} / 30");
        for (int i = 0; i < 30; i++)
        {
            var t = global::Trophies.All[i];
            bool have = P.trophies.Contains(t.id);
            var card = ui.Box(page, have ? "label" : "dark", PixelUi.TL, 80f + i % 5 * 262f, -160f - i / 5 * 128f, 252f, 120f).transform;
            ui.Icon(card, have ? "star_on" : "star_off", PixelUi.TL, new Vector2(12f, -12f), 2);
            ui.Lines(card, t.name, 37, PixelUi.TL, 54f, -8f, 194f, 40f, have ? PixelUi.Red : PixelUi.Hex("B9C4CF"));
            ui.Lines(card, t.text, 28, PixelUi.TL, 16f, -52f, 226f, 64f, have ? PixelUi.Ink : PixelUi.Grey);
        }
        var stats = ui.Box(page, "label", PixelUi.TR, -80f, -160f, 420f, 756f).transform;
        ui.Label(stats, "CAREER", PixelUi.Mid, PixelUi.TL, 30f, -12f, PixelUi.Red);
        var rows = new (string, string)[]
        {
            ("Runs", P.runs.ToString("N0")), ("Distance", $"{P.lifeMeters / 1000f:0.0} km"), ("Parcels", P.lifeParcels.ToString("N0")), ("Gold", P.lifeGold.ToString()),
            ("Tips", P.lifeTips.ToString("N0")), ("Jumps", P.lifeJumps.ToString("N0")), ("Bounces", P.lifeBounces.ToString("N0")), ("Crates", P.lifeBroken.ToString("N0")),
            ("Cables", P.lifeCables.ToString("N0")), ("Best streak", "x" + P.bestStreak), ("Bosses", $"{P.bosses} / 5"),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            ui.Label(stats, rows[i].Item1, PixelUi.Small, PixelUi.TL, 30f, -98f - i * 58f, PixelUi.Brown);
            ui.Label(stats, rows[i].Item2, PixelUi.Small, PixelUi.TR, -30f, -98f - i * 58f, PixelUi.Ink, TextAnchor.UpperRight, 220f);
        }
        Focus(page.GetComponentInChildren<Button>());
    }

    void OptionsCard()
    {
        Page(null);
        var card = ui.Box(page, "kraft", PixelUi.C, 0f, -10f, 860f, 960f).transform;
        ui.Tape(card, "OPTIONS", PixelUi.TL, 60f, 40f, true);
        static float Step(float v) => v >= 0.99f ? 0f : Mathf.Min(1f, v + 0.2f);
        bool armed = Time.unscaledTime < resetTime;
        var rows = new List<(string id, string text, Action act)>
        {
            ("music", $"MUSIC  {Options.Music * 100f:0}%", () => { Options.Music = Step(Options.Music); Sound.Refresh(); }),
            ("sfx", $"EFFECTS  {Options.Sfx * 100f:0}%", () => { Options.Sfx = Step(Options.Sfx); Sound.Refresh(); }),
            ("pixel", "PIXELS  " + new[] { "HUGE", "BIG", "MEDIUM", "FINE" }[Options.Pixel], () => { Options.Pixel = (Options.Pixel + 1) % 4; World.Pixelate(); }),
            ("shake", "CAMERA SHAKE  " + (Options.Shake ? "ON" : "OFF"), () => Options.Shake = !Options.Shake),
            ("rumble", "RUMBLE  " + (Options.Rumble ? "ON" : "OFF"), () => Options.Rumble = !Options.Rumble),
            ("screen", "FULL SCREEN  " + (Options.Full ? "ON" : "OFF"), () => Options.Full = !Options.Full),
            ("sync", "VERTICAL SYNC  " + (Options.Sync ? "ON" : "OFF"), () => Options.Sync = !Options.Sync),
        };
        if (leave == null)
            rows.Add(("reset", armed ? "PRESS AGAIN TO ERASE" : "RESET PROGRESS", () => { if (armed) { Save.Reset(); resetTime = 0f; } else resetTime = Time.unscaledTime + 4f; }));
        Button first = null;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var b = ui.Button(card, r.text, PixelUi.TC, 0f, -80f - i * 91f, 740f, 86f, () => { r.act(); PlayerPrefs.Save(); Again(); });
            b.name = r.id;
            first ??= b;
        }
        ui.Button(card, "BACK", PixelUi.BC, 0f, 66f, 740f, 72f, Back, PixelUi.Small);
        ui.Label(card, "A game by Christian Xavier Nieto", 37, PixelUi.BC, 0f, 18f, PixelUi.Brown, TextAnchor.UpperCenter, 800f);
        Focus(first);
    }
}
