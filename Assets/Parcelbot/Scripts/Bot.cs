using UnityEngine;

public class Bot : MonoBehaviour
{
    public const float Scale = 1.3f;

    public float jumpVelocity = Pace.JumpVelocity, gravity = Pace.Gravity, releaseGravityScale = 2.2f, duckFallGravityScale = 3.5f;

    static readonly Vector2 StandSize = new Vector2(0.72f, 1.2f) * Scale, DuckSize = new Vector2(0.9f, 0.85f) * Scale;

    public bool Grounded { get; private set; } = true;
    public bool Ducking { get; private set; }
    public bool Alive { get; private set; } = true;

    SpriteRenderer body;
    Transform wheel;
    Sprite stand, duck;
    float velocity, bob;

    public static Bot Create(Transform parent)
    {
        var go = new GameObject("Parcelbot");
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * Scale;
        var bot = go.AddComponent<Bot>();
        bot.stand = Art.Get("bot", 160f, 0f);
        bot.duck = Art.Get("bot_duck", 160f, 0f);
        bot.wheel = Art.Place("Wheel", go.transform, Art.Get("wheel", 256f), new Vector3(0f, 0.25f, 0f), 11).transform;
        bot.body = Art.Place("Body", go.transform, bot.stand, new Vector3(0f, 0.13f, 0f), 10);
        var shadow = Art.Place("Shadow", go.transform, Art.Get("soft", 128f), new Vector3(0f, 0.02f, 0f), 9);
        shadow.color = new Color(0f, 0f, 0f, 0.45f);
        shadow.transform.localScale = new Vector3(1.4f, 0.25f, 1f);
        return bot;
    }

    public Rect Hitbox
    {
        get
        {
            Vector2 size = Ducking ? DuckSize : StandSize;
            Vector2 p = transform.position;
            return new Rect(p.x - size.x * 0.5f, p.y + 0.08f, size.x, size.y);
        }
    }

    public void Tick(float dt, float groundY, float speed, bool jumpPressed, bool jumpHeld, bool duckHeld)
    {
        if (!Alive)
        {
            velocity -= gravity * dt;
            transform.position += Vector3.up * (velocity * dt);
            transform.Rotate(0f, 0f, 260f * dt);
            return;
        }

        if (jumpPressed && Grounded)
        {
            velocity = jumpVelocity;
            Grounded = false;
            Sfx.Jump();
        }

        float g = gravity;
        if (!Grounded && velocity > 0f && !jumpHeld) g *= releaseGravityScale;
        if (!Grounded && duckHeld) g *= duckFallGravityScale;

        if (!Grounded)
        {
            velocity -= g * dt;
            Vector3 p = transform.position + Vector3.up * (velocity * dt);
            if (p.y <= groundY)
            {
                p.y = groundY;
                velocity = 0f;
                Grounded = true;
                Sfx.Land();
            }
            transform.position = p;
        }

        bool wasDucking = Ducking;
        Ducking = duckHeld && Grounded;
        if (Ducking != wasDucking) body.sprite = Ducking ? duck : stand;

        wheel.Rotate(0f, 0f, -speed / 0.25f * Mathf.Rad2Deg * dt);
        bob += dt * speed * 1.6f;
        body.transform.localPosition = new Vector3(0f, 0.13f + (Grounded ? Mathf.Abs(Mathf.Sin(bob)) * 0.04f : 0f), 0f);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, Grounded ? -3f : Mathf.Clamp(velocity * 1.5f, -12f, 12f));
    }

    public void Die()
    {
        Alive = false;
        velocity = 7f;
        Sfx.Crash();
    }

    public void ResetAt(Vector3 position)
    {
        Alive = true;
        Grounded = true;
        Ducking = false;
        velocity = 0f;
        body.sprite = stand;
        transform.position = position;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one * Scale;
    }
}
