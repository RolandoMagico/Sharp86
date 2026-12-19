using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: starting and ending processes, signals and exit handlers.</content>
public static partial class Msvcrt
{
    public static int ExecUnsupported(string what)
    {
        E.Log($"sharp86: {what} – starting other programs is not supported.");
        SetErrno(2);
        return -1;
    }

    public static readonly Dictionary<uint, List<uint>> OnExitTables = new();
    public static readonly Dictionary<int, uint> Signals = new();

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static void abort()
    {
        E.Console.Flush();
        E.Console.WriteText(true, "\nabnormal program termination\n");
        throw new ProcessExitException(3);
    }

    // atexit / onexit
    [Export]
    public static int atexit(uint fn)
    {
        E.AtExit.Add(fn);
        return 0;
    }

    [Export]
    public static int at_quick_exit(uint fn) => 0;

    [Export]
    public static void exit(int code)
    {
        E.RunAtExit();
        foreach (var t in OnExitTables.Keys.ToList())
        {
            _execute_onexit_table(t);
        }

        fflush(0);
        throw new ProcessExitException(code);
    }

    [Export]
    public static void quick_exit(int code) => _exit(code);

    [Export]
    public static int raise(int sig)
    {
        uint h = Signals.GetValueOrDefault(sig);
        if (h > 1)
        {
            Signals[sig] = 0;
            E.CallGuest(h, (uint)sig);
            return 0;
        }

        if (h == 1)
        {
            return 0; // SIG_IGN
        }

        if (sig == 22)
        {
            abort();
        }

        throw new ProcessExitException(3);
    }

    [Export]
    public static uint signal(int sig, uint handler)
    {
        uint old = Signals.GetValueOrDefault(sig);
        Signals[sig] = handler;
        return old;
    }

    [Export]
    public static int system(uint cmd)
    {
        if (cmd == 0)
        {
            return 1;
        }

        string c = A(cmd).Trim();
        E.Console.Flush();
        switch (c.ToLowerInvariant())
        {
            case "cls":
                if (!Console.IsOutputRedirected)
                {
                    E.Console.WriteText(false, "\u001b[2J\u001b[H");
                }

                return 0;
            case "pause":
                E.Console.WriteText(false, "Press any key to continue . . . ");
                E.Console.Flush();
                if (!Console.IsInputRedirected)
                {
                    Console.ReadKey(true);
                }
                else
                {
                    Console.In.Read();
                }

                E.Console.WriteText(false, "\n");
                return 0;
        }

        if (c.StartsWith("echo ", StringComparison.OrdinalIgnoreCase))
        {
            E.Console.WriteText(false, c[5..] + "\n");
            return 0;
        }

        if (c.StartsWith("title ", StringComparison.OrdinalIgnoreCase) || c.StartsWith("color ", StringComparison.OrdinalIgnoreCase) || c.StartsWith("chcp", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        E.Log($"sharp86: system(\"{c}\") – Windows commands are not executed.");
        SetErrno(2);
        return -1;
    }

    [Export]
    public static void _amsg_exit(int n)
    {
        E.Console.WriteText(true, $"\nruntime error R60{n:00}\n");
        throw new ProcessExitException(255);
    }

    [Export]
    public static void _cexit()
    {
        E.RunAtExit();
        foreach (var t in OnExitTables.Keys.ToList())
        {
            _execute_onexit_table(t);
        }

        fflush(0);
    }

    [Export]
    public static int _crt_atexit(uint fn)
    {
        E.AtExit.Add(fn);
        return 0;
    }

    [Export]
    public static int _crt_at_quick_exit(uint fn) => 0;

    [Export]
    public static int _cwait(uint status, uint pid, int action) => -1;

    [Export]
    public static void _c_exit() => fflush(0);

    [Export]
    public static int _execute_onexit_table(uint t)
    {
        if (!OnExitTables.Remove(t, out var l))
        {
            return 0;
        }

        for (int i = l.Count - 1; i >= 0; i--)
        {
            E.CallGuest(l[i]);
        }

        return 0;
    }

    [Export("_execv")]
    [Export("_execvp")]
    [Export("_execve")]
    [Export("_execvpe")]
    public static int _execv(uint path, uint argv) => ExecUnsupported("_exec(\"" + A(path) + "\")");

    [Export("_exit")]
    [Export("_Exit")]
    public static void _exit(int code)
    {
        fflush(0);
        throw new ProcessExitException(code);
    }

    [Export]
    public static int _getpid() => (int)E.ProcessId;

    [Export]
    public static int _initialize_onexit_table(uint t)
    {
        M.Fill(t, 0, 12);
        OnExitTables[t] = [];
        return 0;
    }

    [Export]
    public static uint _onexit(uint fn)
    {
        E.AtExit.Add(fn);
        return fn;
    }

    [Export]
    public static int _pclose(uint f) => -1;

    [Export]
    public static uint _popen(uint cmd, uint mode)
    {
        ExecUnsupported("_popen(\"" + A(cmd) + "\")");
        return 0;
    }

    [Export]
    public static int _register_onexit_function(uint t, uint fn)
    {
        if (!OnExitTables.TryGetValue(t, out var l))
        {
            OnExitTables[t] = l = [];
        }

        l.Add(fn);
        return 0;
    }

    [Export]
    public static void _register_thread_local_exe_atexit_callback(uint fn)
    {
    }

    [Export]
    public static uint _set_abort_behavior(uint flags, uint mask) => 0;

    [Export("_spawnl")]
    [Export("_spawnlp")]
    public static int _spawnl(int mode, uint path) => ExecUnsupported("_spawn(\"" + A(path) + "\")");

    [Export("_spawnv")]
    [Export("_spawnvp")]
    public static int _spawnv(int mode, uint path, uint argv) => ExecUnsupported("_spawn(\"" + A(path) + "\")");

    [Export("_wexecv")]
    [Export("_wexecvp")]
    public static int _wexecv(uint path, uint argv) => ExecUnsupported("_wexec(\"" + U(path) + "\")");

    [Export]
    public static uint _wsystem(uint cmd) => (uint)system(cmd == 0 ? 0 : Kernel32.AllocAnsiCp(U(cmd)));

    [Export]
    public static uint __dllonexit(uint fn, uint pBegin, uint pEnd)
    {
        E.AtExit.Add(fn);
        return fn;
    }
}
