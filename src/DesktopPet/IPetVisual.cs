using DesktopPet.Core;

namespace DesktopPet;

/// <summary>The small surface PetWindow needs from whichever animation backend is active.</summary>
public interface IPetVisual
{
    PetState State { get; set; }
    bool IsExternalAnimationActive { get; }
    bool IsStateAnimationReady { get; }
    string SourceLabel { get; }
    double DisplayWidth { get; }
    double DisplayHeight { get; }
    void Advance(double seconds);
    void BeginExternalAnimation(string fileName, Action? completed = null);
}
