namespace Glint.Tests;

public class GeoTests
{
    [Fact]
    public void FromPointsNormalizes()
    {
        Assert.Equal(Rectangle.FromLTRB(10, 20, 30, 40), Geo.FromPoints(new Point(30, 40), new Point(10, 20)));
    }

    [Fact]
    public void ResizeBottomRightGrows()
    {
        var r = new Rectangle(10, 10, 100, 50);
        Assert.Equal(new Rectangle(10, 10, 120, 45), Geo.Resize(r, 4, 20, -5));
    }

    [Fact]
    public void ResizePastOppositeEdgeFlips()
    {
        var r = new Rectangle(10, 10, 100, 50);
        Assert.Equal(Rectangle.FromLTRB(110, 10, 130, 60), Geo.Resize(r, 7, 120, 0)); // left handle dragged past right edge
    }

    [Fact]
    public void MoveIsClampedToBounds()
    {
        var bounds = new Rectangle(0, 0, 1920, 1080);
        Assert.Equal(new Rectangle(1820, 0, 100, 100), Geo.MoveWithin(new Rectangle(50, 50, 100, 100), 5000, -5000, bounds));
    }

    [Fact]
    public void HitsCornerHandle()
    {
        Assert.Equal(4, Geo.HitHandle(new Rectangle(0, 0, 100, 100), new Point(98, 103), 6));
        Assert.Equal(-1, Geo.HitHandle(new Rectangle(0, 0, 100, 100), new Point(50, 50), 6));
    }
}

public class ShotsTests
{
    [Fact]
    public void NextPathNeverOverwrites()
    {
        var dir = Directory.CreateTempSubdirectory("glint-test").FullName;
        try
        {
            var now = new DateTime(2026, 12, 18, 18, 23, 5);
            var first = Shots.NextPath(dir, now);
            Assert.EndsWith("Glint 2026-12-18 18-23-05.png", first);
            File.WriteAllText(first, "");
            Assert.EndsWith("Glint 2026-12-18 18-23-05 (2).png", Shots.NextPath(dir, now));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}

public class StrokeTests
{
    [Fact]
    public void JitterBelowTheStepIsDropped()
    {
        using var stroke = new StrokeShape(new Point(100, 100), Color.Red, 3, marker: false);
        Assert.Equal(Rectangle.Empty, stroke.Extend(new Point(101, 100)));
    }

    [Fact]
    public void ReleaseFinishesTheStrokeWhereTheButtonCameUp()
    {
        using var stroke = new StrokeShape(new Point(0, 0), Color.Red, 2, marker: false);
        for (int x = 10; x <= 200; x += 10) stroke.Extend(new Point(x, 0));
        Assert.True(stroke.Bounds.Right < 200); // the stabilizer trails the cursor
        stroke.End(new Point(200, 0));
        Assert.True(stroke.Bounds.Right >= 200);
    }
}

public class AnimTests
{
    [Fact]
    public void ApproachIsFrameRateIndependentAndSettles()
    {
        float oneStep = Anim.Approach(0, 1, 0.032f, 10);
        float twoSteps = Anim.Approach(Anim.Approach(0, 1, 0.016f, 10), 1, 0.016f, 10);
        Assert.Equal(oneStep, twoSteps, 3);
        Assert.Equal(1f, Anim.Approach(0.999f, 1, 0.016f, 10));
    }

    [Fact]
    public void HoldStartsAfterTheThresholdAndClickExpires()
    {
        var fx = new Fx { Pressed = true, PressedAt = 10 };
        Assert.Equal(0, fx.Hold(10 + Fx.HoldDelay / 2));
        Assert.True(fx.Hold(10 + Fx.HoldDelay + 0.5) > 0.4f);
        fx.ClickedAt = 20;
        Assert.InRange(fx.Click(20 + Fx.ClickLength / 2), 0.4f, 0.6f);
        Assert.Equal(-1, fx.Click(20 + Fx.ClickLength * 2));
    }
}

public class IconTests
{
    const int Size = 40;

    // Pixels that differ visibly between two renders of one icon.
    static int Diff(Glyph icon, Fx a, double nowA, Fx b, double nowB)
    {
        using var first = Render(icon, a, nowA);
        using var second = Render(icon, b, nowB);
        int changed = 0;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Color p = first.GetPixel(x, y), q = second.GetPixel(x, y);
                if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 60) changed++;
            }
        return changed;
    }

    static Bitmap Render(Glyph icon, Fx fx, double now)
    {
        var bmp = new Bitmap(Size, Size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Color.Black);
        Icons.Draw(g, icon, new RectangleF(3, 3, 34, 34), fx, now, Theme.Icon, Color.FromArgb(237, 66, 69), 1);
        return bmp;
    }

    public static TheoryData<string> All() => [.. Enum.GetNames<Glyph>()]; // Glyph is internal, so the cases go by name

    [Theory, MemberData(nameof(All))]
    public void EveryIconMovesWhenThePointerArrives(string name)
    {
        var icon = Enum.Parse<Glyph>(name);
        var arriving = new Fx { Hover = 0.5f, HoveredAt = 0 };
        var resting = new Fx { Hover = 1, HoveredAt = 0 };
        Assert.True(Diff(icon, arriving, 0.15, resting, 5) > 10, $"{icon} looks the same mid-arrival and at rest");
    }

    [Theory, MemberData(nameof(All))]
    public void EveryIconRestsWhileTheHoverStays(string name)
    {
        var icon = Enum.Parse<Glyph>(name);
        var resting = new Fx { Hover = 1, HoveredAt = 0 };
        Assert.Equal(0, Diff(icon, resting, 5, resting, 7.3));
    }

    [Fact]
    public void HoverStopsTheFrameTimerOnceSettled()
    {
        var fx = new Fx { Hovered = true };
        double now = Anim.Now;
        bool busy = true;
        for (int i = 0; i < 200 && busy; i++) busy = fx.Tick(0.016f, now += 0.016);
        Assert.False(busy);
        Assert.Equal(1, fx.Hover);
    }
}
