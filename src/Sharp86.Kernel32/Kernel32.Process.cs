using System.Diagnostics;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll: processes and job objects.</summary>
public static partial class Kernel32
{
    [Export]
    public static bool AssignProcessToJobObject(uint job, uint proc) => true;

    [Export]
    public static uint CreateJobObjectA(uint sa, uint name) => E.Handles.Add(new EventObject());

    [Export]
    public static uint CreateJobObjectW(uint sa, uint name) => E.Handles.Add(new EventObject());

    [Export]
    public static bool CreateProcessA(uint app, uint cmd, uint pa, uint ta, bool inherit, uint flags, uint env, uint dir, uint si, uint pi)
    {
        E.Log($"sharp86: CreateProcess(\"{A(app)}\", \"{A(cmd)}\") is not supported.");
        return FailB(ERROR_NOT_SUPPORTED);
    }

    [Export]
    public static bool CreateProcessW(uint app, uint cmd, uint pa, uint ta, bool inherit, uint flags, uint env, uint dir, uint si, uint pi)
    {
        E.Log($"sharp86: CreateProcess(\"{U(app)}\", \"{U(cmd)}\") is not supported.");
        return FailB(ERROR_NOT_SUPPORTED);
    }

    [Export]
    public static void ExitProcess(uint code) => throw new ProcessExitException((int)code);

    [Export]
    public static uint GetCurrentProcess() => 0xFFFFFFFF;

    [Export]
    public static uint GetCurrentProcessId() => E.ProcessId;

    [Export]
    public static bool GetExitCodeProcess(uint h, uint p)
    {
        M.Write32(p, 259);
        return true;
    }

    [Export]
    public static uint GetPriorityClass(uint h) => 0x20;

    [Export]
    public static bool GetProcessAffinityMask(uint h, uint proc, uint sys)
    {
        M.Write32(proc, 1);
        M.Write32(sys, 1);
        return true;
    }

    [Export]
    public static uint GetProcessId(uint h) => E.ProcessId;

    [Export]
    public static bool GetProcessTimes(uint h, uint create, uint exit, uint kernel, uint user)
    {
        var start = Process.GetCurrentProcess().StartTime.ToUniversalTime();
        M.Write64(create, ToFileTime(start));
        M.Write64(exit, 0);
        M.Write64(kernel, 0);
        M.Write64(user, (ulong)Uptime.Elapsed.Ticks);
        return true;
    }

    [Export]
    public static bool IsProcessInJob(uint proc, uint job, uint pResult)
    {
        M.Write32(pResult, 0);
        return true;
    }

    [Export]
    public static bool IsWow64Process(uint h, uint p)
    {
        if (p != 0)
        {
            M.Write32(p, 0);
        }

        return true;
    }

    [Export]
    public static bool K32GetProcessMemoryInfo(uint proc, uint p, uint size)
    {
        M.Fill(p, 0, size);
        M.Write32(p, size);
        return true;
    }

    [Export]
    public static uint OpenProcess(uint access, bool inherit, uint pid) => pid == E.ProcessId ? 0xFFFFFFFF : Fail(ERROR_INVALID_PARAMETER);

    [Export]
    public static bool QueryInformationJobObject(uint job, uint cls, uint info, uint len, uint ret)
    {
        if (info != 0)
        {
            M.Fill(info, 0, len);
        }

        if (ret != 0)
        {
            M.Write32(ret, len);
        }

        return true;
    }

    [Export]
    public static bool SetInformationJobObject(uint job, uint cls, uint info, uint len) => true;

    [Export]
    public static bool SetPriorityClass(uint h, uint c) => true;

    [Export]
    public static bool SetProcessAffinityMask(uint h, uint mask) => true;

    [Export]
    public static bool SetProcessPriorityBoost(uint h, bool b) => true;

    [Export]
    public static bool TerminateProcess(uint hProcess, uint code)
    {
        if (hProcess == 0xFFFFFFFF)
        {
            throw new ProcessExitException((int)code);
        }

        return FailB(ERROR_ACCESS_DENIED);
    }

    [Export]
    public static uint WinExec(uint cmd, uint show) => 2;
}
