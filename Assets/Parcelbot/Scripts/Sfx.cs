using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source;
    static AudioClip jump, land, coin, crash;

    static void Ensure()
    {
        if (source) return;
        var go = new GameObject("Sfx");
        Object.DontDestroyOnLoad(go);
        source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        var rng = new System.Random(4);
        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        jump = Make("jump", 0.18f, (t, k) => Mathf.Sin(t * Mathf.PI * 2f * Mathf.Lerp(330f, 720f, k)) * (1f - k) * 0.22f);
        land = Make("land", 0.1f, (t, k) => (Noise() * 0.5f + Mathf.Sin(t * Mathf.PI * 2f * 90f)) * Mathf.Exp(-k * 9f) * 0.18f);
        coin = Make("coin", 0.32f, (t, k) =>
        {
            float f = k < 0.3f ? 987.8f : 1318.5f;
            return (Mathf.Sin(t * Mathf.PI * 2f * f) > 0f ? 1f : -1f) * Mathf.Exp(-k * 5f) * 0.08f;
        });
        crash = Make("crash", 0.6f, (t, k) =>
        {
            float env = Mathf.Exp(-k * 5f);
            return (Noise() * 0.5f + Mathf.Sin(t * Mathf.PI * 2f * Mathf.Lerp(220f, 60f, k)) * 0.6f) * env * 0.45f;
        });
    }

    static AudioClip Make(string name, float seconds, System.Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float pitchJitter = 0f)
    {
        Ensure();
        source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        source.PlayOneShot(clip);
    }

    public static void Jump() { Ensure(); Play(jump, 0.05f); }
    public static void Land() { Ensure(); Play(land, 0.1f); }
    public static void Coin() { Ensure(); Play(coin); }
    public static void Crash() { Ensure(); Play(crash); }
}
