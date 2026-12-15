using UnityEngine;

public static class Pace
{
    public const float StartSpeed = 7f, MaxSpeed = 15f, Acceleration = 0.18f;
    public const float MinGapAtStart = 7.5f, MinGapAtMax = 5f, GapRandom = 5f;
    public const int ParcelValue = 25;
    public const float JumpVelocity = 13f, Gravity = 34f, TallestObstacle = 1.42f * 1.3f, WidestObstacle = 1.1f * 1.3f;

    public static float JumpApex => JumpVelocity * JumpVelocity / (2f * Gravity);

    public static float AirTime => 2f * JumpVelocity / Gravity;

    public static float Speed(float seconds) => Mathf.Min(MaxSpeed, StartSpeed + Mathf.Max(0f, seconds) * Acceleration);

    public static float MinGap(float speed) =>
        Mathf.Lerp(MinGapAtStart, MinGapAtMax, Mathf.InverseLerp(StartSpeed, MaxSpeed, speed)) * speed / StartSpeed;

    public static int Score(float meters, int parcels) => Mathf.FloorToInt(Mathf.Max(0f, meters)) + Mathf.Max(0, parcels) * ParcelValue;
}
