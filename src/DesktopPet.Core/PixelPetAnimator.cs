namespace DesktopPet.Core;

/// <summary>
/// Time-driven pixel clip player. It knows about frame durations, looping, a non-looping clip's
/// successor, the idle blink overlay and the click gesture, but nothing about WPF or files.
/// Travel across the screen deliberately stays outside: the clip is an in-place walk loop.
/// </summary>
public sealed class PixelPetAnimator
{
    private readonly PixelAnimationManifest _manifest;
    private readonly Random _random;
    private readonly string _idleClip;
    private PetState _state = PetState.Idle;
    private PixelAnimationClip _base;
    private string _baseName;
    private int _baseFrame;
    private double _baseFrameElapsedMs;
    private bool _baseFinished;
    private PixelAnimationClip? _overlay;
    private string? _overlayName;
    private int _overlayFrame;
    private double _overlayFrameElapsedMs;
    private double _blinkCountdownMs;

    public PixelPetAnimator(PixelAnimationManifest manifest, Random? random = null)
    {
        _manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
        _random = random ?? Random.Shared;
        _idleClip = manifest.StateMap[nameof(PetState.Idle)];
        _baseName = _idleClip;
        _base = manifest.Animations[_baseName];
        ResetBlinkCountdown();
    }

    public PixelAnimationManifest Manifest => _manifest;
    public PetState State => _state;
    public string BaseAnimation => _baseName;
    public int BaseFrameIndex => _baseFrame;
    public PixelFrame BaseFrame => _base.Frames[_baseFrame];
    public bool BaseFinished => _baseFinished;
    public string? OverlayAnimation => _overlayName;
    public int OverlayFrameIndex => _overlayFrame;
    public PixelFrame? OverlayFrame => _overlay?.Frames[_overlayFrame];

    /// <summary>Switches the visible clip when the pet state changes; re-setting the same state is a no-op.</summary>
    public void SetState(PetState state)
    {
        if (_state == state) return;
        if (!_manifest.StateMap.TryGetValue(state.ToString(), out var clipName))
            throw new ArgumentOutOfRangeException(nameof(state));
        _state = state;
        ClearOverlay();
        StartBase(clipName);
        ResetBlinkCountdown();
    }

    /// <summary>Plays a named clip immediately, replacing whatever base clip is running.</summary>
    public bool TriggerGesture(string? animation)
    {
        if (string.IsNullOrEmpty(animation) || !_manifest.Animations.ContainsKey(animation)) return false;
        ClearOverlay();
        StartBase(animation);
        return true;
    }

    public bool TriggerClickGesture() => TriggerGesture(_manifest.ClickGesture);

    public void Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0) return;
        var milliseconds = seconds * 1000.0;
        var wasIdleBase = IsIdleBase;
        var overlayWasActive = _overlay is not null;
        AdvanceBase(milliseconds);
        var overlayEnded = false;
        if (overlayWasActive) overlayEnded = AdvanceOverlay(milliseconds);
        var isIdleBase = IsIdleBase;
        if (!isIdleBase) return;
        if (!wasIdleBase)
        {
            ResetBlinkCountdown();
            return;
        }
        if (overlayEnded) return;

        if (isIdleBase && _overlay is null && _manifest.Blink is { } blink)
        {
            _blinkCountdownMs -= milliseconds;
            if (_blinkCountdownMs <= 0)
            {
                _overlayName = blink.Animation;
                _overlay = _manifest.Animations[blink.Animation];
                _overlayFrame = 0;
                _overlayFrameElapsedMs = 0;
            }
        }
    }

    private bool IsIdleBase => _state == PetState.Idle && _baseName == _idleClip;

    private void StartBase(string name)
    {
        _baseName = name;
        _base = _manifest.Animations[name];
        _baseFrame = 0;
        _baseFrameElapsedMs = 0;
        _baseFinished = false;
    }

    private void ClearOverlay()
    {
        _overlay = null;
        _overlayName = null;
        _overlayFrame = 0;
        _overlayFrameElapsedMs = 0;
    }

    private void ResetBlinkCountdown()
    {
        _blinkCountdownMs = _manifest.Blink is { } blink
            ? _random.Next(blink.MinDelayMs, blink.MaxDelayMs + 1)
            : double.PositiveInfinity;
    }

    private void AdvanceBase(double milliseconds)
    {
        var remaining = milliseconds;
        var transitions = 0;
        while (remaining > 0)
        {
            var duration = _base.Frames[_baseFrame].DurationMs;
            var left = duration - _baseFrameElapsedMs;
            if (remaining < left)
            {
                _baseFrameElapsedMs += remaining;
                return;
            }

            remaining -= left;
            _baseFrameElapsedMs = 0;
            if (_baseFrame + 1 < _base.Frames.Length)
            {
                _baseFrame++;
            }
            else if (_base.Loop)
            {
                _baseFrame = 0;
            }
            else if (_base.Next is { } next && transitions++ < 32)
            {
                StartBase(next);
            }
            else
            {
                _baseFinished = true;
                _baseFrameElapsedMs = duration;
                return;
            }
        }
    }

    private bool AdvanceOverlay(double milliseconds)
    {
        if (_overlay is null) return false;
        var remaining = milliseconds;
        while (remaining > 0)
        {
            var duration = _overlay.Frames[_overlayFrame].DurationMs;
            var left = duration - _overlayFrameElapsedMs;
            if (remaining < left)
            {
                _overlayFrameElapsedMs += remaining;
                return false;
            }

            remaining -= left;
            _overlayFrameElapsedMs = 0;
            if (_overlayFrame + 1 < _overlay.Frames.Length)
            {
                _overlayFrame++;
                continue;
            }

            // Overlays are one-shot. The blink countdown restarts when the overlay finishes.
            ClearOverlay();
            ResetBlinkCountdown();
            return true;
        }
        return false;
    }
}
