using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: environment variables, command line and start-up information.</content>
public static partial class Kernel32
{
    public static uint AllocAnsiCp(string s)
    {
        var b = Emulator.Ansi.GetBytes(s);
        uint a = E.ProcessHeap.Alloc((uint)b.Length + 1);
        M.Write(a, b);
        M.Write8(a + (uint)b.Length, 0);
        return a;
    }

    public static IEnumerable<string> EnvLines() => E.Environment.Select(kv => kv.Key + "=" + kv.Value);

    public static string ExpandEnv(string s) => System.Text.RegularExpressions.Regex.Replace(s, "%([^%]+)%", m => E.Environment.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);

    // ------------------------------------------------------------------ exported functions

    /// <summary>ExpandEnvironmentStringsA, ExpandEnvironmentStringsW: replaces %names% by environment variables.</summary>
    [ExportAnsiAndWide]
    public static uint ExpandEnvironmentStrings(uint src, uint dst, uint size, bool wide)
    {
        string r = ExpandEnv(Utf16OrAnsi(src, wide));
        uint need = (uint)r.Length + 1;
        if (dst != 0 && size >= need)
        {
            WriteString(dst, r, wide);
        }

        return need;
    }

    /// <summary>FreeEnvironmentStringsA, FreeEnvironmentStringsW: releases the result of GetEnvironmentStrings.</summary>
    [ExportAnsiAndWide]
    public static bool FreeEnvironmentStrings(uint p) => E.ProcessHeap.Free(p) || true;

    /// <summary>GetCommandLineA, GetCommandLineW: returns the command line.</summary>
    [ExportAnsiAndWide]
    public static uint GetCommandLine(bool wide)
    {
        string key = wide ? "cmdW" : "cmdA";
        if (!E.State.TryGetValue(key, out var p))
        {
            E.State[key] = p = wide ? E.AllocUtf16(E.CommandLine) : AllocAnsiCp(E.CommandLine);
        }

        return (uint)p;
    }

    [Export]
    public static uint GetEnvironmentStrings() => GetEnvironmentStringsA();

    [Export]
    public static uint GetEnvironmentStringsA()
    {
        var bytes = new List<byte>();
        foreach (var l in EnvLines())
        {
            bytes.AddRange(Emulator.Ansi.GetBytes(l));
            bytes.Add(0);
        }

        bytes.Add(0);
        uint p = E.ProcessHeap.Alloc((uint)bytes.Count);
        M.Write(p, bytes.ToArray());
        return p;
    }

    [Export]
    public static uint GetEnvironmentStringsW()
    {
        var s = string.Concat(EnvLines().Select(l => l + "\0")) + "\0";
        uint p = E.ProcessHeap.Alloc((uint)s.Length * 2);
        M.WriteUtf16(p, s, false);
        return p;
    }

    /// <summary>GetEnvironmentVariableA, GetEnvironmentVariableW: returns an environment variable.</summary>
    [ExportAnsiAndWide]
    public static uint GetEnvironmentVariable(uint name, uint buf, uint size, bool wide) => E.Environment.TryGetValue(Utf16OrAnsi(name, wide), out var v) ? Out(v, buf, size, wide) : Fail(ERROR_ENVVAR_NOT_FOUND);

    /// <summary>GetStartupInfoA, GetStartupInfoW: returns the STARTUPINFO of the process.</summary>
    [ExportAnsiAndWide]
    public static void GetStartupInfo(uint p)
    {
        M.Fill(p, 0, 68);
        M.Write32(p, 68);
    }

    /// <summary>SetEnvironmentVariableA, SetEnvironmentVariableW: sets or deletes an environment variable.</summary>
    [ExportAnsiAndWide]
    public static bool SetEnvironmentVariable(uint name, uint value, bool wide)
    {
        if (value == 0)
        {
            E.Environment.Remove(Utf16OrAnsi(name, wide));
        }
        else
        {
            E.Environment[Utf16OrAnsi(name, wide)] = Utf16OrAnsi(value, wide);
        }

        return true;
    }
}
