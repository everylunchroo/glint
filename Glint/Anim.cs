using System.Diagnostics;

namespace Glint;

static class Anim
{
    static readonly Stopwatch Clock = Stopwatch.StartNew();

    public static double Now => Clock.Elapsed.TotalSeconds;

    // Frame-rate independent ease toward target: closes ~63% of the gap every 1/speed seconds.
    public static float Approach(float value, float target, float dt, float speed)
    {
        float next = target + (value - target) * MathF.Exp(-speed * dt);
        return MathF.Abs(next - target) < 0.003f ? target : next;
    }

    public static float Progress(double start, double now, double length) => (float)Math.Clamp((now - start) / length, 0, 1);
    public static float OutCubic(float t) => 1 - MathF.Pow(1 - t, 3);
    public static float InCubic(float t) => t * t * t;

    public static float OutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * MathF.Pow(t - 1, 3) + c1 * MathF.Pow(t - 1, 2);
    }
}

// Hover/press/hold/click state of one toolbar control.
sealed class Fx
{
    public const double HoldDelay = 0.28, ClickLength = 0.5, GreetLength = 0.55;

    public bool Pressed;
    public float Hover, Press;
    public double PressedAt = double.NegativeInfinity, ClickedAt = double.NegativeInfinity;
    public double HoveredAt = double.NegativeInfinity;
    bool hovered;

    public bool Hovered
    {
        get => hovered;
        set
        {
            if (value && !hovered) HoveredAt = Anim.Now;
            hovered = value;
        }
    }

    // 0..1 through the motion played when the pointer arrives, or -1. It finishes even if the pointer leaves.
    public float Greet(double now) => now - HoveredAt < GreetLength ? (float)((now - HoveredAt) / GreetLength) : -1;

    // Seconds the control has been held past the hold threshold; 0 when it is not held.
    public float Hold(double now) => Pressed && now - PressedAt > HoldDelay ? (float)(now - PressedAt - HoldDelay) : 0;

    // 0..1 through the click animation, or -1 when none is running.
    public float Click(double now) => now - ClickedAt < ClickLength ? (float)((now - ClickedAt) / ClickLength) : -1;

    // Advances the tweens; true while anything is still moving.
    public bool Tick(float dt, double now)
    {
        Hover = Anim.Approach(Hover, Hovered ? 1 : 0, dt, 12);
        Press = Anim.Approach(Press, Pressed ? 1 : 0, dt, 30);
        return Pressed || Hover != (Hovered ? 1 : 0) || Press != 0 || Greet(now) >= 0 || Click(now) >= 0;
    }
}
