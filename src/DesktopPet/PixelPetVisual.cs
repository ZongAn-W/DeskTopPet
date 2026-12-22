using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DesktopPet.Core;

namespace DesktopPet;

/// <summary>
/// Renders the data-driven pixel prototype from embedded PNG crops. A 256px source canvas can be
/// shown at a smaller display size with high-quality downsampling (and stays nearest-neighbour
/// when source and display match). No FFmpeg, video files or network are involved.
/// </summary>
public sealed class PixelPetVisual : FrameworkElement, IPetVisual
{
    private const string ResourcePrefix = "DesktopPet.Pixel.";

    private readonly Dictionary<string, BitmapSource[]> _clips = new(StringComparer.Ordinal);
    private PixelAnimationManifest? _manifest;
    private PixelPetAnimator? _animator;
    private BitmapSource? _baseImage;
    private BitmapSource? _overlayImage;
    private PetState _state = PetState.Idle;
    private bool _loadAttempted;
    private string? _loadError;

    public PixelPetVisual()
    {
        IsHitTestVisible = true;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
    }

    public PetState State
    {
        get => _state;
        set
        {
            _state = value;
            _animator?.SetState(value);
            UpdateCurrentImages();
        }
    }

    public bool IsExternalAnimationActive => false;
    public bool IsStateAnimationReady => true;
    public double DisplayWidth => _manifest is null ? 0 : DisplayOf(_manifest).Width;
    public double DisplayHeight => _manifest is null ? 0 : DisplayOf(_manifest).Height;
    public string SourceLabel => _animator is not null
        ? "动画源：像素帧（505）"
        : _loadError is not null ? "动画源：像素素材不可用" : "动画源：像素帧（未启用）";

    internal string? LoadError => _loadError;
    internal string? BaseAnimation => _animator?.BaseAnimation;
    internal int BaseFrameIndex => _animator?.BaseFrameIndex ?? -1;
    internal string? OverlayAnimation => _animator?.OverlayAnimation;
    internal int OverlayFrameIndex => _animator?.OverlayFrameIndex ?? -1;
    internal BitmapSource? CurrentBaseImage => _baseImage;
    internal BitmapSource? CurrentOverlayImage => _overlayImage;
    internal PixelAnimationManifest? Manifest => _manifest;
    internal IReadOnlyDictionary<string, BitmapSource[]> LoadedClips => _clips;

    /// <summary>Loads the embedded sheet on demand; a failure leaves the video backend usable.</summary>
    public bool TryActivate()
    {
        if (!_loadAttempted) LoadAssets();
        if (_manifest is null) return false;
        var viewport = ViewportOf(_manifest);
        var display = DisplayOf(_manifest);
        RenderOptions.SetBitmapScalingMode(this,
            display.Width < viewport.Width || display.Height < viewport.Height
                ? BitmapScalingMode.HighQuality
                : BitmapScalingMode.NearestNeighbor);
        _animator = new PixelPetAnimator(_manifest, new Random());
        _animator.SetState(_state);
        UpdateCurrentImages();
        return true;
    }

    public void Advance(double seconds)
    {
        if (_animator is null) return;
        _animator.Advance(seconds);
        UpdateCurrentImages();
    }

    /// <summary>Starts the manifest's click gesture on top of the current state.</summary>
    public bool TriggerClickGesture()
    {
        if (_animator?.TriggerClickGesture() != true) return false;
        UpdateCurrentImages();
        return true;
    }

