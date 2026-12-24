using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

public class PieceMotionTests
{
    private const float Frame = 1f / 60f;

    private static void Run(PieceMotion motion, float seconds)
    {
        for (var t = 0f; t < seconds; t += Frame) motion.Step(Frame);
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(0.5f, 0.5f)]
    [InlineData(1f, 1f)]
    [InlineData(2f, 1f)]
    public void ADoorIsShutAtTheStartAndFullyOpenAtTheEnd(float ratio, float open)
    {
        Assert.Equal(open, DoorSwing.Open(ratio), 4);
    }

    // A piece nobody uses must cost nothing: Step says there is nothing to draw.
    [Fact]
    public void APieceAtRestHasNothingToDraw()
    {
        Assert.False(new ArmchairMotion().Step(Frame));
        Assert.False(new WasherMotion().Step(Frame));
    }

    [Fact]
    public void TheCushionsSinkUnderSomeoneAndComeAllTheWayBack()
    {
        var chair = new ArmchairMotion { IsInUse = true };

        Run(chair, 3f);

        Assert.InRange(chair.SeatHeight, 0.8f, 0.9f);
        Assert.InRange(chair.BackThickness, 0.8f, 0.92f);

        chair.IsInUse = false;
        Run(chair, 5f);

        Assert.Equal((1f, 1f), (chair.SeatHeight, chair.BackThickness));
        Assert.False(chair.Step(Frame));
    }

    // The step that reaches rest still says to draw, or the piece would be left just short of it.
    [Fact]
    public void TheStepThatReachesRestIsDrawn()
    {
        var chair = new ArmchairMotion { IsInUse = true };

        Run(chair, 1f);
        chair.IsInUse = false;

        var wasDrawn = false;

        for (var i = 0; i < 1000 && chair.SeatHeight != 1f; i++) wasDrawn = chair.Step(Frame);

        Assert.Equal(1f, chair.SeatHeight);
        Assert.True(wasDrawn);
        Assert.False(chair.Step(Frame));
    }

    [Fact]
    public void TheDrumTurnsWhileTheWasherRunsAndThenStops()
    {
        var washer = new WasherMotion { IsInUse = true };

        Run(washer, 4f);

        var before = washer.DrumAngle;

        washer.Step(Frame);

        // Full speed is 4.4 radians a second, about 4.2 degrees a frame.
        Assert.InRange((washer.DrumAngle - before + 360f) % 360f, 3f, 4.5f);

        washer.IsInUse = false;
        Run(washer, 10f);

        var stopped = washer.DrumAngle;

        Assert.False(washer.Step(Frame));
        Assert.Equal(stopped, washer.DrumAngle);
        Assert.Equal((0f, 0f), washer.Shake);
        Assert.Equal(0f, washer.DialAngle);
    }

    [Fact]
    public void TheLightsFillUpOneByOneAndGoOutWhenItStops()
    {
        var washer = new WasherMotion { IsInUse = true };
        var lit = new List<int>();

        for (var i = 0; i < 480; i++)
        {
            washer.Step(Frame);
            lit.Add(Enumerable.Range(0, WasherMotion.LedCount).Count(washer.IsLit));
        }

        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, lit.Distinct());

        washer.IsInUse = false;

        Assert.DoesNotContain(Enumerable.Range(0, WasherMotion.LedCount), washer.IsLit);
    }

    // The clothes ride inside the drum: 0.21 m from its middle at most, and lying still when it is off.
    [Fact]
    public void TheClothesStayInTheDrum()
    {
        var washer = new WasherMotion();
        var still = washer.Cloth(0);

        washer.IsInUse = true;

        for (var i = 0; i < 1200; i++)
        {
            washer.Step(Frame);

            for (var cloth = 0; cloth < WasherMotion.ClothCount; cloth++)
            {
                var (x, y, _, _) = washer.Cloth(cloth);

                Assert.InRange(MathF.Sqrt(x * x + (y - 0.455f) * (y - 0.455f)), 0f, 0.21f);
            }
        }

        Assert.NotEqual(still, washer.Cloth(0));

        washer.Reset();

        Assert.Equal(still, washer.Cloth(0));
        Assert.False(washer.Step(Frame));
    }
}
