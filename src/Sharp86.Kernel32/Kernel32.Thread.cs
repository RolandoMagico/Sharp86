using Sharp86.Core;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll: threads, fibers-local and thread-local storage, sleeping.</summary>
public static partial class Kernel32
{
    public const uint TlsSlots = 0xE10;
    public static readonly bool[] TlsUsed = new bool[64];
    public static readonly List<uint> Fls = [];

    // ------------------------------------------------------------------ Threads (sequential)
    public sealed class ThreadExit(uint code) : Exception
    {
        public uint Code { get; } = code;
    }

    public static int ThreadDepth;
    public static uint NextThreadId = 0x3000;

    public static uint StartThread(uint start, uint param, uint flags, uint pId, bool stdcall)
    {
        var t = new ThreadObject
        {
            Id = NextThreadId += 4,
        };
        uint h = E.Handles.Add(t);
        if (pId != 0)
        {
            M.Write32(pId, t.Id);
        }

        E.State["thread:" + h] = (start, param);
        if ((flags & 4) != 0)
        {
            E.State["suspended:" + h] = true;
            return h;
        } // CREATE_SUSPENDED

        RunThread(h);
        return h;
    }

    public static void RunSuspendedThread(uint h)
    {
        E.State.Remove("suspended:" + h);
        RunThread(h);
    }

    public static void RunThread(uint h)
    {
        var t = (ThreadObject)E.Handles.Get(h)!;
        var (start, param) = ((uint, uint))E.State["thread:" + h];
        if (E.Options.Trace)
        {
            E.Log($"[thread] thread 0x{t.Id:X} is executed sequentially (start 0x{start:X8})");
        }

        uint stack = E.Space.Allocate(0, 0x40000, true, 0x04, AddressSpace.MEM_PRIVATE, "thread-stack");
        var saved = (uint[])CPU.R.Clone();
        uint savedEip = CPU.Eip;
        ThreadDepth++;
        try
        {
            t.ExitCode = E.CallGuestOnStack(start, stack + 0x40000 - 16, param);
        }
        catch (ThreadExit te)
        {
            t.ExitCode = te.Code;
        }
        finally
        {
            ThreadDepth--;
            Array.Copy(saved, CPU.R, 8);
            CPU.Eip = savedEip;
            t.Finished = true;
            E.Space.Release(stack);
        }
    }

    public static void EndThreadFromCrt(uint code) => ExitThread(code);

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint CreateThread(uint sa, uint stack, uint start, uint param, uint flags, uint pId) => StartThread(start, param, flags, pId, stdcall: true);

    [Export]
    public static void ExitThread(uint code)
    {
        if (ThreadDepth > 0)
        {
            throw new ThreadExit(code);
        }

        throw new ProcessExitException((int)code);
    }

    [Export]
    public static uint FlsAlloc(uint callback)
    {
        Fls.Add(0);
        return (uint)Fls.Count - 1;
    }

    [Export]
    public static bool FlsFree(uint i) => true;

    [Export]
    public static uint FlsGetValue(uint i)
    {
        E.LastError = 0;
        return i < Fls.Count ? Fls[(int)i] : Fail(ERROR_INVALID_PARAMETER);
    }

    [Export]
    public static bool FlsSetValue(uint i, uint v)
    {
        if (i >= Fls.Count)
        {
            return FailB(ERROR_INVALID_PARAMETER);
        }

        Fls[(int)i] = v;
        return true;
    }

    [Export]
    public static uint GetCurrentThread() => 0xFFFFFFFE;

    [Export]
    public static uint GetCurrentThreadId() => E.ThreadId;

    [Export]
    public static bool GetExitCodeThread(uint h, uint p)
    {
        if (E.Handles.Get(h) is not ThreadObject t)
        {
            M.Write32(p, 259);
            return h == 0xFFFFFFFE;
        }

        M.Write32(p, t.Finished ? t.ExitCode : 259);
        return true;
    }

    [Export]
    public static uint GetThreadDescription(uint h, uint p)
    {
        M.Write32(p, E.AllocUtf16(string.Empty));
        return 0;
    }

    [Export]
    public static uint GetThreadId(uint h) => E.ThreadId;

    [Export]
    public static int GetThreadPriority(uint h) => 0;

    [Export]
    public static bool GetThreadTimes(uint h, uint create, uint exit, uint kernel, uint user) => GetProcessTimes(h, create, exit, kernel, user);

    [Export]
    public static uint OpenThread(uint access, bool inherit, uint id) => 0xFFFFFFFE;

    [Export]
    public static uint QueueUserAPC(uint fn, uint h, uint data)
    {
        E.CallGuest(fn, data);
        return 1;
    }

    [Export]
    public static uint ResumeThread(uint h)
    {
        if (E.State.ContainsKey("suspended:" + h))
        {
            RunSuspendedThread(h);
            return 1;
        }

        return 0;
    }

    [Export]
    public static uint SetThreadAffinityMask(uint h, uint mask) => 1;

    [Export]
    public static uint SetThreadDescription(uint h, uint desc) => 0;

    [Export]
    public static bool SetThreadErrorMode(uint mode, uint old)
    {
        if (old != 0)
        {
            M.Write32(old, 0);
        }

        return true;
    }

    [Export]
    public static uint SetThreadIdealProcessor(uint h, uint p) => 0;

    [Export]
    public static bool SetThreadPriority(uint h, int prio) => true;

    [Export]
    public static bool SetThreadPriorityBoost(uint h, bool b) => true;

    // Delivers multimedia timer and audio callbacks while sleeping
    [Export]
    public static void Sleep(uint ms) => E.Async.Sleep(ms);

    [Export]
    public static uint SleepEx(uint ms, bool alertable)
    {
        Sleep(ms);
        return 0;
    }

    [Export]
    public static uint SuspendThread(uint h) => 0;

    [Export]
    public static bool SwitchToThread() => false;

    [Export]
    public static bool TerminateThread(uint h, uint code) => true;

    [Export]
    public static uint TlsAlloc()
    {
        for (uint i = 0; i < 64; i++)
        {
            if (!TlsUsed[i])
            {
                TlsUsed[i] = true;
                M.Write32(E.TebAddr + TlsSlots + (i * 4), 0);
                return i;
            }
        }

        return 0xFFFFFFFF;
    }

    [Export]
    public static bool TlsFree(uint i)
    {
        if (i < 64)
        {
            TlsUsed[i] = false;
        }

        return i < 64;
    }

    [Export]
    public static uint TlsGetValue(uint i)
    {
        if (i >= 64)
        {
            return Fail(ERROR_INVALID_PARAMETER);
        }

        E.LastError = 0;
        return M.Read32(E.TebAddr + TlsSlots + (i * 4));
    }

    [Export]
    public static bool TlsSetValue(uint i, uint v)
    {
        if (i >= 64)
        {
            return FailB(ERROR_INVALID_PARAMETER);
        }

        M.Write32(E.TebAddr + TlsSlots + (i * 4), v);
        return true;
    }
}
