using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: critical sections, SRW locks, condition variables, one-time initialization and interlocked operations.</content>
public static partial class Kernel32
{
    [Export]
    public static void AcquireSRWLockExclusive(uint p)
    {
    }

    [Export]
    public static void AcquireSRWLockShared(uint p)
    {
    }

    [Export]
    public static void DeleteCriticalSection(uint cs)
    {
    }

    [Export]
    public static void EnterCriticalSection(uint cs)
    {
        M.Write32(cs + 8, M.Read32(cs + 8) + 1); // RecursionCount
        M.Write32(cs + 12, E.ThreadId); // OwningThread
    }

    [Export]
    public static void InitializeConditionVariable(uint p) => M.Write32(p, 0);

    [Export]
    public static void InitializeCriticalSection(uint cs)
    {
        M.Fill(cs, 0, 24);
        M.Write32(cs + 4, 0xFFFFFFFF);
    }

    [Export]
    public static bool InitializeCriticalSectionAndSpinCount(uint cs, uint spin)
    {
        InitializeCriticalSection(cs);
        return true;
    }

    [Export]
    public static bool InitializeCriticalSectionEx(uint cs, uint spin, uint flags)
    {
        InitializeCriticalSection(cs);
        return true;
    }

    [Export]
    public static void InitializeSListHead(uint p) => M.Write64(p, 0);

    [Export]
    public static void InitializeSRWLock(uint p) => M.Write32(p, 0);

    [Export]
    public static bool InitOnceBeginInitialize(uint once, uint flags, uint pPending, uint ctx)
    {
        bool done = M.Read32(once) == 2;
        M.Write32(pPending, done ? 0u : 1u);
        return true;
    }

    [Export]
    public static bool InitOnceComplete(uint once, uint flags, uint ctx)
    {
        M.Write32(once, 2);
        return true;
    }

    [Export]
    public static bool InitOnceExecuteOnce(uint once, uint fn, uint param, uint ctx)
    {
        if (M.Read32(once) == 2)
        {
            return true;
        }

        uint ok = E.CallGuest(fn, once, param, ctx);
        if (ok != 0)
        {
            M.Write32(once, 2);
        }

        return ok != 0;
    }

    [Export]
    public static void InitOnceInitialize(uint p) => M.Write32(p, 0);

    [Export]
    public static uint InterlockedCompareExchange(uint p, uint exch, uint comp)
    {
        uint o = M.Read32(p);
        if (o == comp)
        {
            M.Write32(p, exch);
        }

        return o;
    }

    [Export]
    public static int InterlockedDecrement(uint p)
    {
        int v = (int)M.Read32(p) - 1;
        M.Write32(p, (uint)v);
        return v;
    }

    [Export]
    public static uint InterlockedExchange(uint p, uint v)
    {
        uint o = M.Read32(p);
        M.Write32(p, v);
        return o;
    }

    [Export]
    public static uint InterlockedExchangeAdd(uint p, uint v)
    {
        uint o = M.Read32(p);
        M.Write32(p, o + v);
        return o;
    }

    [Export]
    public static uint InterlockedFlushSList(uint p)
    {
        uint first = M.Read32(p);
        M.Write64(p, 0);
        return first;
    }

    [Export]
    public static int InterlockedIncrement(uint p)
    {
        int v = (int)M.Read32(p) + 1;
        M.Write32(p, (uint)v);
        return v;
    }

    [Export]
    public static uint InterlockedPopEntrySList(uint head)
    {
        uint first = M.Read32(head);
        if (first == 0)
        {
            return 0;
        }

        M.Write32(head, M.Read32(first));
        M.Write16(head + 4, (ushort)(M.Read16(head + 4) - 1));
        return first;
    }

    [Export]
    public static uint InterlockedPushEntrySList(uint head, uint entry)
    {
        uint first = M.Read32(head);
        M.Write32(entry, first);
        M.Write32(head, entry);
        M.Write16(head + 4, (ushort)(M.Read16(head + 4) + 1));
        return first;
    }

    [Export]
    public static void LeaveCriticalSection(uint cs)
    {
        uint n = M.Read32(cs + 8);
        if (n > 0)
        {
            n--;
        }

        M.Write32(cs + 8, n);
        if (n == 0)
        {
            M.Write32(cs + 12, 0);
        }
    }

    [Export]
    public static uint QueryDepthSList(uint head) => M.Read16(head + 4);

    [Export]
    public static void ReleaseSRWLockExclusive(uint p)
    {
    }

    [Export]
    public static void ReleaseSRWLockShared(uint p)
    {
    }

    [Export]
    public static uint SetCriticalSectionSpinCount(uint cs, uint spin) => 0;

    [Export]
    public static bool SleepConditionVariableCS(uint cv, uint cs, uint ms)
    {
        Sleep(Math.Min(ms, 10));
        return FailB(1460);
    }

    [Export]
    public static bool SleepConditionVariableSRW(uint cv, uint l, uint ms, uint flags)
    {
        Sleep(Math.Min(ms, 10));
        return FailB(1460);
    }

    [Export]
    public static bool TryAcquireSRWLockExclusive(uint p) => true;

    [Export]
    public static bool TryAcquireSRWLockShared(uint p) => true;

    [Export]
    public static bool TryEnterCriticalSection(uint cs)
    {
        EnterCriticalSection(cs);
        return true;
    }

    [Export]
    public static void WakeAllConditionVariable(uint p)
    {
    }

    [Export]
    public static void WakeConditionVariable(uint p)
    {
    }
}
