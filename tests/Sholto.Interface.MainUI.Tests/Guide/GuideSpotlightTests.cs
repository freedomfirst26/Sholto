using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tests.Guide;

/// <summary>The drawn spotlight in a real headless window: where clicks go, what is painted where, and the pulse.
/// The window is 400×300; the target is (100,100,80,40), so the hole is (94,94,92,52).</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class GuideSpotlightTests
{
    private readonly Rect TargetRect = new(100, 100, 80, 40);

    private sealed class Rig
    {
        public Rig(GuideStepMode mode, Rect? target, bool reducedMotion = true)
        {
            AvaloniaTestApp.EnsureStarted();
            Backdrop = new Border { Background = new SolidColorBrush(Colors.SteelBlue) };
            Spotlight = new GuideSpotlight
            {
                Mode = mode,
                Target = target,
                PointerFrom = new Point(140, 200),
                PointerTo = new Point(140, 150),
                PointerBrush = new SolidColorBrush(Colors.Orange),
                SpotlightBrush = new SolidColorBrush(Colors.Black, 0.55),
                IsMotionReduced = reducedMotion,
                PulsePeriod = TimeSpan.FromMilliseconds(1100),
            };
            Window = new Window { Width = 400, Height = 300, Content = new Panel { Children = { Backdrop, Spotlight } } };
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public Window Window { get; }
        public Border Backdrop { get; }
        public GuideSpotlight Spotlight { get; }

        public Visual? HitAt(double x, double y)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            return Window.InputHitTest(new Point(x, y)) as Visual;
        }

        public WriteableBitmap Frame(string name)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            var frame = Window.CaptureRenderedFrame()!;
            frame.Save(Path.Combine(OutputFolder(), $"spotlight-{name}.png"));
            return frame;
        }

        public void Close() => Window.Close();
    }

    private static string OutputFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Sholto.slnx"))) dir = dir.Parent;
        var folder = Path.Combine(dir?.FullName ?? AppContext.BaseDirectory, "TestResults", "tour");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static Color PixelAt(WriteableBitmap frame, int x, int y)
    {
        using var buffer = frame.Lock();
        var bytes = new byte[4];
        System.Runtime.InteropServices.Marshal.Copy(buffer.Address + y * buffer.RowBytes + x * 4, bytes, 0, 4);
        return buffer.Format == Avalonia.Platform.PixelFormat.Rgba8888
            ? Color.FromArgb(bytes[3], bytes[0], bytes[1], bytes[2])
            : Color.FromArgb(bytes[3], bytes[2], bytes[1], bytes[0]);
    }

    private static int Brightness(Color c) => c.R + c.G + c.B;

    [Fact]
    public void Read_mode_swallows_clicks_outside_the_hole_and_passes_them_inside()
    {
        var rig = new Rig(GuideStepMode.Read, TargetRect);
        try
        {
            Assert.Same(rig.Spotlight, rig.HitAt(20, 20));
            Assert.Same(rig.Spotlight, rig.HitAt(92, 120));
            Assert.Same(rig.Backdrop, rig.HitAt(140, 120));
            Assert.Same(rig.Backdrop, rig.HitAt(96, 96));
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void No_target_in_read_mode_swallows_everywhere()
    {
        var rig = new Rig(GuideStepMode.Read, null);
        try
        {
            Assert.Same(rig.Spotlight, rig.HitAt(20, 20));
            Assert.Same(rig.Spotlight, rig.HitAt(140, 120));
        }
        finally { rig.Close(); }
    }

    [Theory]
    [InlineData(GuideStepMode.Try)]
    [InlineData(GuideStepMode.Bare)]
    public void Try_and_bare_modes_pass_every_click(GuideStepMode mode)
    {
        var rig = new Rig(mode, TargetRect);
        try
        {
            Assert.Same(rig.Backdrop, rig.HitAt(20, 20));
            Assert.Same(rig.Backdrop, rig.HitAt(140, 120));
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_ring_is_drawn_in_the_pointer_brush()
    {
        var rig = new Rig(GuideStepMode.Read, TargetRect);
        try
        {
            var frame = rig.Frame("ring");

            Assert.Equal(Colors.Orange, PixelAt(frame, 94, 120));
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Outside_is_dimmed_and_the_hole_is_clear()
    {
        var rig = new Rig(GuideStepMode.Read, TargetRect);
        try
        {
            var frame = rig.Frame("read");

            Assert.Equal(Colors.SteelBlue, PixelAt(frame, 140, 120));
            Assert.True(Brightness(PixelAt(frame, 5, 5)) < Brightness(Colors.SteelBlue) / 2);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Try_mode_dims_lighter_than_read_mode()
    {
        var read = new Rig(GuideStepMode.Read, TargetRect);
        var readCorner = Brightness(PixelAt(read.Frame("read-corner"), 5, 5));
        read.Close();
        var trying = new Rig(GuideStepMode.Try, TargetRect);
        try
        {
            var frame = trying.Frame("try");
            var tryCorner = Brightness(PixelAt(frame, 5, 5));

            Assert.True(tryCorner > readCorner);
            Assert.True(tryCorner < Brightness(Colors.SteelBlue));
            Assert.Equal(Colors.SteelBlue, PixelAt(frame, 140, 120));
        }
        finally { trying.Close(); }
    }

    [Fact]
    public void A_brush_change_repaints()
    {
        var rig = new Rig(GuideStepMode.Read, TargetRect);
        try
        {
            Assert.Equal(Colors.Orange, PixelAt(rig.Frame("brush-before"), 94, 120));

            rig.Spotlight.PointerBrush = new SolidColorBrush(Colors.Lime);

            Assert.Equal(Colors.Lime, PixelAt(rig.Frame("brush-after"), 94, 120));
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_pointer_is_drawn_between_the_card_and_the_target()
    {
        var rig = new Rig(GuideStepMode.Read, TargetRect);
        try
        {
            var frame = rig.Frame("pointer");

            Assert.Equal(Colors.Orange, PixelAt(frame, 140, 175));
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Bare_mode_draws_nothing()
    {
        var rig = new Rig(GuideStepMode.Bare, TargetRect);
        try
        {
            var frame = rig.Frame("bare");

            foreach (var (x, y) in new[] { (5, 5), (94, 120), (140, 120), (140, 175), (395, 295) })
                Assert.Equal(Colors.SteelBlue, PixelAt(frame, x, y));
        }
        finally { rig.Close(); }
    }

    private static void RunFor(TimeSpan span)
    {
        var until = DateTime.UtcNow + span;
        while (DateTime.UtcNow < until)
        {
            Thread.Sleep(20);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }

    [Fact]
    public void Reduced_motion_never_starts_the_pulse()
    {
        var rig = new Rig(GuideStepMode.Read, TargetRect, reducedMotion: true);
        try
        {
            RunFor(TimeSpan.FromMilliseconds(300));

            Assert.Equal(0, rig.Spotlight.PulsePhase);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_pulse_runs_when_motion_is_allowed_and_stops_without_a_target()
    {
        var rig = new Rig(GuideStepMode.Read, TargetRect, reducedMotion: false);
        try
        {
            RunFor(TimeSpan.FromMilliseconds(300));
            Assert.True(rig.Spotlight.PulsePhase > 0);

            rig.Spotlight.Target = null;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0, rig.Spotlight.PulsePhase);
        }
        finally { rig.Close(); }
    }
}
