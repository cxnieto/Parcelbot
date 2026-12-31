using System;
using System.Globalization;
using UnityEngine;

public static class Save
{
    const string Key = "Parcelbot.v2";
    static Profile data;

    public static Profile Data => data ??= Read();

    /// A damaged save counts as an empty one instead of stopping the game.
    static Profile Read()
    {
        Profile p = null;
        try { p = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key, "")); }
        catch (ArgumentException) { }
        var fresh = new Profile();
        if (p == null) return fresh;
        void Fit<T>(ref T[] a, T[] b)
        {
            if (a.Length >= b.Length) return;
            Array.Copy(a, b, a.Length);
            a = b;
        }
        Fit(ref p.stars, fresh.stars);
        Fit(ref p.upgrades, fresh.upgrades);
        Fit(ref p.paints, fresh.paints);
        Fit(ref p.paint, fresh.paint);
        Fit(ref p.decals, fresh.decals);
        Fit(ref p.decal, fresh.decal);
        Fit(ref p.bots, fresh.bots);
        Fit(ref p.trials, fresh.trials);
        if (p.bot < 0 || p.bot >= p.bots.Length) p.bot = 0;
        return p;
    }

    public static int Today => DateTime.Now.Year * 10000 + DateTime.Now.Month * 100 + DateTime.Now.Day;

    public static void Write()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(Key);
        data = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        data = null;
        AudioListener.volume = Options.Sfx;
        Options.Pace();
    }
}

public static class Options
{
    public static readonly int[] Heights = { 180, 270, 360, 540 };

    static float F(string k, float d) => PlayerPrefs.GetFloat("Parcelbot." + k, d);
    static int I(string k, int d) => PlayerPrefs.GetInt("Parcelbot." + k, d);

    public static float Music { get => F("Music", 0.6f); set => PlayerPrefs.SetFloat("Parcelbot.Music", value); }
    public static float Sfx { get => F("Sfx", 0.8f); set => PlayerPrefs.SetFloat("Parcelbot.Sfx", value); }
    public static int Pixel { get => Mathf.Clamp(I("Pixel", 1), 0, Heights.Length - 1); set => PlayerPrefs.SetInt("Parcelbot.Pixel", value); }
    public static bool Rumble { get => I("Rumble", 1) == 1; set => PlayerPrefs.SetInt("Parcelbot.Rumble", value ? 1 : 0); }
    /// Follows the screen, or runs at 144 at most.
    public static bool Sync { get => I("Sync", 1) == 1; set { PlayerPrefs.SetInt("Parcelbot.Sync", value ? 1 : 0); Pace(); } }

    public static void Pace()
    {
        QualitySettings.vSyncCount = Sync ? 1 : 0;
        Application.targetFrameRate = 144;
    }

    static bool? full;

    /// The window changes a frame later, so the answer is what was asked for last.
    public static bool Full
    {
        get => full ?? Screen.fullScreen;
        set
        {
            full = value;
            var r = Screen.currentResolution;
            if (value) Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(r.width * 3 / 4, r.height * 3 / 4, FullScreenMode.Windowed);
        }
    }

    public static bool Shake { get => I("Shake", 1) == 1; set => PlayerPrefs.SetInt("Parcelbot.Shake", value ? 1 : 0); }
}
