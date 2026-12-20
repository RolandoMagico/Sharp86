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

    [Export]
    public static uint ExpandEnvironmentStringsA(uint src, uint dst, uint size)
    {
        string r = ExpandEnv(A(src));
        uint need = (uint)Emulator.Ansi.GetByteCount(r) + 1;
        if (dst != 0 && size >= need)
        {
            OutA(r, dst, size);
        }

        return need;
    }

    [Export]
    public static uint ExpandEnvironmentStringsW(uint src, uint dst, uint size)
    {
        string r = ExpandEnv(U(src));
        uint need = (uint)r.Length + 1;
        if (dst != 0 && size >= need)
        {
            M.WriteUtf16(dst, r);
        }

        return need;
    }

    [Export]
    public static bool FreeEnvironmentStringsA(uint p) => E.ProcessHeap.Free(p) || true;

    [Export]
    public static bool FreeEnvironmentStringsW(uint p) => E.ProcessHeap.Free(p) || true;

    [Export]
    public static uint GetCommandLineA()
    {
        if (!E.State.TryGetValue("cmdA", out var p))
        {
            E.State["cmdA"] = p = AllocAnsiCp(E.CommandLine);
        }

        return (uint)p;
    }

    [Export]
    public static uint GetCommandLineW()
    {
        if (!E.State.TryGetValue("cmdW", out var p))
        {
            E.State["cmdW"] = p = E.AllocUtf16(E.CommandLine);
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

    [Export]
    public static uint GetEnvironmentVariableA(uint name, uint buf, uint size) => E.Environment.TryGetValue(A(name), out var v) ? OutA(v, buf, size) : Fail(ERROR_ENVVAR_NOT_FOUND);

    [Export]
    public static uint GetEnvironmentVariableW(uint name, uint buf, uint size) => E.Environment.TryGetValue(U(name), out var v) ? OutW(v, buf, size) : Fail(ERROR_ENVVAR_NOT_FOUND);

    [Export]
    public static void GetStartupInfoA(uint p)
    {
        M.Fill(p, 0, 68);
        M.Write32(p, 68);
    }

    [Export]
    public static void GetStartupInfoW(uint p)
    {
        M.Fill(p, 0, 68);
        M.Write32(p, 68);
    }

    [Export]
    public static bool SetEnvironmentVariableA(uint name, uint value)
    {
        if (value == 0)
        {
            E.Environment.Remove(A(name));
        }
        else
        {
            E.Environment[A(name)] = A(value);
        }

        return true;
    }

    [Export]
    public static bool SetEnvironmentVariableW(uint name, uint value)
    {
        if (value == 0)
        {
            E.Environment.Remove(U(name));
        }
        else
        {
            E.Environment[U(name)] = U(value);
        }

        return true;
    }
}
