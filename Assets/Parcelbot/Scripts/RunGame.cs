using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RunGame : MonoBehaviour
{
    enum State { Title, Running, Crashed }
    const string BestKey = "Parcelbot.Best";
    const float GroundY = -2.95f, BotX = -5f, MetersPerUnit = 0.5f;

    readonly List<Obstacle> obstacles = new();
    readonly List<Parallax> layers = new();
    Transform world;
    Bot bot;
    Camera cam;
    State state;
    float time, speed, meters, nextSpawn, deadTime, shake;
    int parcels, best;
    Vector3 camHome;

    Font font;
    Text scoreText, parcelText, hintText, resultText;
    RawImage logo;
    GameObject resultPanel;

    void Start()
    {
        cam = Camera.main;
        camHome = cam.transform.position;
        best = PlayerPrefs.GetInt(BestKey, 0);
        font = Resources.Load<Font>("Fonts/Fredoka-SemiBold");
        world = new GameObject("World").transform;

        float h = cam.orthographicSize * 2f, w = h * 16f / 9f;
        var sky = Art.Place("Sky", world, Art.Get("sky", 1080f / h), Vector3.zero, -20);
        sky.transform.localScale = Vector3.one * Mathf.Max(1f, cam.aspect / (16f / 9f));
        float bottom = -cam.orthographicSize;
        layers.Add(Parallax.Create("far", world, GroundY - 0.6f, w, -16, 0.08f));
        layers.Add(Parallax.Create("near", world, GroundY - 0.9f, w, -14, 0.22f));
        layers.Add(Parallax.Create("roof", world, bottom, w, 2, 1f));

        bot = Bot.Create(world);
        BuildUi();
        ToTitle();
    }

    void BuildUi()
    {
        var canvas = new GameObject("Ui", typeof(Canvas), typeof(CanvasScaler));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var root = (RectTransform)canvas.transform;

        logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        logo.rectTransform.SetParent(root, false);
        logo.rectTransform.anchoredPosition = new Vector2(0f, 250f);
        logo.rectTransform.sizeDelta = new Vector2(1000f, 273f);
        logo.texture = Resources.Load<Texture2D>("Art/logo");
        logo.raycastTarget = false;

        scoreText = Label(root, new Vector2(1f, 1f), new Vector2(-60f, -50f), 72, TextAnchor.UpperRight);
        parcelText = Label(root, new Vector2(0f, 1f), new Vector2(60f, -50f), 56, TextAnchor.UpperLeft);
        hintText = Label(root, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), 42, TextAnchor.MiddleCenter);

        resultPanel = new GameObject("Result", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)resultPanel.transform;
        rect.SetParent(root, false);
        rect.sizeDelta = new Vector2(700f, 400f);
        var image = resultPanel.GetComponent<Image>();
        image.sprite = Art.Get("button", 100f);
        image.type = Image.Type.Sliced;
        image.color = new Color(0.08f, 0.09f, 0.18f, 0.92f);
        resultText = Label(rect, new Vector2(0.5f, 0.5f), Vector2.zero, 50, TextAnchor.MiddleCenter);
    }

    Text Label(RectTransform parent, Vector2 anchor, Vector2 position, int size, TextAnchor align)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(1400f, size * 5f);
        var text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = align;
        text.color = new Color(1f, 0.96f, 0.9f);
        text.raycastTarget = false;
        var shadow = go.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.05f, 0.04f, 0.12f, 0.85f);
        shadow.effectDistance = new Vector2(0f, -5f);
        return text;
    }

    void ToTitle()
    {
        state = State.Title;
        foreach (Obstacle o in obstacles) Destroy(o.gameObject);
        obstacles.Clear();
        bot.ResetAt(new Vector3(BotX, GroundY, 0f));
        logo.enabled = true;
        resultPanel.SetActive(false);
        scoreText.text = "";
        parcelText.text = "";
        hintText.text = (best > 0 ? $"Best {best}\n" : "") + "Space / W / click: jump    S / Down: duck";
    }

    void StartRun()
    {
        state = State.Running;
        time = meters = 0f;
        parcels = 0;
        speed = Pace.Speed(0f);
        nextSpawn = 6f;
        logo.enabled = false;
        hintText.text = "";
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        bool jumpPressed = (k != null && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame))
            || (m != null && m.leftButton.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
        bool jumpHeld = (k != null && (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed))
            || (m != null && m.leftButton.isPressed) || (g != null && g.buttonSouth.isPressed);
        bool duckHeld = (k != null && (k.sKey.isPressed || k.downArrowKey.isPressed))
            || (m != null && m.rightButton.isPressed) || (g != null && (g.buttonEast.isPressed || g.leftStick.down.isPressed));

        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            if (state == State.Title) Quit();
            else ToTitle();
            return;
        }

        switch (state)
        {
            case State.Title:
                Scroll(3f * dt);
                bot.Tick(dt, GroundY, 3f, false, false, false);
                hintText.color = new Color(1f, 0.96f, 0.9f, 0.6f + Mathf.Sin(Time.time * 3f) * 0.4f);
                if (jumpPressed) StartRun();
                break;

            case State.Running:
                time += dt;
                speed = Pace.Speed(time);
                float d = speed * dt;
                meters += d * MetersPerUnit;
                bot.Tick(dt, GroundY, speed, jumpPressed, jumpHeld, duckHeld);
                Scroll(d);
                Advance(d);
                scoreText.text = $"{Pace.Score(meters, parcels)}";
                parcelText.text = parcels > 0 ? $"Parcels  {parcels}" : "";
                break;

            case State.Crashed:
                deadTime += dt;
                bot.Tick(dt, GroundY, 0f, false, false, false);
                if (deadTime > 0.8f && !resultPanel.activeSelf) ShowResult();
                if (deadTime > 1.1f && jumpPressed) { ToTitle(); StartRun(); }
                break;
        }

        shake = Mathf.MoveTowards(shake, 0f, dt * 2f);
        cam.transform.position = camHome + (Vector3)(Random.insideUnitCircle * shake * 0.3f);
    }

    void Scroll(float d)
    {
        foreach (Parallax layer in layers) layer.Scroll(d);
    }

    void Advance(float d)
    {
        nextSpawn -= d;
        if (nextSpawn <= 0f) Spawn();

        Rect me = bot.Hitbox;
        float left = -cam.orthographicSize * cam.aspect - 3f;
        for (int i = obstacles.Count - 1; i >= 0; i--)
        {
            Obstacle o = obstacles[i];
            o.transform.position += Vector3.left * d;

            if (o.WorldBox.Overlaps(me))
            {
                if (o.Type == Obstacle.Kind.Parcel)
                {
                    parcels++;
                    Sfx.Coin();
                    Destroy(o.gameObject);
                    obstacles.RemoveAt(i);
                    continue;
                }
                Crash();
                return;
            }

            if (o.transform.position.x < left)
            {
                Destroy(o.gameObject);
                obstacles.RemoveAt(i);
            }
        }
    }

    void Spawn()
    {
        float x = cam.orthographicSize * cam.aspect + 2f;
        float roll = Random.value;
        Obstacle.Kind kind = roll < 0.3f ? Obstacle.Kind.AirCon
            : roll < 0.5f ? Obstacle.Kind.Chimney
            : roll < 0.7f ? Obstacle.Kind.Vent
            : time > 8f ? Obstacle.Kind.Drone : Obstacle.Kind.Vent;
        obstacles.Add(Obstacle.Create(world, kind, x, GroundY));

        if (kind == Obstacle.Kind.Vent && Random.value < 0.4f)
            obstacles.Add(Obstacle.Create(world, Obstacle.Kind.Vent, x + 0.9f, GroundY));

        if (Random.value < 0.35f)
        {
            bool high = kind != Obstacle.Kind.Drone;
            obstacles.Add(Obstacle.Create(world, Obstacle.Kind.Parcel, x + (high ? 0f : 3f), GroundY, high ? 3.1f : 0.6f));
        }

        nextSpawn = Pace.MinGap(speed) + Random.value * Pace.GapRandom;
    }

    void Crash()
    {
        state = State.Crashed;
        deadTime = 0f;
        shake = 1f;
        bot.Die();
    }

    void ShowResult()
    {
        int score = Pace.Score(meters, parcels);
        bool record = score > best;
        if (record)
        {
            best = score;
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.Save();
        }

        resultPanel.SetActive(true);
        resultText.text = $"{Mathf.FloorToInt(meters)} m   ·   {parcels} parcels\nScore  {score}\nBest  {best}{(record ? "  <color=#FFB040>new!</color>" : "")}\n<size=32>Jump to run again · Esc for title</size>";
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
