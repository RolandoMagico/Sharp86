using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using System.Diagnostics;
using System.Security.Cryptography;

namespace Sharp86.User32;

/// <summary>Shared state and helpers of the User32 implementation (no exports).</summary>
public static partial class User32Shared
{
    public const int IDOK = 1, IDCANCEL = 2, IDABORT = 3, IDRETRY = 4, IDIGNORE = 5, IDYES = 6, IDNO = 7;
    public static int Show(string text, string caption, uint type)
    {
        E.Console.Flush();
        (string label, int id)[] buttons = (type & 0xF) switch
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
            _ => "note"
        };
        if (OperatingSystem.IsMacOS() && !E.Options.NoGui)
        {
            static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
            string btnList = string.Join(", ", buttons.Select(b => "\"" + Esc(b.label) + "\""));
            string script = $"display dialog \"{Esc(text)}\" with title \"{Esc(caption)}\" buttons {{{btnList}}} default button 1 with icon {icon}";
            try
            {
                var psi = new ProcessStartInfo("osascript")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                psi.ArgumentList.Add("-e");
                psi.ArgumentList.Add(script);
                using var p = Process.Start(psi)!;
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                foreach (var(label, id)in buttons)
                    if (output.Contains("button returned:" + label))
                        return id;
                return buttons.Any(b => b.id == IDCANCEL) ? IDCANCEL : buttons[^1].id; // Esc/cancel
            }
            catch
            { /* fall back to the console */
            }
        }

        E.Console.WriteText(true, $"\n┌─ {caption} ─\n│ {text.Replace("\n", "\n│ ")}\n└─ [{string.Join("] [", buttons.Select(b => b.label))}]\n");
        if (buttons.Length == 1 || Console.IsInputRedirected)
            return buttons[0].id;
        E.Console.WriteText(true, "Choice (1-" + buttons.Length + "): ");
        string? line = Console.ReadLine();
        return int.TryParse(line, out int n) && n >= 1 && n <= buttons.Length ? buttons[n - 1].id : buttons[0].id;
    }

    public static int WsOut(uint buf, string s, bool wide)
    {
        if (s.Length > 1023)
            s = s[..1023];
        if (wide)
            M.WriteUtf16(buf, s);
        else
        {
            M.Write(buf, Latin1.GetBytes(s));
            M.Write8(buf + (uint)s.Length, 0);
        }

        return s.Length;
    }
}
