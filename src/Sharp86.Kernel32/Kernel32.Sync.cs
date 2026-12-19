using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll: events, mutexes, semaphores and waiting.</summary>
public static partial class Kernel32
{
    public static readonly Dictionary<string, uint> Named = new(StringComparer.Ordinal);

    public static uint NamedObject(string? name, Func<object> create)
    {
        if (name != null && Named.TryGetValue(name, out var h))
        {
            E.LastError = ERROR_ALREADY_EXISTS;
            return h;
        }

        h = E.Handles.Add(create());
        if (name != null)
        {
            Named[name] = h;
        }

        E.LastError = 0;
        return h;
    }

    public static uint FindNamed(string name) => Named.TryGetValue(name, out var h) ? h : Fail(ERROR_FILE_NOT_FOUND);

    public const uint WAIT_OBJECT_0 = 0;
    public const uint WAIT_TIMEOUT = 0x102;
    public const uint WAIT_FAILED = 0xFFFFFFFF;
    public const uint INFINITE = 0xFFFFFFFF;

    public static bool TryAcquire(uint h)
    {
        switch (E.Handles.Get(h))
        {
            case EventObject e:
                if (!e.Signaled)
                {
                    return false;
                }

                if (!e.ManualReset)
                {
                    e.Signaled = false;
                }

                return true;
            case MutexObject m:
                m.Count++;
                return true; // single-threaded: the owner is always the current thread
            case SemaphoreObject s:
                if (s.Count <= 0)
                {
                    return false;
                }

                s.Count--;
                return true;
            case ThreadObject t:
                if (!t.Finished && t.Id != 0 && E.State.ContainsKey("suspended:" + h))
                {
                    RunSuspendedThread(h);
                }

                return true;
            case ProcessObject:
                return true;
            case FileObject:
                return true;
            default:
                return h == 0xFFFFFFFF || h == 0xFFFFFFFE;
        }
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint CreateEventA(uint sa, bool manual, bool initial, uint name) => NamedObject(name == 0 ? null : A(name), () => new EventObject { ManualReset = manual, Signaled = initial });

    [Export]
    public static uint CreateEventExA(uint sa, uint name, uint flags, uint access) => NamedObject(name == 0 ? null : A(name), () => new EventObject { ManualReset = (flags & 1) != 0, Signaled = (flags & 2) != 0 });

    [Export]
    public static uint CreateEventExW(uint sa, uint name, uint flags, uint access) => NamedObject(name == 0 ? null : U(name), () => new EventObject { ManualReset = (flags & 1) != 0, Signaled = (flags & 2) != 0 });

    [Export]
    public static uint CreateEventW(uint sa, bool manual, bool initial, uint name) => NamedObject(name == 0 ? null : U(name), () => new EventObject { ManualReset = manual, Signaled = initial });

    [Export]
    public static uint CreateMutexA(uint sa, bool owner, uint name) => NamedObject(name == 0 ? null : A(name), () => new MutexObject { Count = owner ? 1 : 0 });

    [Export]
    public static uint CreateMutexExW(uint sa, uint name, uint flags, uint access) => NamedObject(name == 0 ? null : U(name), () => new MutexObject { Count = (flags & 1) != 0 ? 1 : 0 });

    [Export]
    public static uint CreateMutexW(uint sa, bool owner, uint name) => NamedObject(name == 0 ? null : U(name), () => new MutexObject { Count = owner ? 1 : 0 });

    [Export]
    public static uint CreateSemaphoreA(uint sa, int init, int max, uint name) => NamedObject(name == 0 ? null : A(name), () => new SemaphoreObject { Count = init, Max = max });

    [Export]
    public static uint CreateSemaphoreExW(uint sa, int init, int max, uint name, uint flags, uint access) => NamedObject(name == 0 ? null : U(name), () => new SemaphoreObject { Count = init, Max = max });

    [Export]
    public static uint CreateSemaphoreW(uint sa, int init, int max, uint name) => NamedObject(name == 0 ? null : U(name), () => new SemaphoreObject { Count = init, Max = max });

    [Export]
    public static uint OpenEventA(uint access, bool inherit, uint name) => FindNamed(A(name));

    [Export]
    public static uint OpenEventW(uint access, bool inherit, uint name) => FindNamed(U(name));

    [Export]
    public static uint OpenMutexA(uint access, bool inherit, uint name) => FindNamed(A(name));

    [Export]
    public static uint OpenMutexW(uint access, bool inherit, uint name) => FindNamed(U(name));

    [Export]
    public static bool PulseEvent(uint h) => ResetEvent(h);

    [Export]
    public static bool ReleaseMutex(uint h)
    {
        if (E.Handles.Get(h) is MutexObject m)
        {
            if (m.Count > 0)
            {
                m.Count--;
            }

            return true;
        }

        return FailB(ERROR_INVALID_HANDLE);
    }

    [Export]
    public static bool ReleaseSemaphore(uint h, int n, uint pPrev)
    {
        if (E.Handles.Get(h) is not SemaphoreObject s)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        if (pPrev != 0)
        {
            M.Write32(pPrev, (uint)s.Count);
        }

        s.Count = Math.Min(s.Max, s.Count + n);
        return true;
    }

    [Export]
    public static bool ResetEvent(uint h)
    {
        if (E.Handles.Get(h) is EventObject e)
        {
            e.Signaled = false;
            return true;
        }

        return FailB(ERROR_INVALID_HANDLE);
    }

    [Export]
    public static bool SetEvent(uint h)
    {
        if (E.Handles.Get(h) is EventObject e)
        {
            e.Signaled = true;
            return true;
        }

        return FailB(ERROR_INVALID_HANDLE);
    }

    [Export]
    public static uint SignalObjectAndWait(uint toSignal, uint toWait, uint ms, bool alertable)
    {
        SetEvent(toSignal);
        return WaitForSingleObject(toWait, ms);
    }

    [Export]
    public static uint WaitForMultipleObjects(uint n, uint handles, bool waitAll, uint ms)
    {
        var hs = Enumerable.Range(0, (int)n).Select(i => M.Read32(handles + ((uint)i * 4))).ToArray();
        if (waitAll)
        {
            foreach (var h in hs)
            {
                if (!TryAcquire(h))
                {
                    if (ms == 0)
                    {
                        return WAIT_TIMEOUT;
                    }

                    return WaitForSingleObject(h, ms) == WAIT_TIMEOUT ? WAIT_TIMEOUT : WAIT_OBJECT_0;
                }
            }

            return WAIT_OBJECT_0;
        }

        for (int i = 0; i < hs.Length; i++)
        {
            if (TryAcquire(hs[i]))
            {
                return WAIT_OBJECT_0 + (uint)i;
            }
        }

        if (E.Async.Active)
        {
            // Asynchronous callbacks (timers, audio) may signal one of the objects while we wait
            int hit = -1;
            E.Async.WaitUntil(
                () =>
                {
                    for (int i = 0; i < hs.Length; i++)
                    {
                        if (TryAcquire(hs[i]))
                        {
                            hit = i;
                            return true;
                        }
                    }

                    return false;
                },
                ms);
            return hit >= 0 ? WAIT_OBJECT_0 + (uint)hit : WAIT_TIMEOUT;
        }

        if (ms == INFINITE)
        {
            E.Log("sharp86: WaitForMultipleObjects(INFINITE) – deadlock.");
            throw new ProcessExitException(-1);
        }

        Sleep(ms);
        return WAIT_TIMEOUT;
    }

    [Export]
    public static uint WaitForMultipleObjectsEx(uint n, uint handles, bool waitAll, uint ms, bool alertable) => WaitForMultipleObjects(n, handles, waitAll, ms);

    [Export]
    public static uint WaitForSingleObject(uint h, uint ms)
    {
        if (TryAcquire(h))
        {
            return WAIT_OBJECT_0;
        }

        if (E.Handles.Get(h) == null)
        {
            return Fail(ERROR_INVALID_HANDLE) | WAIT_FAILED;
        }

        // Asynchronous callbacks (timers, audio) may signal the object while we wait
        if (E.Async.Active)
        {
            return E.Async.WaitUntil(() => TryAcquire(h), ms) ? WAIT_OBJECT_0 : WAIT_TIMEOUT;
        }

        if (ms == INFINITE)
        {
            E.Log($"sharp86: WaitForSingleObject(0x{h:X}, INFINITE) would wait forever (deadlock in the single-threaded emulator).");
            throw new ProcessExitException(-1);
        }

        Sleep(ms);
        return WAIT_TIMEOUT;
    }

    [Export]
    public static uint WaitForSingleObjectEx(uint h, uint ms, bool alertable) => WaitForSingleObject(h, ms);
}
