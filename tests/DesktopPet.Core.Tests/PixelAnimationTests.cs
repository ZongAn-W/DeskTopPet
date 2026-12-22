using System.Text.Json;
using DesktopPet.Core;

namespace DesktopPet.Core.Tests;

public sealed class PixelAnimationTests
{
    private const string ValidJson = """
    {
      "version": 1,
      "canvas": { "width": 4, "height": 4, "scale": 2 },
      "animations": {
        "idle": {
          "sheet": "sheet.png", "loop": true,
          "frames": [
            { "x": 0, "y": 0, "width": 4, "height": 4, "durationMs": 100 },
            { "x": 4, "y": 0, "width": 4, "height": 4, "durationMs": 100 },
            { "x": 8, "y": 0, "width": 4, "height": 4, "durationMs": 100 }
          ]
        },
        "blink": {
          "sheet": "sheet.png", "loop": false,
          "frames": [
            { "x": 12, "y": 0, "width": 4, "height": 4, "durationMs": 50 },
            { "x": 16, "y": 0, "width": 4, "height": 4, "durationMs": 70 }
          ]
        },
        "walk_right": {
          "sheet": "sheet.png", "loop": true,
          "frames": [
            { "x": 0, "y": 4, "width": 4, "height": 4, "durationMs": 80 },
            { "x": 4, "y": 4, "width": 4, "height": 4, "durationMs": 80 }
          ]
        },
        "wave": {
          "sheet": "sheet.png", "loop": false, "next": "idle",
          "frames": [
            { "x": 8, "y": 4, "width": 4, "height": 4, "durationMs": 200 },
            { "x": 12, "y": 4, "width": 4, "height": 4, "durationMs": 300 }
          ]
        },
        "hold": {
          "sheet": "sheet.png", "loop": false,
          "frames": [
            { "x": 0, "y": 8, "width": 4, "height": 4, "durationMs": 40 },
            { "x": 4, "y": 8, "width": 4, "height": 4, "durationMs": 60 }
          ]
        }
      },
      "stateMap": {
        "Idle": "idle", "WalkingLeft": "idle", "WalkingRight": "walk_right",
        "Responding": "idle", "Sleeping": "idle", "Dragging": "idle", "Sighing": "idle",
        "TurningLeft": "idle", "WalkStarting": "idle", "WalkStopping": "idle",
        "TurningBack": "idle", "TurningRight": "idle", "StandingRight": "idle"
      },
      "blink": { "animation": "blink", "minDelayMs": 1000, "maxDelayMs": 1000 },
      "clickGesture": "wave"
    }
    """;

    [Fact]
    public void Manifest_parses_clips_state_map_and_triggers()
    {
        var manifest = PixelAnimationManifest.Parse(ValidJson);

        Assert.Equal(1, manifest.Version);
        Assert.Equal((4, 4, 2), (manifest.Canvas.Width, manifest.Canvas.Height, manifest.Canvas.Scale));
        Assert.Equal(5, manifest.Animations.Count);
        Assert.Equal(new[] { 100, 100, 100 }, manifest.Animations["idle"].Frames.Select(frame => frame.DurationMs));
        Assert.Equal("idle", manifest.Animations["wave"].Next);
        Assert.Equal("walk_right", manifest.StateMap[nameof(PetState.WalkingRight)]);
        Assert.Equal("idle", manifest.StateMap[nameof(PetState.Sleeping)]);
        Assert.Equal("blink", manifest.Blink?.Animation);
        Assert.Equal("wave", manifest.ClickGesture);
    }

