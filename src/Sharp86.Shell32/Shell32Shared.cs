using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using System.Diagnostics;
using System.Security.Cryptography;

namespace Sharp86.Shell32;

/// <summary>Shared state and helpers of the Shell32 implementation (no exports).</summary>
public static partial class Shell32Shared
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
                        cur.Append('"');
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
            res.Add(cur.ToString());
        return res;
    }
}
