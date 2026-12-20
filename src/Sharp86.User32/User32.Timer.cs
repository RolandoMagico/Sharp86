using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: timers (SetTimer, WM_TIMER).</content>
public static partial class User32
{
    public static uint SetTimerCore(uint hwnd, uint id, uint ms, uint proc)
    {
        var ui = Ui;
        if (hwnd != 0 && Win(hwnd) == null)
        {
            return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }

        if (hwnd == 0)
        {
            var existing = id != 0 ? ui.Timers.FirstOrDefault(t => t.Hwnd == 0 && t.Id == id) : null;
            if (existing == null)
            {
                id = ui.NextTimerId++;
            }
        }

        ui.Timers.RemoveAll(t => t.Hwnd == hwnd && t.Id == id);
        ui.Timers.Add(new WinTimer { Hwnd = hwnd, Id = id, Proc = proc, Interval = Math.Max(10, ms), Due = Environment.TickCount64 + Math.Max(10, ms) });
        return hwnd == 0 ? id : (id == 0 ? 1 : id);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Stops a timer.</summary>
    [Export]
    public static bool KillTimer(uint hwnd, uint id) => Ui.Timers.RemoveAll(t => t.Hwnd == hwnd && t.Id == id) > 0;

    /// <summary>Starts a timer (tolerance is ignored).</summary>
    [Export]
    public static uint SetCoalescableTimer(uint hwnd, uint id, uint ms, uint proc, uint tolerance) => SetTimerCore(hwnd, id, ms, proc);

    /// <summary>Starts a timer that posts WM_TIMER (or calls a TIMERPROC from DispatchMessage).</summary>
    [Export]
    public static uint SetTimer(uint hwnd, uint id, uint ms, uint proc) => SetTimerCore(hwnd, id, ms, proc);
}
