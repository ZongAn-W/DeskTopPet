using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DesktopPet.Core;

namespace DesktopPet.Windows.Tests;

public sealed class PixelAnimationVisualTests
{
    [Fact]
    public void Embedded_manifest_keeps_256px_source_frames_and_an_80x124_display_viewport()
    {
        RunOnSta(() =>
        {
            var visual = new PixelPetVisual();

            Assert.True(visual.TryActivate(), visual.LoadError);
            Assert.Null(visual.LoadError);
            var manifest = Assert.IsType<PixelAnimationManifest>(visual.Manifest);
            Assert.Equal((256, 256, 1), (manifest.Canvas.Width, manifest.Canvas.Height, manifest.Canvas.Scale));
            Assert.Equal((48, 0, 160, 248),
                (manifest.Viewport!.X, manifest.Viewport.Y, manifest.Viewport.Width, manifest.Viewport.Height));
            Assert.Equal((80, 124), (manifest.Display!.Width, manifest.Display.Height));
            Assert.Equal((80.0, 124.0), (visual.DisplayWidth, visual.DisplayHeight));
            Assert.Single(manifest.Animations);
            Assert.Single(visual.LoadedClips);
            Assert.Equal("idle", visual.BaseAnimation);
            Assert.Equal(0, visual.BaseFrameIndex);
            Assert.Null(manifest.Blink);
            Assert.Null(manifest.ClickGesture);

            foreach (var (name, clip) in manifest.Animations)
            {
                var crops = visual.LoadedClips[name];
                Assert.Equal(clip.Frames.Length, crops.Length);
                foreach (var crop in crops)
                {
                    Assert.True(crop.IsFrozen);
                    // The embedded sheet keeps the full 256x256 source; the renderer crops only the
                    // visible 160x248 viewport at load time and scales it to 80x124 for display.
                    Assert.Equal(160, crop.PixelWidth);
                    Assert.Equal(248, crop.PixelHeight);
                }
            }

            Assert.Equal(new[] { 300, 300, 300, 300, 300, 300, 300, 300 },
                manifest.Animations["idle"].Frames.Select(frame => frame.DurationMs));
            Assert.True(manifest.Animations["idle"].Loop);
            Assert.Equal(8, manifest.Animations["idle"].Frames.Length);
            Assert.All(manifest.Animations["idle"].Frames,
                frame => Assert.Equal((256, 256), (frame.Width, frame.Height)));
            Assert.All(manifest.StateMap.Values, clip => Assert.Equal("idle", clip));

            // Raw PixelLab frames and the two original-keyframe slots retain hard alpha; only the
            // blended interpolation frames carry soft alpha.
            var pixels = ReadPixels(visual.CurrentBaseImage!);
            var alphaValues = Enumerable.Range(0, 160 * 248).Select(i => pixels[i * 4 + 3]).ToArray();
            Assert.Contains(alphaValues, alpha => alpha == 255);
            Assert.Contains(alphaValues, alpha => alpha == 0);
            Assert.All(alphaValues, alpha => Assert.True(alpha is 0 or 255));
            Assert.True(alphaValues.Count(alpha => alpha == 255) is > 18000 and < 20000);
        });
    }

    [Theory]
    [InlineData(96, 80, 124)]
    [InlineData(192, 160, 248)]
    public void The_256px_source_is_high_quality_downscaled_into_the_80x124_display(
        double dpi, int width, int height)
    {
        RunOnSta(() =>
        {
            var visual = new PixelPetVisual();
            Assert.True(visual.TryActivate(), visual.LoadError);
            visual.Measure(new Size(80, 124));
            visual.Arrange(new Rect(0, 0, 80, 124));
            visual.UpdateLayout();

            var target = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
            target.Render(visual);
            var rendered = ReadPixels(target);
            Assert.Equal(width * height * 4, rendered.Length);

            var visiblePixels = 0;
            var opaquePixels = 0;
            var semiTransparentPixels = 0;
            var distinctPremultipliedRgb = new HashSet<int>();
            for (var i = 0; i < width * height; i++)
            {
                var a = rendered[i * 4 + 3];
                if (a > 0) visiblePixels++;
                if (a == 255) opaquePixels++;
                if (a is > 0 and < 255) semiTransparentPixels++;
                distinctPremultipliedRgb.Add((rendered[i * 4] << 16) | (rendered[i * 4 + 1] << 8) | rendered[i * 4 + 2]);
            }
            Assert.True(visiblePixels > 3000);
            Assert.True(opaquePixels > 2500);
            if (dpi == 96)
            {
                // Downscaling the 256px source to the 80x124 display blends edge pixels.
                Assert.True(distinctPremultipliedRgb.Count > 100);
                Assert.True(semiTransparentPixels > 0, "High-quality downscaling should blend silhouette edges.");
            }
            else
            {
                // At 200% the 80x124-DIP element maps back to the 160x248 viewport 1:1.
                Assert.True(distinctPremultipliedRgb.Count > 20);
            }
        });
    }

