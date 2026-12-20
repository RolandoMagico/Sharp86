using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>shell32.dll.</summary>
[Dll("shell32.dll")]
public static partial class Shell32
{
    public static string FolderFor(uint csidl) => (csidl & 0xFF) switch
    {
        0x05 or 0x0C => E.Paths.ToWin(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)), // My Documents
        0x10 => E.Paths.ToWin(Environment.GetFolderPath(Environment.SpecialFolder.Desktop)),
        0x1A or 0x23 => @"C:\users\public\AppData\Roaming",
        0x1C => @"C:\users\public\AppData\Local",
        0x24 => @"C:\windows",
        0x25 or 0x29 => @"C:\windows\system32",
        0x26 or 0x2A => @"C:\Program Files",
        0x28 => E.Paths.ToWin(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
        _ => @"C:\users\public",
    };

    public static void EnsureExists(string win)
    {
        try
        {
            Directory.CreateDirectory(E.Paths.ToHost(win));
        }
        catch
        {
        }
    }

    public static List<string> SplitCommandLine(string s)
    {
        var res = new List<string>();
        var cur = new System.Text.StringBuilder();
        bool inQ = false, any = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '\\')
            {
                int n = 0;
                while (i < s.Length && s[i] == '\\')
                {
                    n++;
                    i++;
                }

                if (i < s.Length && s[i] == '"')
                {
                    cur.Append('\\', n / 2);
                    if (n % 2 == 1)
                    {
                        cur.Append('"');
                    }
                    else
                    {
                        inQ = !inQ;
                    }

                    any = true;
                }
                else
                {
                    cur.Append('\\', n);
                    i--;
                }

                continue;
            }

            if (c == '"')
            {
                inQ = !inQ;
                any = true;
                continue;
            }

            if (!inQ && (c == ' ' || c == '\t'))
            {
                if (cur.Length > 0 || any)
                {
                    res.Add(cur.ToString());
                    cur.Clear();
                    any = false;
                }

                continue;
            }

            cur.Append(c);
        }

        if (cur.Length > 0 || any)
        {
            res.Add(cur.ToString());
        }

        return res;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint CommandLineToArgvW(uint cmd, uint pArgc)
    {
        var args = SplitCommandLine(U(cmd));
        uint arr = E.ProcessHeap.Alloc((uint)(args.Count + 1) * 4, true);
        for (int i = 0; i < args.Count; i++)
        {
            M.Write32(arr + ((uint)i * 4), E.AllocUtf16(args[i]));
        }

        M.Write32(pArgc, (uint)args.Count);
        return arr;
    }

    [Export]
    public static uint ShellExecuteA(uint hwnd, uint op, uint file, uint parms, uint dir, int show)
    {
        E.Log($"sharp86: ShellExecute(\"{A(file)}\") is not supported.");
        return 2;
    }

    [Export]
    public static uint ShellExecuteW(uint hwnd, uint op, uint file, uint parms, uint dir, int show)
    {
        E.Log($"sharp86: ShellExecute(\"{U(file)}\") is not supported.");
        return 2;
    }

    [Export]
    public static uint SHGetFolderPathA(uint hwnd, uint csidl, uint token, uint flags, uint path)
    {
        string f = FolderFor(csidl);
        EnsureExists(f);
        E.WriteAnsiString(path, f);
        return 0;
    }

    [Export]
    public static uint SHGetFolderPathW(uint hwnd, uint csidl, uint token, uint flags, uint path)
    {
        string f = FolderFor(csidl);
        EnsureExists(f);
        M.WriteUtf16(path, f);
        return 0;
    }

    [Export]
    public static bool SHGetSpecialFolderPathA(uint hwnd, uint path, uint csidl, bool create) => SHGetFolderPathA(hwnd, csidl, 0, 0, path) == 0;

    [Export]
    public static bool SHGetSpecialFolderPathW(uint hwnd, uint path, uint csidl, bool create) => SHGetFolderPathW(hwnd, csidl, 0, 0, path) == 0;
}
