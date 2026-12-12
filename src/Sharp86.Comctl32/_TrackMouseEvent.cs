using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Requests mouse leave/hover notifications (no mouse input headless).</summary>
[Dll("comctl32.dll")]
public static class _TrackMouseEvent
{
    public static bool Call(uint p) => true;
}
