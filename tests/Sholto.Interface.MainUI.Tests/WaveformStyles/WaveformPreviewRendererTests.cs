using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Controls.WaveformStyles;

namespace Sholto.Interface.MainUI.Tests.WaveformStyles;

public class WaveformPreviewRendererTests
{
    [Fact]
    public void Renders_the_whole_demo_track_for_each_style()
    {
        AvaloniaTestApp.EnsureStarted();
        var renderer = new WaveformPreviewRenderer();
        var demo = new DemoWaveformFactory();
        foreach (var style in new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create().All)
        {
            using var bitmap = renderer.Render(style, demo.Peaks, new TestWaveformPalette().Create())!;
            // RGB and 3-BAND bake a column per 150-a-second detail column (128 rows); the others a column per peak column.
            var fromDetail = style.Id is "rgb" or "three-band";
            var columns = fromDetail ? demo.Peaks.Detail!.Columns : demo.Peaks.Min.Length;
            Assert.Equal(columns, bitmap.PixelSize.Width);
            Assert.Equal(fromDetail ? 128 : 256, bitmap.PixelSize.Height);   // the detail styles bake 128 rows when given no device height
        }
    }
}