    [Fact]
    public void The_eight_idle_frames_advance_and_loop_at_their_own_timing()
    {
        RunOnSta(() =>
        {
            var visual = new PixelPetVisual();
            Assert.True(visual.TryActivate(), visual.LoadError);

            var first = visual.CurrentBaseImage;
            visual.Advance(0.299);
            Assert.Equal(0, visual.BaseFrameIndex);
            Assert.Same(first, visual.CurrentBaseImage);

            visual.Advance(0.002);
            Assert.Equal(1, visual.BaseFrameIndex);
            Assert.NotSame(first, visual.CurrentBaseImage);
            for (var expected = 2; expected <= 7; expected++)
            {
                visual.Advance(0.300);
                Assert.Equal(expected, visual.BaseFrameIndex);
            }
            visual.Advance(0.298);
            Assert.Equal(7, visual.BaseFrameIndex);
            visual.Advance(0.003);
            Assert.Equal(0, visual.BaseFrameIndex);
            Assert.Same(first, visual.CurrentBaseImage);
            Assert.Equal("idle", visual.BaseAnimation);
            Assert.Null(visual.OverlayAnimation);
            Assert.False(visual.TriggerClickGesture());
            Assert.Equal("idle", visual.BaseAnimation);
        });
    }

    [Fact]
    public void All_eight_embedded_frames_have_clean_fair_cheek_skin_without_freckle_pixels()
    {
        RunOnSta(() =>
        {
            var visual = new PixelPetVisual();
            Assert.True(visual.TryActivate(), visual.LoadError);
            var frecklePixels = new (int X, int Y)[]
            {
                (102,83),(103,83),(105,83),(106,80),(107,80),(108,80),(109,80),(110,80),(111,80),
                (106,81),(107,81),(109,81),(110,81),(111,81),(112,81),(113,81),(108,82),(109,82),
                (110,82),(111,82),(112,82),(113,82),(114,82),(108,83),(109,83),(110,83),(111,83),
                (112,83),(113,83),(114,83),(102,84),(103,84),(109,84),(110,84),(111,84),(103,85),
                (111,85),(105,86),(107,79),(108,79),(109,79),(148,79),(149,79),(150,79),(155,83),(154,84)
            };
            var frames = visual.LoadedClips["idle"];
            Assert.Equal(8, frames.Length);
            foreach (var frame in frames)
            {
                var pixels = ReadPixels(frame);
                foreach (var (x, y) in frecklePixels)
                {
                    // The renderer caches the 160x248 viewport beginning at source x=48.
                    var index = (y * 160 + (x - 48)) * 4;
                    Assert.Equal((byte)189, pixels[index]);       // B
                    Assert.Equal((byte)214, pixels[index + 1]);   // G
                    Assert.Equal((byte)248, pixels[index + 2]);   // R = fairer #F8D6BD skin
                    Assert.Equal((byte)255, pixels[index + 3]);
                }
            }
        });
    }

