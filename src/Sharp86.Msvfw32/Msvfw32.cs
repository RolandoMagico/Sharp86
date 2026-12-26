using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <summary>msvfw32.dll (Video for Windows): there are no codecs and videos cannot be played.</summary>
[Dll("msvfw32.dll")]
public static class Msvfw32
{
    /// <summary>Describes an installed codec (none).</summary>
    [Export]
    public static bool ICInfo(uint type, uint handler, uint info) => false;

    /// <summary>MCIWndCreateA, MCIWndCreateW: creates a window that plays a video. Fails.</summary>
    [ExportAnsiAndWide]
    [Cdecl]
    public static uint MCIWndCreate(uint parent, uint instance, uint style, uint file, bool wide) => 0;
}
