using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Hud
{
    static readonly string[] PowerIcons = { "magnet", "shield", "rocket", "double", "slow" };

    readonly PixelUi ui;
    readonly RectTransform root, play, over, pause;
    readonly List<Image> pips = new(), cells = new(), stars = new();
    readonly List<(RectTransform row, Image fill)> bars = new();
    Text score, parcels, streak, order, banner, sub, clock;
    Image progress, orderBox;
    RectTransform walker;
    Run run;
    Shift shift;
    int best, goal, starsWon;
    float bannerTime, starTime;
    readonly Queue<Trophy> toasts = new();
    RectTransform toast;
    float toastTime;

    public Hud()
    {
        ui = new PixelUi("Hud", 5);
        root = ui.Root;
        play = ui.Group(root, "Play");
        over = ui.Group(root, "Over");
        pause = ui.Group(root, "Pause");
        Hide();
    }

    public void Hide()
    {
        play.gameObject.SetActive(false);
        over.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
    }

    public void Begin(Run r, Shift s, int record)
    {
        run = r;
        shift = s;
        best = record;
        PixelUi.Clear(play);
        pips.Clear();
        cells.Clear();
        bars.Clear();
        over.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
        play.gameObject.SetActive(true);
        progress = null;
        walker = null;
        order = clock = null;
        orderBox = null;

        bool stream = r.setup.stream != null;
        float x = 50f;
        if (!stream && r.setup.mode == Mode.Shift)
        {
            for (int i = 0; i < Mathf.Max(3, r.batteries); i++) pips.Add(ui.Icon(play, "pip_on", PixelUi.TL, new Vector2(x + i * 60f, -40f)));
            x += pips.Count * 60f + 40f;
        }
        else if (r.batteries > 1)
        {
            for (int i = 0; i < r.batteries; i++) pips.Add(ui.Icon(play, "pip_on", PixelUi.TL, new Vector2(x + i * 60f, -40f)));
            x += pips.Count * 60f + 40f;
        }
        ui.Icon(play, "icon_parcel", PixelUi.TL, new Vector2(x, -26f));
        parcels = ui.Label(play, "0", PixelUi.Mid, PixelUi.TL, x + 104f, -34f, PixelUi.Cream, outline: true);
        goal = s != null && !s.Boss ? Shifts.ParcelGoal(r.course) : 0;

        if (s != null && s.Boss)
        {
            ui.Tape(play, Catalog.Bosses[s.district], PixelUi.TC, 0f, -30f);
            for (int i = 0; i < Shifts.CellsNeeded; i++) cells.Add(ui.Icon(play, "icon_cell", PixelUi.TC, new Vector2((i - 2) * 84f, -136f), 3));
        }
        else if (!stream)
        {
            ui.Box(play, "dark", PixelUi.TC, 0f, -48f, 640f, 48f);
            progress = ui.Icon(play, "white", PixelUi.TC, Vector2.zero, 1);
            progress.color = PixelUi.Orange;
            progress.rectTransform.pivot = new Vector2(0f, 1f);
            progress.rectTransform.anchoredPosition = new Vector2(-308f, -60f);
            progress.rectTransform.sizeDelta = new Vector2(0f, 20f);
            int b = r.setup.mode == Mode.Daily ? 0 : Save.Data.bot;
            walker = ui.Icon(play, "icon_" + Menu.BotIds[b], PixelUi.TC, new Vector2(0f, -14f), 2).rectTransform;
        }

        if (r.setup.mode == Mode.Trial) clock = ui.Label(play, "", PixelUi.Big, PixelUi.TR, -60f, -24f, PixelUi.Cream, TextAnchor.UpperRight, 600f, true);
        score = stream ? ui.Label(play, "", PixelUi.Mid, PixelUi.TR, -60f, -30f, PixelUi.Cream, TextAnchor.UpperRight, 900f, true) : null;
        if (s != null && !s.Boss)
        {
            orderBox = ui.Box(play, "label", PixelUi.BR, -40f, 40f, 620f, 148f);
            ui.Label(orderBox.transform, s.OrderText, PixelUi.Small, PixelUi.TL, 32f, -10f, PixelUi.Ink);
            order = ui.Label(orderBox.transform, "", PixelUi.Small, PixelUi.TL, 32f, -68f, PixelUi.Red);
        }

        for (int i = 0; i < 5; i++)
        {
            var row = ui.Group(play, "Power" + i);
            row.anchorMin = row.anchorMax = row.pivot = PixelUi.TL;
            row.sizeDelta = new Vector2(400f, 88f);
            ui.Icon(row, "icon_" + PowerIcons[i], PixelUi.TL, Vector2.zero, 3);
            ui.Box(row, "dark", PixelUi.TL, 84f, -14f, 240f, 40f);
            var fill = ui.Icon(row, "white", PixelUi.TL, new Vector2(94f, -24f), 1);
            fill.color = PixelUi.Mint;
            bars.Add((row, fill));
        }
        streak = ui.Label(play, "", PixelUi.Big, PixelUi.TL, 60f, -430f, PixelUi.Lemon, outline: true);
        banner = ui.Label(play, "", PixelUi.Huge, PixelUi.TC, 0f, -210f, PixelUi.Lemon, TextAnchor.UpperCenter, 1600f, true);
        sub = ui.Label(play, "", PixelUi.Small, PixelUi.TC, 0f, -360f, PixelUi.Cream, TextAnchor.UpperCenter, 1600f, true);
        Banner("", "");
    }

    public void Banner(string title, string small, float time = 2f)
    {
        banner.text = title;
        sub.text = small;
        bannerTime = time;
    }

    public void Frame(float dt)
    {
        Toast(dt);
        if (starTime > 0f && over.gameObject.activeSelf) Stamp(dt);
        if (!play.gameObject.activeSelf || run == null) return;
        for (int i = 0; i < pips.Count; i++) pips[i].sprite = PixelUi.Sprite(i < run.batteries ? "pip_on" : "pip_off");
        for (int i = 0; i < cells.Count; i++) cells[i].color = i < run.cells ? Color.white : new Color(1f, 1f, 1f, 0.25f);
        parcels.text = goal > 0 ? $"{run.parcels}/{goal}" : run.parcels.ToString();
        parcels.color = goal > 0 && run.parcels >= goal ? PixelUi.Mint : PixelUi.Cream;
        if (score) score.text = $"<color=#B9C4CF>HI {Mathf.Max(best, run.Score):00000}</color>  {run.Score:00000}";
        if (clock) clock.text = Clock(run.time);
        if (progress)
        {
            progress.rectTransform.sizeDelta = new Vector2(616f * run.Progress, 20f);
            walker.anchoredPosition = new Vector2(-308f + 616f * run.Progress, -14f);
        }
        if (order)
        {
            bool done = run.OrderDone(shift);
            bool counts = shift.order > Order.NoAirJump;
            order.text = counts ? $"{Mathf.Min(run.OrderCount(shift.order), shift.amount)} / {shift.amount}" : done ? "So far so good" : "Missed";
            order.color = done ? PixelUi.Hex("1F7A7A") : PixelUi.Red;
        }
        int row = 0;
        for (int i = 0; i < 5; i++)
        {
            float full = i == 1 ? 3f : run.setup.powerTime[i], now = i == 1 ? run.shields : run.power[i];
            bool on = now > 0f;
            bars[i].row.gameObject.SetActive(on);
            if (!on) continue;
            bars[i].row.anchoredPosition = new Vector2(50f, -140f - row++ * 84f);
            bars[i].fill.rectTransform.sizeDelta = new Vector2(220f * Mathf.Clamp01(now / full), 20f);
        }
        streak.text = run.streak >= 5 ? $"x{run.streak}" : "";
        bannerTime -= dt;
        if (bannerTime <= 0f && banner.text.Length > 0) Banner("", "");
    }

    public static string Clock(float t) => t <= 0f ? "--:--.-" : $"{(int)(t / 60f):00}:{t % 60f:00.0}";

    public void Pause(bool on, System.Action resume, System.Action retry, System.Action options, System.Action quit)
    {
        PixelUi.Clear(pause);
        play.gameObject.SetActive(true);
        pause.gameObject.SetActive(on);
        if (!on) return;
        ui.Shade(pause, 0.6f);
        var page = ui.Group(pause, "Page");
        var card = ui.Box(page, "kraft", PixelUi.C, 0f, 0f, 640f, 680f).transform;
        ui.Tape(card, "ON A BREAK", PixelUi.TC, 0f, 40f);
        var first = ui.Button(card, "RESUME", PixelUi.TC, 0f, -110f, 500f, 104f, () => resume());
        ui.Button(card, "RETRY", PixelUi.TC, 0f, -240f, 500f, 104f, () => retry());
        ui.Button(card, "OPTIONS", PixelUi.TC, 0f, -370f, 500f, 104f, () => options());
        ui.Button(card, "CLOCK OUT", PixelUi.TC, 0f, -500f, 500f, 104f, () => quit());
        EventSystem.current.SetSelectedGameObject(first.gameObject);
        PixelUi.Enter(page);
    }

    public void Results(Run r, Shift s, RunReport o, int trial, System.Action next, System.Action retry, System.Action quit)
    {
        play.gameObject.SetActive(false);
        PixelUi.Clear(over);
        stars.Clear();
        over.gameObject.SetActive(true);
        ui.Shade(over, 0.45f);
        var page = ui.Group(over, "Page");
        bool graded = r.setup.mode is Mode.Shift or Mode.Trial;
        var card = ui.Box(page, "kraft", PixelUi.C, 0f, 0f, 920f, 920f).transform;
        string title = r.setup.mode switch
        {
            Mode.Shift => r.finished ? s.Id == 29 ? "NIGHT SHIFT OVER" : s.Boss ? "SHOOK IT OFF" : "DELIVERED" : s.Boss && r.over && r.batteries > 0 ? "IT GOT AWAY" : "DAMAGED",
            Mode.Trial => "TIME TRIAL",
            Mode.Daily => "DAILY ROUTE",
            _ => "END OF SHIFT",
        };
        ui.Tape(card, title, PixelUi.TC, 0f, 40f, r.finished);
        var label = ui.Box(card, "label", PixelUi.TC, 0f, -76f, 800f, 640f).transform;
        float y = -40f;
        if (graded)
        {
            for (int i = 0; i < 3; i++) stars.Add(ui.Icon(label, "star_off", PixelUi.TC, new Vector2((i - 1) * 200f, -30f), 9));
            starsWon = o.stars;
            starTime = 0.01f;
            y = -210f;
        }
        else
        {
            ui.Label(label, r.Score.ToString("00000"), PixelUi.Huge, PixelUi.TC, 0f, -20f, PixelUi.Ink, TextAnchor.UpperCenter, 700f);
            ui.Label(label, o.record ? "New record!" : $"Best {(r.setup.mode == Mode.Daily ? Save.Data.dailyBest : Save.Data.best):00000}", PixelUi.Small, PixelUi.TC, 0f, -160f, o.record ? PixelUi.Red : PixelUi.Brown, TextAnchor.UpperCenter, 700f);
            y = -240f;
        }
        void Row(string a, string b)
        {
            ui.Label(label, a, PixelUi.Mid, PixelUi.TL, 50f, y, PixelUi.Brown);
            ui.Label(label, b, PixelUi.Mid, PixelUi.TR, -50f, y, PixelUi.Ink, TextAnchor.UpperRight, 400f);
            y -= 78f;
        }
        if (r.setup.mode == Mode.Trial) Row("Time", Clock(r.time)); else Row("Distance", $"{r.Meters:0} m");
        if (r.setup.mode == Mode.Trial) Row("Best", Clock(Save.Data.trials[trial])); else Row("Parcels", goal > 0 ? $"{r.parcels} / {goal}" : r.parcels.ToString());
        Row("Best streak", $"x{r.bestStreak}");
        Row("Tips", $"+{o.payout}");
        if (s != null && r.finished && !s.Boss) ui.Label(label, (r.OrderDone(s) ? "Order done: " : "Order missed: ") + s.OrderText, PixelUi.Small, PixelUi.TC, 0f, -550f, r.OrderDone(s) ? PixelUi.Hex("1F7A7A") : PixelUi.Red, TextAnchor.UpperCenter, 760f);

        bool more = next != null;
        float w = more ? 250f : 385f;
        var a1 = ui.Button(card, "RETRY", PixelUi.BL, 60f, 60f, w, 104f, () => retry());
        if (more) a1 = ui.Button(card, "NEXT", PixelUi.BC, 0f, 60f, w, 104f, () => next());
        ui.Button(card, "BACK", PixelUi.BR, -60f, 60f, w, 104f, () => quit());
        EventSystem.current.SetSelectedGameObject(a1.gameObject);
        PixelUi.Enter(page, 0.35f);
        foreach (var t in o.trophies) toasts.Enqueue(t);
    }

    void Stamp(float dt)
    {
        starTime += dt;
        for (int i = 0; i < stars.Count; i++)
        {
            float t = starTime - 0.35f - i * 0.35f;
            if (i >= starsWon || t < 0f) continue;
            if (stars[i].sprite != PixelUi.Sprite("star_on")) { stars[i].sprite = PixelUi.Sprite("star_on"); Sound.For(Cue.Parcel, i * 5); }
            stars[i].transform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, Mathf.Clamp01(t * 6f));
        }
    }

    void Toast(float dt)
    {
        toastTime -= dt;
        if (toast)
        {
            toast.anchoredPosition = new Vector2(Mathf.MoveTowards(toast.anchoredPosition.x, toastTime > 0.4f ? 30f : -480f, dt * 2400f), -90f);
            if (toastTime > 0f) return;
            Object.Destroy(toast.gameObject);
            toast = null;
        }
        if (toasts.Count == 0) return;
        var t = toasts.Dequeue();
        toast = ui.Box(root, "label", PixelUi.TL, -480f, -90f, 450f, 330f).rectTransform;
        ui.Icon(toast, "star_on", PixelUi.TL, new Vector2(28f, -24f), 4);
        ui.Label(toast, "TROPHY", PixelUi.Small, PixelUi.TL, 116f, -26f, PixelUi.Brown);
        ui.Lines(toast, t.name, PixelUi.Small, PixelUi.TL, 30f, -104f, 400f, 60f, PixelUi.Red);
        ui.Lines(toast, t.text, PixelUi.Small, PixelUi.TL, 30f, -166f, 400f, 150f, PixelUi.Ink);
        toastTime = 3.2f;
        Sound.For(Cue.Power, 0);
    }
}
