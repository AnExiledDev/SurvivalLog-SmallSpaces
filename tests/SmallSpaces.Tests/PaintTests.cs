using SmallSpaces.Core;
using Xunit;

namespace SmallSpaces.Tests;

public class PaintTests
{
    private static readonly DyeColour DuskBlue = Paint.GameDyes[3];

    private static Picture Pixels(params (byte R, byte G, byte B, byte A)[] pixels) =>
        new(pixels.Length, 1, pixels.SelectMany(p => new[] { p.R, p.G, p.B, p.A }).ToArray());

    private static Picture FullMask(Picture picture) => picture with { Rgba = Enumerable.Repeat((byte)255, picture.Rgba.Length).ToArray() };

    // What the game draws for a whole picture once it is dyed: our grey base and mask through the dye shader.
    private static Picture Dyed(Picture picture, DyeColour dye, Picture? marked = null)
    {
        var mask = marked ?? FullMask(picture);
        var greyBase = Paint.DyeBase(picture, mask);
        var rgba = (byte[])greyBase.Rgba.Clone();

        for (var p = 0; p < picture.Width * picture.Height; p++)
        {
            var (r, g, b) = Paint.Shaded(greyBase.Rgba[p * 4], greyBase.Rgba[p * 4 + 1], greyBase.Rgba[p * 4 + 2], mask.Rgba[p * 4], dye);

            (rgba[p * 4], rgba[p * 4 + 1], rgba[p * 4 + 2]) = (r, g, b);
        }

        return picture with { Rgba = rgba };
    }

    // The stock dyeable furniture's palettes hold eight dyes, and the game picks a variant by slot 1 to 8.
    [Fact]
    public void ThereIsOneColourForEachOfTheGamesEightDyes()
    {
        Assert.Equal(8, Paint.GameDyes.Count);
        Assert.Equal(8, Paint.GameDyes.Distinct().Count());
    }

    [Fact]
    public void AMaskOfAnotherSizeIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Paint.DyeBase(Pixels((1, 2, 3, 255)), Pixels((255, 255, 255, 255), (255, 255, 255, 255))));
    }

    // The dye shader's own formula: no mask leaves a pixel alone, and a mid grey (linear 0.5) shows the dye as it is.
    [Fact]
    public void TheShaderShowsTheDyeAtTwiceTheBasesBrightness()
    {
        Assert.Equal(((byte)203, (byte)112, (byte)47), Paint.Shaded(203, 112, 47, 0, DuskBlue));

        var (r, g, b) = Paint.Shaded(188, 188, 188, 255, DuskBlue);

        Assert.InRange(r, DuskBlue.R * 255 - 3, DuskBlue.R * 255 + 3);
        Assert.InRange(g, DuskBlue.G * 255 - 3, DuskBlue.G * 255 + 3);
        Assert.InRange(b, DuskBlue.B * 255 - 3, DuskBlue.B * 255 + 3);
    }

    // An even panel shows the dye at exactly the dye level: the grey is chosen for the shader's doubling, in linear light.
    [Fact]
    public void AnEvenPanelShowsTheDyeAtTheDyeLevel()
    {
        static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        static double Srgb(double c) => c <= 0.0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055;

        var dyed = Dyed(Pixels((203, 112, 47, 255), (203, 112, 47, 255)), DuskBlue);
        var expected = Srgb(Paint.DyeLevel * Linear(DuskBlue.B)) * 255;

        Assert.InRange(dyed.Rgba[2], expected - 2, expected + 2);
    }

    [Fact]
    public void ShadingSurvivesTheDye()
    {
        var dyed = Dyed(Pixels((150, 80, 30, 255), (220, 125, 55, 255)), DuskBlue);

        Assert.True(dyed.Rgba[2] < dyed.Rgba[6], "the darker panel should stay darker");
        Assert.True(dyed.Rgba[6] > dyed.Rgba[4], "the lighter panel should be blue now");
    }

    // The grey base is grey: the dye shader takes only its brightness, so any colour left in it would be lost anyway.
    [Fact]
    public void ThePanelInTheDyeBaseIsGrey()
    {
        var panel = Pixels((150, 80, 30, 255), (220, 125, 55, 255));
        var greyBase = Paint.DyeBase(panel, FullMask(panel));

        Assert.Equal(greyBase.Rgba[0], greyBase.Rgba[1]);
        Assert.Equal(greyBase.Rgba[1], greyBase.Rgba[2]);
        Assert.True(greyBase.Rgba[0] < greyBase.Rgba[4], "the lighter panel should be the lighter grey");
    }

    // The icon's mask is grey along the edge of the paint; those pixels blend, so the edge stays soft.
    [Fact]
    public void APixelThatIsPartlyMarkedIsOnlyPartlyDyed()
    {
        var picture = Pixels((203, 112, 47, 255), (203, 112, 47, 255), (203, 112, 47, 255));
        var dyed = Dyed(picture, DuskBlue, Pixels((255, 255, 255, 255), (128, 128, 128, 255), (0, 0, 0, 255)));

        // Warmth is red less blue: above zero on the orange panel, below zero once it is dusk blue.
        int Warmth(int p) => dyed.Rgba[p * 4] - dyed.Rgba[p * 4 + 2];

        Assert.True(Warmth(0) < Warmth(1) && Warmth(1) < Warmth(2), $"{Warmth(0)}, {Warmth(1)}, {Warmth(2)}");
        Assert.Equal(203 - 47, Warmth(2));
    }

    [Fact]
    public void WhatTheMaskLeavesOutAndAlphaStayAndTheSourceIsNotChanged()
    {
        var picture = Pixels((203, 112, 47, 200), (148, 153, 155, 255));
        var before = picture.Rgba.ToArray();
        var greyBase = Paint.DyeBase(picture, Pixels((255, 255, 255, 255), (0, 0, 0, 255)));

        Assert.Equal((2, 1), (greyBase.Width, greyBase.Height));
        Assert.Equal(200, greyBase.Rgba[3]);
        Assert.Equal(before, picture.Rgba);
        Assert.Equal(before.AsSpan(4, 4).ToArray(), greyBase.Rgba.AsSpan(4, 4).ToArray());
    }

    [Fact]
    public void AnEmptyMaskChangesNothing()
    {
        var picture = Pixels((148, 153, 155, 255), (65, 111, 157, 255));

        Assert.Equal(picture.Rgba, Dyed(picture, DuskBlue, Pixels((0, 0, 0, 255), (0, 0, 0, 255))).Rgba);
    }
}
