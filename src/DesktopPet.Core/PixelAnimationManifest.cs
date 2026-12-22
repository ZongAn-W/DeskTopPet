using System.Text.Json;

namespace DesktopPet.Core;

/// <summary>Logical pixel canvas and the integer factor used to present it in DIPs.</summary>
public sealed record PixelCanvas
{
    public int Width { get; init; }
    public int Height { get; init; }
    public int Scale { get; init; } = 1;
}

/// <summary>Region of each high-resolution frame that is shown in the pet window.</summary>
public sealed record PixelViewport
{
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
}

/// <summary>On-screen size in DIPs; defaults to the viewport multiplied by <see cref="PixelCanvas.Scale"/>.</summary>
public sealed record PixelDisplay
{
    public int Width { get; init; }
    public int Height { get; init; }
}

/// <summary>One frame rectangle inside a sprite sheet, with how long it stays on screen.</summary>
public sealed record PixelFrame
{
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public int DurationMs { get; init; }
}

/// <summary>A named frame sequence. Non-looping clips may name the clip that follows them.</summary>
public sealed record PixelAnimationClip
{
    public string Sheet { get; init; } = "";
    public bool Loop { get; init; }
    public PixelFrame[] Frames { get; init; } = [];
    public string? Next { get; init; }
}

/// <summary>Settings for the idle-only eye overlay: the clip to play and the random wait range.</summary>
public sealed record PixelBlink
{
    public string Animation { get; init; } = "";
    public int MinDelayMs { get; init; }
    public int MaxDelayMs { get; init; }
}

/// <summary>
/// The data contract behind a pixel pet: frame sheets, named clips, how clips map to pet states,
/// and the two prototype triggers (random blink while idle, and a click gesture).
/// </summary>
public sealed record PixelAnimationManifest
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public int Version { get; init; }
    public PixelCanvas Canvas { get; init; } = new();
    public PixelViewport? Viewport { get; init; }
    public PixelDisplay? Display { get; init; }
    public Dictionary<string, PixelAnimationClip> Animations { get; init; } = [];
    public Dictionary<string, string> StateMap { get; init; } = [];
    public PixelBlink? Blink { get; init; }
    public string? ClickGesture { get; init; }

    public static PixelAnimationManifest Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        PixelAnimationManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<PixelAnimationManifest>(json, JsonOptions);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Pixel animation manifest is not valid JSON: " + error.Message, error);
        }

        if (manifest is null) throw new InvalidDataException("Pixel animation manifest is empty.");
        return Validate(manifest);
    }

    private static PixelAnimationManifest Validate(PixelAnimationManifest manifest)
    {
        if (manifest.Version != 1)
            throw new InvalidDataException($"Unsupported pixel animation manifest version '{manifest.Version}'.");
        if (manifest.Canvas is null || manifest.Canvas.Width is < 1 or > 512 || manifest.Canvas.Height is < 1 or > 512)
            throw new InvalidDataException("Pixel canvas size is invalid.");
        if (manifest.Canvas.Scale is < 1 or > 8)
            throw new InvalidDataException("Pixel canvas scale must be between 1 and 8.");
        if (manifest.Viewport is { } viewport &&
            (viewport.X < 0 || viewport.Y < 0 || viewport.Width <= 0 || viewport.Height <= 0 ||
             viewport.X + viewport.Width > manifest.Canvas.Width || viewport.Y + viewport.Height > manifest.Canvas.Height))
            throw new InvalidDataException("Pixel viewport must be a positive rectangle inside the source canvas.");
        if (manifest.Display is { } display &&
            (display.Width is < 1 or > 4096 || display.Height is < 1 or > 4096))
            throw new InvalidDataException("Pixel display size is invalid.");
        if (manifest.Animations is null || manifest.Animations.Count == 0)
            throw new InvalidDataException("Pixel animation manifest contains no clips.");

        foreach (var (name, clip) in manifest.Animations)
        {
            if (string.IsNullOrWhiteSpace(name) || clip is null)
                throw new InvalidDataException("A pixel animation needs a name and a clip.");
            if (string.IsNullOrWhiteSpace(clip.Sheet) || clip.Sheet != Path.GetFileName(clip.Sheet) ||
                !clip.Sheet.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Clip '{name}' needs a plain PNG sheet file name.");
            if (clip.Frames is null || clip.Frames.Length == 0)
                throw new InvalidDataException($"Clip '{name}' contains no frames.");
            foreach (var frame in clip.Frames)
            {
                if (frame is null || frame.DurationMs <= 0 || frame.DurationMs > 60_000 ||
                    frame.X < 0 || frame.Y < 0 || frame.Width != manifest.Canvas.Width || frame.Height != manifest.Canvas.Height)
                    throw new InvalidDataException($"Clip '{name}' has an invalid frame rectangle or duration.");
            }
            if (clip.Next is not null &&
                (clip.Next == name || !manifest.Animations.ContainsKey(clip.Next)))
                throw new InvalidDataException($"Clip '{name}' points at an unknown next clip '{clip.Next}'.");
        }

        // State names are canonicalised so the animator can look them up case-sensitively.
        var stateMap = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var stateName in Enum.GetNames<PetState>())
        {
            var entry = manifest.StateMap.FirstOrDefault(pair =>
                string.Equals(pair.Key, stateName, StringComparison.OrdinalIgnoreCase));
            if (entry.Key is null || string.IsNullOrWhiteSpace(entry.Value))
                throw new InvalidDataException($"Pixel state map has no clip for '{stateName}'.");
            if (!manifest.Animations.ContainsKey(entry.Value))
                throw new InvalidDataException($"Pixel state '{stateName}' maps to unknown clip '{entry.Value}'.");
            stateMap[stateName] = entry.Value;
        }

        if (manifest.Blink is { } blink)
        {
            if (blink.Animation is null || !manifest.Animations.ContainsKey(blink.Animation))
                throw new InvalidDataException($"Pixel blink clip '{blink.Animation}' does not exist.");
            if (blink.MinDelayMs <= 0 || blink.MaxDelayMs < blink.MinDelayMs || blink.MaxDelayMs > 3_600_000)
                throw new InvalidDataException("Pixel blink delay range is invalid.");
        }

        if (manifest.ClickGesture is not null && !manifest.Animations.ContainsKey(manifest.ClickGesture))
            throw new InvalidDataException($"Click gesture clip '{manifest.ClickGesture}' does not exist.");

        return manifest with
        {
            Animations = new Dictionary<string, PixelAnimationClip>(manifest.Animations, StringComparer.Ordinal),
            StateMap = stateMap
        };
    }
}
