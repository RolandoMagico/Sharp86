using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns which kinds of messages are waiting.</summary>
[Dll("user32.dll")]
public static class GetQueueStatus
{
    public static uint Call(uint flags)
    {
        var ui = Ui;
        uint s = 0;
        if (ui.Posted.Count > 0 || ui.QuitPosted) s |= 0x8;                                         // QS_POSTMESSAGE
        if (ui.Timers.Any(t => t.Due <= Environment.TickCount64)) s |= 0x10;                       // QS_TIMER
        if (AllWindows().Any(w => w.NeedsPaint && ReallyVisible(w))) s |= 0x20;                    // QS_PAINT
        s &= flags;
        return (s << 16) | s;
    }
}