    [Fact]
    public void Manifest_rejects_malformed_or_inconsistent_definitions()
    {
        var valid = PixelAnimationManifest.Parse(ValidJson);

        Assert.Throws<InvalidDataException>(() => PixelAnimationManifest.Parse("{"));
        Assert.Throws<InvalidDataException>(() =>
            PixelAnimationManifest.Parse(JsonSerializer.Serialize(valid with { Version = 2 })));
        Assert.Throws<InvalidDataException>(() =>
            PixelAnimationManifest.Parse(JsonSerializer.Serialize(valid with { Canvas = valid.Canvas with { Scale = 0 } })));

        var missingState = new Dictionary<string, string>(valid.StateMap);
        missingState.Remove(nameof(PetState.Sleeping));
        Assert.Throws<InvalidDataException>(() =>
            PixelAnimationManifest.Parse(JsonSerializer.Serialize(valid with { StateMap = missingState })));

        var brokenNext = new Dictionary<string, PixelAnimationClip>(valid.Animations);
        brokenNext["wave"] = brokenNext["wave"] with { Next = "does-not-exist" };
        Assert.Throws<InvalidDataException>(() =>
            PixelAnimationManifest.Parse(JsonSerializer.Serialize(valid with { Animations = brokenNext })));

        var escapedSheet = new Dictionary<string, PixelAnimationClip>(valid.Animations);
        escapedSheet["idle"] = escapedSheet["idle"] with { Sheet = "../sheet.png" };
        Assert.Throws<InvalidDataException>(() =>
            PixelAnimationManifest.Parse(JsonSerializer.Serialize(valid with { Animations = escapedSheet })));

        var zeroDuration = new Dictionary<string, PixelAnimationClip>(valid.Animations);
        var idleFrames = (PixelFrame[])zeroDuration["idle"].Frames.Clone();
        idleFrames[1] = idleFrames[1] with { DurationMs = 0 };
        zeroDuration["idle"] = zeroDuration["idle"] with { Frames = idleFrames };
        Assert.Throws<InvalidDataException>(() =>
            PixelAnimationManifest.Parse(JsonSerializer.Serialize(valid with { Animations = zeroDuration })));
    }

    [Fact]
    public void Manifest_accepts_a_source_viewport_with_a_smaller_display_and_rejects_bad_bounds()
    {
        var valid = PixelAnimationManifest.Parse(ValidJson);
        Assert.Null(valid.Viewport);
        Assert.Null(valid.Display);

        var highResolution = valid with
        {
            Viewport = new PixelViewport { X = 1, Y = 1, Width = 2, Height = 2 },
            Display = new PixelDisplay { Width = 8, Height = 8 }
        };
        var parsed = PixelAnimationManifest.Parse(JsonSerializer.Serialize(highResolution));
        Assert.Equal((1, 1, 2, 2), (parsed.Viewport!.X, parsed.Viewport.Y, parsed.Viewport.Width, parsed.Viewport.Height));
        Assert.Equal((8, 8), (parsed.Display!.Width, parsed.Display.Height));

        Assert.Throws<InvalidDataException>(() => PixelAnimationManifest.Parse(JsonSerializer.Serialize(valid with
        {
            Viewport = new PixelViewport { X = 3, Y = 0, Width = 2, Height = 2 }
        })));
        Assert.Throws<InvalidDataException>(() => PixelAnimationManifest.Parse(JsonSerializer.Serialize(valid with
        {
            Display = new PixelDisplay { Width = 0, Height = 8 }
        })));
    }

    [Fact]
    public void Idle_uses_each_frames_own_duration_and_loops()
    {
        var animator = CreateAnimator();
        Assert.Equal(("idle", 0), (animator.BaseAnimation, animator.BaseFrameIndex));

        animator.Advance(0.11);
        Assert.Equal(1, animator.BaseFrameIndex);
        animator.Advance(0.15);
        Assert.Equal(2, animator.BaseFrameIndex);
        animator.Advance(0.05);
        Assert.Equal(0, animator.BaseFrameIndex);
        Assert.Equal(0, animator.OverlayFrameIndex);
    }

    [Fact]
    public void State_changes_select_clips_and_reset_only_when_the_state_is_new()
    {
        var animator = CreateAnimator();
        animator.Advance(0.11);
        Assert.Equal(1, animator.BaseFrameIndex);

        animator.SetState(PetState.WalkingRight);
        Assert.Equal("walk_right", animator.BaseAnimation);
        Assert.Equal(0, animator.BaseFrameIndex);

        animator.Advance(0.081);
        Assert.Equal(1, animator.BaseFrameIndex);
        animator.SetState(PetState.WalkingRight);
        Assert.Equal(1, animator.BaseFrameIndex);

        animator.Advance(0.08);
        Assert.Equal(0, animator.BaseFrameIndex);
        animator.SetState(PetState.WalkingLeft);
        Assert.Equal("idle", animator.BaseAnimation);
        animator.SetState(PetState.Sleeping);
        Assert.Equal("idle", animator.BaseAnimation);
        Assert.Equal(0, animator.BaseFrameIndex);
    }

