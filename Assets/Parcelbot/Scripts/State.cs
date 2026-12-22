using System;
using System.Globalization;
using UnityEngine;

public static class Save
{
    const string Key = "Parcelbot.v2";
    static Profile data;

    public static Profile Data => data ??= JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key, "")) ?? new Profile();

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
    public static bool Shake { get => I("Shake", 1) == 1; set => PlayerPrefs.SetInt("Parcelbot.Shake", value ? 1 : 0); }
}
