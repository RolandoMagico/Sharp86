using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Comctl32;

/// <summary>Common control classes and image lists (no exports).</summary>
public static partial class Comctl32Shared
{
    /// <summary>Window classes of the common controls (registered by InitCommonControls/InitCommonControlsEx).</summary>
    public static readonly string[] ControlClasses =
    [
        "msctls_progress32", "msctls_trackbar32", "msctls_updown32", "msctls_statusbar32", "msctls_hotkey32", "tooltips_class32",
        "SysListView32", "SysTreeView32", "SysTabControl32", "SysHeader32", "ToolbarWindow32", "ReBarWindow32", "ComboBoxEx32",
        "SysAnimate32", "SysDateTimePick32", "SysMonthCal32", "SysIPAddress32", "SysPager", "NativeFontCtl", "SysLink",
    ];

    public static bool Initialize()
    {
        foreach (var c in ControlClasses) Sharp86.User32.User32Shared.RegisterSystemClass(c);
        return true;
    }

    /// <summary>An image list: image size and count (images are not drawn headless).</summary>
    public sealed class ImageList { public int Cx, Cy, Count, Max; public uint Flags, BkColor = 0xFFFFFFFF; }

    public static ImageList? List(uint h) => E.Handles.Get(h) as ImageList;

    public static uint CreateStatus(uint style, string text, uint parent, uint id, bool wide)
    {
        Initialize();
        uint cls = Sharp86.User32.User32Shared.AllocText("msctls_statusbar32", wide), t = Sharp86.User32.User32Shared.AllocText(text, wide);
        try
        {
            var p = Sharp86.User32.User32Shared.Win(parent);
            int w = p?.ClientWidth ?? 640, h = p?.ClientHeight ?? 480;
            return Sharp86.User32.User32Shared.CreateWindowCore(0, cls, t, style | 0x40000000, 0, h - 22, w, 22, parent, id, 0, 0, wide);
        }
        finally { E.ProcessHeap.Free(cls); E.ProcessHeap.Free(t); }
    }
}