    [Fact]
    public void PetWindow_switches_to_pixel_prototype_and_back_to_video()
    {
        RunOnSta(() =>
        {
            var path = Path.Combine(Path.GetTempPath(), $"desktop-pet-pixel-routing-{Guid.NewGuid():N}.bin");
            try
            {
                using var runtime = new ChatRuntime(new HttpClient(new StubHandler()), new ChatSettingsStore(path));
                var pet = new PetWindow(runtime);
                Assert.IsType<PetVisual>(pet.ActiveAnimationBackend);
                Assert.False(pet.IsPixelAnimationActive);

                Assert.True(pet.TrySetAnimationBackend(true));
                var pixel = Assert.IsType<PixelPetVisual>(pet.ActiveAnimationBackend);
                Assert.True(pet.IsPixelAnimationActive);
                Assert.Equal("动画源：像素帧（505）", pixel.SourceLabel);
                Assert.Equal(Visibility.Visible, pixel.Visibility);
                Assert.Equal((80.0, 124.0), (pet.Width, pet.Height));
                var video = Assert.IsType<PetVisual>(pet.FindName("Pet"));
                Assert.Equal(Visibility.Collapsed, video.Visibility);
                var mode = ((ContextMenu)pet.ContextMenu).Items.OfType<MenuItem>()
                    .Single(item => item.Header?.ToString() == "动画模式");
                var pixelMode = mode.Items.OfType<MenuItem>().Single(item => item.Header?.ToString() == "像素动画（505 待机）");
                var videoMode = mode.Items.OfType<MenuItem>().Single(item => item.Header?.ToString() == "视频动画（完整）");
                Assert.True(pixelMode.IsChecked);
                Assert.False(videoMode.IsChecked);

                Assert.True(pet.TrySetAnimationBackend(false));
                Assert.IsType<PetVisual>(pet.ActiveAnimationBackend);
                Assert.False(pet.IsPixelAnimationActive);
                Assert.Equal(Visibility.Visible, video.Visibility);
                Assert.Equal(Visibility.Collapsed, pixel.Visibility);
                Assert.Equal((180.0, 210.0), (pet.Width, pet.Height));
                Assert.False(pixelMode.IsChecked);
                Assert.True(videoMode.IsChecked);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        });
    }

    [Fact]
    public void Saved_pixel_preference_starts_pixel_mode_and_the_window_still_closes()
    {
        RunOnSta(() =>
        {
            var preferencesPath = Path.Combine(Path.GetTempPath(), $"desktop-pet-pixel-start-{Guid.NewGuid():N}.json");
            var settingsPath = Path.Combine(Path.GetTempPath(), $"desktop-pet-pixel-start-{Guid.NewGuid():N}.bin");
            try
            {
                var preferences = new PreferencesStore(preferencesPath);
                preferences.Save(new PetPreferences("PRIMARY", 200, false, false) { UsePixelAnimation = true });
                using var runtime = new ChatRuntime(new HttpClient(new StubHandler()), new ChatSettingsStore(settingsPath));
                var pet = new PetWindow(runtime, preferences);
                pet.Show();
                try
                {
                    Assert.True(pet.IsPixelAnimationActive);
                    var pixel = Assert.IsType<PixelPetVisual>(pet.ActiveAnimationBackend);
                    Assert.Equal(Visibility.Visible, pixel.Visibility);
                    Assert.Equal("idle", pixel.BaseAnimation);
                    Assert.Single(pixel.LoadedClips);
                    Assert.Same(pixel, pet.FindName("PixelPet"));
                    Assert.Equal((80.0, 124.0), (pet.Width, pet.Height));

                    pixel.Advance(0.35);
                    Assert.Equal(1, pixel.BaseFrameIndex);

                    // The prototype has no disappear video, but closing must still wait for the
                    // memory task and complete through the same external-animation callback.
                    pet.Close();
                    PumpUntil(() => !pet.IsVisible);
                    Assert.True(preferences.Load().UsePixelAnimation);
                }
                finally
                {
                    if (pet.IsVisible) pet.Close();
                }
            }
            finally
            {
                foreach (var path in new[] { preferencesPath, settingsPath, settingsPath + ".memory.md",
                             settingsPath + ".memory.md.pending.json", settingsPath + ".emotion.json" })
                {
                    if (File.Exists(path)) File.Delete(path);
                }
            }
        });
    }

    private static byte[] ReadPixels(BitmapSource image)
    {
        var stride = image.PixelWidth * 4;
        var pixels = new byte[stride * image.PixelHeight];
        image.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    private static void RunOnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            try { action(); }
            catch (Exception error) { failure = error; }
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "The pixel playback test did not finish.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static void PumpUntil(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The pixel window did not finish closing.");
            var frame = new DispatcherFrame();
            // SystemIdle lets the queued ApplicationIdle exit callback run first.
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.SystemIdle, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"choices\":[{\"message\":{\"content\":\"reply\"}}]}")
            });
    }
}
