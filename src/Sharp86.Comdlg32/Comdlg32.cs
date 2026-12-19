using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>comdlg32.dll (common dialogs: cancelled headless).</summary>
[Dll("comdlg32.dll")]
public static partial class Comdlg32
{
    /// <summary>Shows the ChooseColor dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool ChooseColorA(uint p) => false;

    /// <summary>Shows the ChooseColor dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool ChooseColorW(uint p) => false;

    /// <summary>Shows the ChooseFont dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool ChooseFontA(uint p) => false;

    /// <summary>Shows the ChooseFont dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool ChooseFontW(uint p) => false;

    /// <summary>Returns the error of the last common dialog (0: cancelled by the user).</summary>
    [Export]
    public static uint CommDlgExtendedError() => 0;

    /// <summary>Shows the Find dialog (not available headless).</summary>
    [Export]
    public static uint FindTextA(uint p) => 0;

    /// <summary>Shows the Find dialog (not available headless).</summary>
    [Export]
    public static uint FindTextW(uint p) => 0;

    /// <summary>Returns the file name (without directory) of a path.</summary>
    [Export]
    public static int GetFileTitleA(uint file, uint buf, uint size)
    {
        string name = A(file).Replace('/', '\\');
        name = name[(name.LastIndexOf('\\') + 1)..];
        name = name[(name.LastIndexOf(':') + 1)..];
        if (name.Length == 0 || name.IndexOfAny(['*', '?', '<', '>', '|']) >= 0)
        {
            return -1;
        }

        if (buf == 0 || size <= (uint)name.Length)
        {
            return name.Length + 1;
        }

        E.WriteAnsiString(buf, name);
        return 0;
    }

    /// <summary>Returns the file name (without directory) of a path.</summary>
    [Export]
    public static int GetFileTitleW(uint file, uint buf, uint size)
    {
        string name = U(file).Replace('/', '\\');
        name = name[(name.LastIndexOf('\\') + 1)..];
        name = name[(name.LastIndexOf(':') + 1)..];
        if (name.Length == 0 || name.IndexOfAny(['*', '?', '<', '>', '|']) >= 0)
        {
            return -1;
        }

        if (buf == 0 || size <= (uint)name.Length)
        {
            return name.Length + 1;
        }

        M.WriteUtf16(buf, name);
        return 0;
    }

    /// <summary>Shows the OpenFile dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool GetOpenFileNameA(uint p) => false;

    /// <summary>Shows the OpenFile dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool GetOpenFileNameW(uint p) => false;

    /// <summary>Shows the SaveFile dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool GetSaveFileNameA(uint p) => false;

    /// <summary>Shows the SaveFile dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool GetSaveFileNameW(uint p) => false;

    /// <summary>Shows the PageSetupDlg dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool PageSetupDlgA(uint p) => false;

    /// <summary>Shows the PageSetupDlg dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool PageSetupDlgW(uint p) => false;

    /// <summary>Shows the PrintDlg dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool PrintDlgA(uint p) => false;

    /// <summary>Shows the PrintDlg dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [Export]
    public static bool PrintDlgW(uint p) => false;

    /// <summary>Shows the Replace dialog (not available headless).</summary>
    [Export]
    public static uint ReplaceTextA(uint p) => 0;

    /// <summary>Shows the Replace dialog (not available headless).</summary>
    [Export]
    public static uint ReplaceTextW(uint p) => 0;
}
