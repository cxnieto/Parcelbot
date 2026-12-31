using System;
using UnityEngine;

public class Sound : MonoBehaviour
{
    const int Rate = 44100;
    static Sound instance;
    readonly AudioSource[] voices = new AudioSource[8];
    AudioSource music, last;
    int voice;
    bool low;
    AudioClip[] clips;
    string playing;

    enum Fx { Click, Hover, Jump, AirJump, Land, Slide, Bounce, Coin, Parcel, Gold, Power, Cell, Break, Hit, Dead, Win, Grab }

    static Sound I
    {
        get
        {
            if (instance) return instance;
            instance = new GameObject("Sound").AddComponent<Sound>();
            DontDestroyOnLoad(instance.gameObject);
            instance.Init();
            return instance;
        }
    }

    void Init()
    {
        for (int i = 0; i < voices.Length; i++) voices[i] = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        last = gameObject.AddComponent<AudioSource>();
        music.loop = last.loop = true;
        music.ignoreListenerVolume = last.ignoreListenerVolume = true;
        var r = new System.Random(4);
        float N() => (float)r.NextDouble() * 2f - 1f;
        float Sq(float t, float f) => t * f % 1f < 0.5f ? 1f : -1f;
        float Sin(float t, float f) => Mathf.Sin(t * f * 6.2831853f);
        Func<float, float, float> Notes(float step, params float[] f) => (t, k) =>
        {
            int i = Mathf.Min(f.Length - 1, (int)(t / step));
            return Sq(t, f[i]) * 0.12f * Mathf.Exp(-(t - i * step) * 9f);
        };
        clips = new AudioClip[17];
        void Set(Fx f, float len, Func<float, float, float> fn) => clips[(int)f] = Make(f.ToString(), len, fn);
        Set(Fx.Click, 0.06f, (t, k) => Sq(t, 700f) * (1f - k) * 0.15f);
        Set(Fx.Hover, 0.03f, (t, k) => Sq(t, 1100f) * (1f - k) * 0.06f);
        Set(Fx.Jump, 0.18f, (t, k) => Sin(t, Mathf.Lerp(330f, 720f, k)) * (1f - k) * 0.25f);
        Set(Fx.AirJump, 0.2f, (t, k) => Sin(t, Mathf.Lerp(520f, 1050f, k)) * (1f - k) * 0.25f);
        Set(Fx.Land, 0.1f, (t, k) => (N() * 0.5f + Sin(t, 90f)) * Mathf.Exp(-k * 9f) * 0.2f);
        float lp = 0f;
        Set(Fx.Slide, 0.4f, (t, k) => (lp += (N() - lp) * 0.25f) * Mathf.Sin(k * Mathf.PI) * 0.5f);
        Set(Fx.Bounce, 0.3f, (t, k) => Sin(t, Mathf.Lerp(200f, 900f, k * k)) * (1f - k) * 0.35f);
        Set(Fx.Coin, 0.16f, Notes(0.05f, 1319f, 1760f));
        Set(Fx.Parcel, 0.3f, Notes(0.07f, 784f, 1175f));
        Set(Fx.Gold, 0.7f, Notes(0.08f, 784f, 988f, 1175f, 1568f, 1976f));
        Set(Fx.Power, 0.5f, Notes(0.06f, 523f, 659f, 784f, 1047f));
        Set(Fx.Cell, 0.4f, (t, k) => (Sq(t, 220f + 900f * k) + N() * 0.6f) * (1f - k) * 0.16f);
        Set(Fx.Break, 0.3f, (t, k) => N() * Mathf.Exp(-k * 7f) * (t * 90f % 1f < 0.6f ? 0.4f : 0.1f));
        Set(Fx.Hit, 0.35f, (t, k) => (N() * 0.5f + Sin(t, Mathf.Lerp(260f, 80f, k))) * Mathf.Exp(-k * 5f) * 0.4f);
        Set(Fx.Dead, 0.8f, (t, k) => (N() * 0.3f + Sq(t, Mathf.Lerp(300f, 50f, k)) * 0.5f) * Mathf.Exp(-k * 4f) * 0.4f);
        Set(Fx.Win, 1.1f, Notes(0.11f, 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f));
        Set(Fx.Grab, 0.25f, (t, k) => Sin(t, 1500f + Sin(t, 40f) * 200f) * (1f - k) * 0.14f);
    }

    /// One song goes out while the next comes in, and the music steps back while the game is paused.
    void Update()
    {
        float d = Time.unscaledDeltaTime;
        music.volume = Mathf.MoveTowards(music.volume, Options.Music * (low ? 0.4f : 1f), d * 0.9f);
        if (!last.isPlaying) return;
        last.volume = Mathf.MoveTowards(last.volume, 0f, d * 0.8f);
        if (last.volume <= 0f) last.Stop();
    }

    public static void Quiet(bool on) => I.low = on;

    static AudioClip Make(string name, float seconds, Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n) * Mathf.Min(1f, (n - i) / 200f);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(Fx f, float pitch = 1f)
    {
        var s = I;
        var v = s.voices[s.voice = (s.voice + 1) % s.voices.Length];
        v.pitch = f is Fx.Jump or Fx.Land or Fx.Slide or Fx.Break or Fx.Hit ? UnityEngine.Random.Range(0.94f, 1.06f) : pitch;
        v.PlayOneShot(s.clips[(int)f]);
    }

    public static void Click() => Play(Fx.Click);
    public static void Hover() => Play(Fx.Hover);
    public static void Win() => Play(Fx.Win);

    public static void For(Cue c, int streak)
    {
        switch (c)
        {
            case Cue.Jump: Play(Fx.Jump); break;
            case Cue.AirJump: Play(Fx.AirJump); break;
            case Cue.Land: Play(Fx.Land); break;
            case Cue.Slide: Play(Fx.Slide); break;
            case Cue.Bounce: Play(Fx.Bounce); break;
            case Cue.Grab: Play(Fx.Grab); break;
            case Cue.Tip: Play(Fx.Coin, 1f + Mathf.Min(streak, 24) * 0.02f); break;
            case Cue.Parcel: Play(Fx.Parcel, 1f + Mathf.Min(streak, 24) * 0.02f); break;
            case Cue.Gold: Play(Fx.Gold); break;
            case Cue.Power: Play(Fx.Power); break;
            case Cue.Cell: Play(Fx.Cell); break;
            case Cue.Break: case Cue.Shield: Play(Fx.Break); break;
            case Cue.Hit: case Cue.Fall: Play(Fx.Hit); break;
            case Cue.Dead: Play(Fx.Dead); break;
            case Cue.Finish: Play(Fx.Win); break;
        }
    }

    public static void Music(string name)
    {
        var s = I;
        if (s.playing == name) return;
        if (s.playing != null) (s.music, s.last) = (s.last, s.music);
        s.playing = name;
        s.music.volume = 0f;
        s.music.clip = Resources.Load<AudioClip>("Music/" + name);
        if (s.music.clip) s.music.Play();
    }

    public static void Refresh() => AudioListener.volume = Options.Sfx;
}