    [Fact]
    public void Idle_blinks_in_with_an_overlay_on_the_configured_schedule()
    {
        var animator = CreateAnimator();
        animator.Advance(0.999);
        Assert.Null(animator.OverlayAnimation);

        animator.Advance(0.002);
        Assert.Equal("blink", animator.OverlayAnimation);
        Assert.Equal(0, animator.OverlayFrameIndex);
        Assert.Equal(1, animator.BaseFrameIndex); // the base clip kept running underneath

        animator.Advance(0.049);
        Assert.Equal(0, animator.OverlayFrameIndex);
        animator.Advance(0.002);
        Assert.Equal(1, animator.OverlayFrameIndex);
        animator.Advance(0.069);
        Assert.Null(animator.OverlayAnimation);

        animator.Advance(0.999);
        Assert.Null(animator.OverlayAnimation);
        animator.Advance(0.002);
        Assert.Equal("blink", animator.OverlayAnimation);
        Assert.Equal(0, animator.OverlayFrameIndex);
    }

    [Fact]
    public void Blink_does_not_run_in_other_states_even_when_they_map_to_idle()
    {
        var animator = CreateAnimator();
        animator.SetState(PetState.Sleeping);
        animator.Advance(10);
        Assert.Equal("idle", animator.BaseAnimation);
        Assert.Null(animator.OverlayAnimation);

        animator.SetState(PetState.Idle);
        animator.Advance(1.002);
        Assert.Equal("blink", animator.OverlayAnimation);
    }

    [Fact]
    public void Click_gesture_plays_once_returns_to_idle_and_then_resumes_blinking()
    {
        var animator = CreateAnimator();

        Assert.True(animator.TriggerClickGesture());
        Assert.Equal("wave", animator.BaseAnimation);
        Assert.Equal(0, animator.BaseFrameIndex);
        animator.Advance(0.199);
        Assert.Equal(0, animator.BaseFrameIndex);
        animator.Advance(0.002);
        Assert.Equal(1, animator.BaseFrameIndex);
        animator.Advance(0.299);
        Assert.Equal(("idle", 0), (animator.BaseAnimation, animator.BaseFrameIndex));
        Assert.False(animator.BaseFinished);
        Assert.Null(animator.OverlayAnimation);

        animator.Advance(0.999);
        Assert.Null(animator.OverlayAnimation);
        animator.Advance(0.002);
        Assert.Equal("blink", animator.OverlayAnimation);
    }

    [Fact]
    public void Gesture_can_restart_and_unknown_gestures_are_ignored()
    {
        var animator = CreateAnimator();
        Assert.True(animator.TriggerClickGesture());
        animator.Advance(0.25);
        Assert.Equal(1, animator.BaseFrameIndex);

        Assert.True(animator.TriggerClickGesture());
        Assert.Equal(0, animator.BaseFrameIndex);
        Assert.False(animator.TriggerGesture("missing"));
        Assert.Equal("wave", animator.BaseAnimation);

        animator.Advance(5);
        Assert.Equal("idle", animator.BaseAnimation);
    }

    [Fact]
    public void A_non_looping_clip_without_a_successor_holds_its_last_frame()
    {
        var animator = CreateAnimator();
        Assert.True(animator.TriggerGesture("hold"));
        animator.Advance(0.041);
        Assert.Equal(1, animator.BaseFrameIndex);
        Assert.False(animator.BaseFinished);

        animator.Advance(0.1);
        Assert.True(animator.BaseFinished);
        Assert.Equal(1, animator.BaseFrameIndex);
        animator.Advance(10);
        Assert.Equal("hold", animator.BaseAnimation);
        Assert.Equal(1, animator.BaseFrameIndex);
    }

    private static PixelPetAnimator CreateAnimator() =>
        new(PixelAnimationManifest.Parse(ValidJson), new Random(12345));
}
