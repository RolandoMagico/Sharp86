using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>comdlg32.dll (common dialogs: cancelled headless).</summary>
[Dll("comdlg32.dll")]
public static partial class Comdlg32
{
    /// <summary>ChooseColorA, ChooseColorW: shows the ChooseColor dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [ExportAnsiAndWide]
    public static bool ChooseColor(uint p) => false;

    /// <summary>ChooseFontA, ChooseFontW: shows the ChooseFont dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [ExportAnsiAndWide]
    public static bool ChooseFont(uint p) => false;

    /// <summary>Returns the error of the last common dialog (0: cancelled by the user).</summary>
    [Export]
    public static uint CommDlgExtendedError() => 0;

    /// <summary>FindTextA, FindTextW: shows the Find dialog (not available headless).</summary>
    [ExportAnsiAndWide]
    public static uint FindText(uint p) => 0;

    /// <summary>GetFileTitleA, GetFileTitleW: returns the file name (without directory) of a path.</summary>
    [ExportAnsiAndWide]
    public static int GetFileTitle(uint file, uint buf, uint size, bool wide)
    {
        string name = Utf16OrAnsi(file, wide).Replace('/', '\\');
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

        WriteString(buf, name, wide);
        return 0;
    }

    /// <summary>GetOpenFileNameA, GetOpenFileNameW: shows the OpenFile dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [ExportAnsiAndWide]
    public static bool GetOpenFileName(uint p) => false;

    /// <summary>GetSaveFileNameA, GetSaveFileNameW: shows the SaveFile dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [ExportAnsiAndWide]
    public static bool GetSaveFileName(uint p) => false;

    /// <summary>PageSetupDlgA, PageSetupDlgW: shows the PageSetupDlg dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [ExportAnsiAndWide]
    public static bool PageSetupDlg(uint p) => false;

    /// <summary>PrintDlgA, PrintDlgW: shows the PrintDlg dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
    [ExportAnsiAndWide]
    public static bool PrintDlg(uint p) => false;

    /// <summary>ReplaceTextA, ReplaceTextW: shows the Replace dialog (not available headless).</summary>
    [ExportAnsiAndWide]
    public static uint ReplaceText(uint p) => 0;
}
