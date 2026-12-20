using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: the clipboard.</content>
public static partial class User32
{
    /// <summary>Gets the clipboard of the process: format → global memory handle.</summary>
    public static Dictionary<uint, uint> Clipboard
    {
        get
        {
            if (!E.State.TryGetValue("user32.clipboard", out var c))
            {
                E.State["user32.clipboard"] = c = new Dictionary<uint, uint>();
            }

            return (Dictionary<uint, uint>)c;
        }
    }

    public static uint RegisteredClipboardFormat(string name)
    {
        var ui = Ui;
        if (!ui.RegisteredMessages.TryGetValue("clipboard:" + name, out uint id))
        {
            ui.RegisteredMessages["clipboard:" + name] = id = ui.NextMessage++;
        }

        return id;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Registers a window for clipboard change notifications.</summary>
    [Export]
    public static bool AddClipboardFormatListener(uint hwnd) => true;

    /// <summary>Closes the clipboard.</summary>
    [Export]
    public static bool CloseClipboard() => true;

    /// <summary>Returns the number of formats on the clipboard.</summary>
    [Export]
    public static int CountClipboardFormats() => Clipboard.Count;

    /// <summary>Empties the clipboard.</summary>
    [Export]
    public static bool EmptyClipboard()
    {
        Clipboard.Clear();
        return true;
    }

    /// <summary>Enumerates the formats on the clipboard.</summary>
    [Export]
    public static uint EnumClipboardFormats(uint format) => Clipboard.Keys.Order().FirstOrDefault(k => k > format);

    /// <summary>Returns clipboard data of a format.</summary>
    [Export]
    public static uint GetClipboardData(uint format) => Clipboard.TryGetValue(format, out uint h) ? h : 0;

    /// <summary>Returns the window that owns the clipboard.</summary>
    [Export]
    public static uint GetClipboardOwner() => 0;

    /// <summary>Returns a number that changes with the clipboard content.</summary>
    [Export]
    public static uint GetClipboardSequenceNumber() => (uint)Clipboard.Count;

    /// <summary>Returns the window that opened the clipboard.</summary>
    [Export]
    public static uint GetOpenClipboardWindow() => 0;

    /// <summary>Checks whether the clipboard holds a format.</summary>
    [Export]
    public static bool IsClipboardFormatAvailable(uint format) => Clipboard.ContainsKey(format);

    /// <summary>Opens the clipboard (a private clipboard of the process).</summary>
    [Export]
    public static bool OpenClipboard(uint hwnd) => true;

    /// <summary>Registers a named clipboard format.</summary>
    [Export]
    public static uint RegisterClipboardFormatA(uint name) => RegisteredClipboardFormat(ReadText(name, false));

    /// <summary>Registers a named clipboard format.</summary>
    [Export]
    public static uint RegisterClipboardFormatW(uint name) => RegisteredClipboardFormat(ReadText(name, true));

    /// <summary>Unregisters a clipboard change listener.</summary>
    [Export]
    public static bool RemoveClipboardFormatListener(uint hwnd) => true;

    /// <summary>Puts data (a global memory handle) on the clipboard.</summary>
    [Export]
    public static uint SetClipboardData(uint format, uint data)
    {
        Clipboard[format] = data;
        return data;
    }
}
