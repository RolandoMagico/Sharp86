using System.Diagnostics;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: message boxes, WinHelp and shutdown.</content>
public static partial class User32
{
    public const int IDOK = 1;
    public const int IDCANCEL = 2;
    public const int IDABORT = 3;
    public const int IDRETRY = 4;
    public const int IDIGNORE = 5;
    public const int IDYES = 6;
    public const int IDNO = 7;

    public static int Show(string text, string caption, uint type)
    {
        E.Console.Flush();
        (string Label, int Id)[] buttons = (type & 0xF) switch
        {
            1 => [("OK", IDOK), ("Cancel", IDCANCEL)],
            2 => [("Cancel", IDABORT), ("Retry", IDRETRY), ("Ignore", IDIGNORE)],
            3 => [("Yes", IDYES), ("No", IDNO), ("Cancel", IDCANCEL)],
            4 => [("Yes", IDYES), ("No", IDNO)],
            5 => [("Retry", IDRETRY), ("Cancel", IDCANCEL)],
            _ => [("OK", IDOK)],
        };
        string icon = (type & 0xF0) switch
        {
            0x10 => "stop",
            0x30 => "caution",
            0x20 or 0x40 => "note",
            _ => "note",
        };
        if (OperatingSystem.IsMacOS() && !E.Options.NoGui)
        {
            static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
            string btnList = string.Join(", ", buttons.Select(b => "\"" + Esc(b.Label) + "\""));
            string script = $"display dialog \"{Esc(text)}\" with title \"{Esc(caption)}\" buttons {{{btnList}}} default button 1 with icon {icon}";
            try
            {
                var psi = new ProcessStartInfo("osascript")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                psi.ArgumentList.Add("-e");
                psi.ArgumentList.Add(script);
                using var p = Process.Start(psi)!;
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                foreach (var (label, id) in buttons)
                    if (output.Contains("button returned:" + label))
                    {
                        return id;
                    }

                return buttons.Any(b => b.Id == IDCANCEL) ? IDCANCEL : buttons[^1].Id; // Esc/cancel
            }
            catch
            { /* fall back to the console */
            }
        }

        E.Console.WriteText(true, $"\n┌─ {caption} ─\n│ {text.Replace("\n", "\n│ ")}\n└─ [{string.Join("] [", buttons.Select(b => b.Label))}]\n");
        if (buttons.Length == 1 || Console.IsInputRedirected)
        {
            return buttons[0].Id;
        }

        E.Console.WriteText(true, "Choice (1-" + buttons.Length + "): ");
        string? line = Console.ReadLine();
        return int.TryParse(line, out int n) && n >= 1 && n <= buttons.Length ? buttons[n - 1].Id : buttons[0].Id;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Restarts or shuts down Windows (e.g. after a setup). Nothing happens, but the call succeeds.</summary>
    [Export]
    public static bool ExitWindowsEx(uint flags, uint reason)
    {
        E.Log("sharp86: the program asked to restart or shut down Windows; ignored.");
        return true;
    }

    [Export]
    public static bool MessageBeep(uint type)
    {
        E.Console.WriteText(false, "\a");
        return true;
    }

    /// <summary>MessageBoxA, MessageBoxW: shows a message box.</summary>
    [ExportAnsiAndWide]
    public static int MessageBox(uint hwnd, uint text, uint caption, uint type, bool wide) => Show(Utf16OrAnsi(text, wide), caption == 0 ? "Error" : Utf16OrAnsi(caption, wide), type);

    /// <summary>MessageBoxExA, MessageBoxExW: shows a message box.</summary>
    [ExportAnsiAndWide]
    public static int MessageBoxEx(uint hwnd, uint text, uint caption, uint type, uint lang, bool wide) => MessageBox(hwnd, text, caption, type, wide);

    /// <summary>MessageBoxIndirectA, MessageBoxIndirectW: shows a message box described by MSGBOXPARAMS.</summary>
    [ExportAnsiAndWide]
    public static int MessageBoxIndirect(uint p, bool wide) => Show(Utf16OrAnsi(M.Read32(p + 12), wide), Utf16OrAnsi(M.Read32(p + 16), wide), M.Read32(p + 20));

    /// <summary>WinHelpA, WinHelpW: opens a WinHelp file (help cannot be shown; the call succeeds).</summary>
    [ExportAnsiAndWide]
    public static bool WinHelp(uint hwnd, uint file, uint command, uint data, bool wide)
    {
        Trace($"WinHelp(\"{ReadText(file, wide)}\", 0x{command:X}) – help files cannot be shown");
        return true;
    }
}