    public void BeginExternalAnimation(string fileName, Action? completed = null)
    {
        // The prototype has no appear/disappear clip. It still has to honour the exit callback,
        // otherwise the window would never finish closing. Queue it so closing cannot re-enter
        // the event handler that called us.
        if (completed is null) return;
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, completed);
    }

    private void LoadAssets()
    {
        _loadAttempted = true;
        try
        {
            var assembly = typeof(PixelPetVisual).Assembly;
            PixelAnimationManifest manifest;
            using (var stream = assembly.GetManifestResourceStream(ResourcePrefix + "animations.json")
                       ?? throw new InvalidDataException("Pixel animation manifest resource is missing."))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                manifest = PixelAnimationManifest.Parse(reader.ReadToEnd());
            }

            var sheets = new Dictionary<string, (BitmapSource Source, int Width, int Height)>(StringComparer.Ordinal);
            var decoded = new Dictionary<string, BitmapSource[]>(StringComparer.Ordinal);
            var viewport = ViewportOf(manifest);
            foreach (var (name, clip) in manifest.Animations)
            {
                if (!sheets.TryGetValue(clip.Sheet, out var sheet))
                {
                    using var stream = assembly.GetManifestResourceStream(ResourcePrefix + clip.Sheet)
                                       ?? throw new InvalidDataException($"Pixel sheet resource '{clip.Sheet}' is missing.");
                    var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                    if (decoder.Frames.Count == 0) throw new InvalidDataException($"Pixel sheet '{clip.Sheet}' has no image.");
                    var frame = decoder.Frames[0];
                    BitmapSource source = frame.Format == PixelFormats.Bgra32
                        ? frame
                        : new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
                    if (source.CanFreeze) source.Freeze();
                    sheet = (source, source.PixelWidth, source.PixelHeight);
                    sheets[clip.Sheet] = sheet;
                }

                var crops = new BitmapSource[clip.Frames.Length];
                for (var i = 0; i < clip.Frames.Length; i++)
                {
                    var rect = clip.Frames[i];
                    var cropX = rect.X + viewport.X;
                    var cropY = rect.Y + viewport.Y;
                    if (cropX + viewport.Width > sheet.Width || cropY + viewport.Height > sheet.Height)
                        throw new InvalidDataException(
                            $"Clip '{name}' frame {i} lies outside sheet '{clip.Sheet}' ({sheet.Width}x{sheet.Height}).");
                    // Keep the full-resolution source in the sheet and crop only the visible viewport.
                    // The element's smaller display size is handled by WPF high-quality resampling.
                    var crop = new CroppedBitmap(sheet.Source, new Int32Rect(cropX, cropY, viewport.Width, viewport.Height));
                    crop.Freeze();
                    crops[i] = crop;
                }
                decoded[name] = crops;
            }

            foreach (var pair in decoded) _clips[pair.Key] = pair.Value;
            _manifest = manifest;
            _loadError = null;
        }
        catch (Exception error) when (error is InvalidDataException or IOException or NotSupportedException
                                          or ArgumentException or FileFormatException)
        {
            _manifest = null;
            _clips.Clear();
            _loadError = error.Message;
        }
    }

    private void UpdateCurrentImages()
    {
        if (_animator is null) return;
        var nextBase = _clips[_animator.BaseAnimation][_animator.BaseFrameIndex];
        BitmapSource? nextOverlay = null;
        if (_animator.OverlayAnimation is { } overlay)
            nextOverlay = _clips[overlay][_animator.OverlayFrameIndex];
        if (ReferenceEquals(_baseImage, nextBase) && ReferenceEquals(_overlayImage, nextOverlay)) return;
        _baseImage = nextBase;
        _overlayImage = nextOverlay;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var destination = new Rect(0, 0, DisplayWidth, DisplayHeight);
        if (_baseImage is not null) dc.DrawImage(_baseImage, destination);
        if (_overlayImage is not null) dc.DrawImage(_overlayImage, destination);
    }

    private static PixelViewport ViewportOf(PixelAnimationManifest manifest) =>
        manifest.Viewport ?? new PixelViewport { Width = manifest.Canvas.Width, Height = manifest.Canvas.Height };

    private static PixelDisplay DisplayOf(PixelAnimationManifest manifest)
    {
        if (manifest.Display is { } display) return display;
        var viewport = ViewportOf(manifest);
        return new PixelDisplay { Width = viewport.Width * manifest.Canvas.Scale, Height = viewport.Height * manifest.Canvas.Scale };
    }
}
