using System;

namespace SmallSpaces.Core;

/// <summary>How far open a door looks at each point of the time the game gives it, so it starts and stops gently.</summary>
public static class DoorSwing
{
    public static float Open(float ratio)
    {
        var r = Math.Clamp(ratio, 0f, 1f);

        return r * r * (3f - 2f * r);
    }
}

/// <summary>
/// How a piece moves while someone uses it. The game says when that starts and stops, and <see cref="Step"/> moves every
/// part towards it.
/// </summary>
public abstract class PieceMotion
{
    private const float Settled = 0.002f;

    private readonly float _rate;
    private bool _wasStill = true;

    protected PieceMotion(float rate) => _rate = rate;

    public bool IsInUse { get; set; }

    /// <summary>0 at rest, 1 in full use.</summary>
    protected float Amount { get; private set; }

    protected float Time { get; private set; }

    protected virtual bool IsStill => !IsInUse && Amount == 0f;

    /// <summary>Moves on by this many seconds. False when nothing has changed since the last time, so nothing has to be drawn.</summary>
    public bool Step(float seconds)
    {
        if (_wasStill && IsStill) return false;

        var target = IsInUse ? 1f : 0f;

        Time += seconds;
        Amount = Ease(Amount, target, _rate, seconds);

        if (Math.Abs(Amount - target) < Settled) Amount = target;

        Move(seconds);
        _wasStill = IsStill;

        // The last step still counts, so the piece is drawn at rest.
        return true;
    }

    /// <summary>Back to rest at once.</summary>
    public virtual void Reset()
    {
        IsInUse = false;
        Amount = 0f;
        Time = 0f;
        _wasStill = true;
    }

    protected virtual void Move(float seconds)
    {
    }

    protected static float Ease(float from, float to, float rate, float seconds) => from + (to - from) * (1f - MathF.Exp(-rate * seconds));
}

/// <summary>The cushions sink under the person sitting on them, and move a little as they breathe.</summary>
public sealed class ArmchairMotion : PieceMotion
{
    public ArmchairMotion()
        : base(rate: 6f)
    {
    }

    private float Dip => Amount * (1f + 0.05f * MathF.Sin(Time * 1.6f));

    /// <summary>The seat cushion's height, 1 at rest.</summary>
    public float SeatHeight => 1f - 0.13f * Dip;

    /// <summary>The back cushion's thickness, 1 at rest.</summary>
    public float BackThickness => 1f - 0.12f * Dip;
}

/// <summary>The drum speeds up and slows down, the clothes ride up its side and drop, and the lights fill up one by one.</summary>
public sealed class WasherMotion : PieceMotion
{
    public const int LedCount = 5;
    public const int ClothCount = 6;

    private const float FullSpin = 4.4f;
    private const float DrumHeight = 0.455f;

    // Where each piece of clothing lies while the drum stands still, from the middle of the drum.
    private static readonly (float X, float Y, float Z)[] Rest =
    {
        (-0.075f, -0.115f, 0.13f), (0.06f, -0.12f, 0.12f), (-0.005f, -0.055f, 0.1f),
        (0.1f, -0.07f, 0.04f), (-0.095f, -0.07f, 0f), (0.02f, -0.11f, -0.02f),
    };

    private float _spin;
    private float _turn;

    public WasherMotion()
        : base(rate: 4.5f)
    {
    }

    protected override bool IsStill => base.IsStill && _spin == 0f;

    /// <summary>How far the drum has turned, in degrees.</summary>
    public float DrumAngle => Degrees(_turn) % 360f;

    public float DialAngle => Degrees(-1.9f * Amount);

    private float Shaking => _spin / FullSpin;

    /// <summary>How far the whole machine is off its place, in metres.</summary>
    public (float X, float Y) Shake => (MathF.Sin(Time * 43f) * 0.0012f * Shaking, MathF.Abs(MathF.Sin(Time * 37f)) * 0.0011f * Shaking);

    public bool IsLit(int led) => IsInUse && Time * 0.7f % 6f > led;

    /// <summary>Where a piece of clothing is in the model, and how far it has turned, in degrees.</summary>
    public (float X, float Y, float Z, float Angle) Cloth(int index)
    {
        const float bottom = -1.9f, top = 0.75f, radius = 0.118f, climbs = 0.68f;

        var (restX, restY, restZ) = Rest[index];
        var part = (_turn / 5.2f + index * 0.171f) % 1f;
        float x, y;

        if (part < climbs)
        {
            var angle = bottom + (top - bottom) * part / climbs;

            (x, y) = (MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
        }
        else
        {
            var fallen = (part - climbs) / (1f - climbs);

            x = radius * (MathF.Cos(top) + (MathF.Cos(bottom) - MathF.Cos(top)) * fallen);
            y = radius * (MathF.Sin(top) + (MathF.Sin(bottom) - MathF.Sin(top)) * fallen * fallen);
        }

        // At rest the clothes lie still; they join the tumble as the drum speeds up.
        var tumbling = MathF.Min(1f, Shaking * 1.4f);

        // The model file faces the other way along Z.
        return (restX + (x - restX) * tumbling, DrumHeight + restY + (y - restY) * tumbling, -restZ, Degrees(_turn * 0.8f * tumbling) % 360f);
    }

    public override void Reset()
    {
        base.Reset();
        _spin = 0f;
        _turn = 0f;
    }

    protected override void Move(float seconds)
    {
        _spin = Ease(_spin, IsInUse ? FullSpin : 0f, 1.3f, seconds);

        if (!IsInUse && _spin < 0.02f) _spin = 0f;

        _turn += _spin * seconds;
    }

    private static float Degrees(float radians) => radians * (180f / MathF.PI);
}
