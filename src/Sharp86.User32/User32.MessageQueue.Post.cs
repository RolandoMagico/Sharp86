using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: posting messages to the queue.</content>
public static partial class User32
{
    public static void Post(uint hwnd, uint msg, uint wp, uint lp)
    {
        var ui = Ui;
        ui.Posted.AddLast(new Msg(hwnd, msg, wp, lp, E.TickCount, ui.CursorX, ui.CursorY));
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Puts a message into the queue.</summary>
    [Export]
    public static bool PostMessageA(uint hwnd, uint msg, uint wp, uint lp)
    {
        if (hwnd == HWND_BROADCAST)
        {
            foreach (var t in Ui.TopLevel)
            {
                Post(t.Handle, msg, wp, lp);
            }

            return true;
        }

        if (hwnd != 0 && Win(hwnd) == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        Post(hwnd, msg, wp, lp);
        return true;
    }

    /// <summary>Puts a message into the queue.</summary>
    [Export]
    public static bool PostMessageW(uint hwnd, uint msg, uint wp, uint lp)
    {
        if (hwnd == HWND_BROADCAST)
        {
            foreach (var t in Ui.TopLevel)
            {
                Post(t.Handle, msg, wp, lp);
            }

            return true;
        }

        if (hwnd != 0 && Win(hwnd) == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        Post(hwnd, msg, wp, lp);
        return true;
    }

    /// <summary>Makes the next GetMessage return WM_QUIT (FALSE).</summary>
    [Export]
    public static void PostQuitMessage(int code)
    {
        Ui.QuitPosted = true;
        Ui.QuitCode = (uint)code;
    }

    /// <summary>Puts a message without a window into the queue (there is only one thread).</summary>
    [Export]
    public static bool PostThreadMessageA(uint threadId, uint msg, uint wp, uint lp)
    {
        Post(0, msg, wp, lp);
        return true;
    }

    /// <summary>Puts a message without a window into the queue (there is only one thread).</summary>
    [Export]
    public static bool PostThreadMessageW(uint threadId, uint msg, uint wp, uint lp)
    {
        Post(0, msg, wp, lp);
        return true;
    }
}
