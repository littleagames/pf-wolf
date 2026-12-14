namespace PFWolf.Gameplay;

/// <summary>
/// A demo's controls, a frame's worth after another: played back from it by PollControls (or
/// recorded into it), loaded and saved by the demo code (Gameplay/Demos.cs).
/// </summary>
internal sealed class DemoBuffer
{
    internal byte[] DemoData = null!;
    internal int DemoPtr, LastDemoPtr;

    /// <summary>
    /// JAM's format (Blake Stone, game-info demos.format: jam): each frame has a fourth byte, the
    /// tics it ran for, where id's ran every frame for a fixed 4
    /// </summary>
    internal bool Jam;

    /// <summary>Bytes a frame: buttons, turning, walking (and JAM's tics)</summary>
    internal int FrameSize => Jam ? 4 : 3;
}