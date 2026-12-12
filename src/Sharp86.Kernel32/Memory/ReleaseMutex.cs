using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ReleaseMutex
{
    public static bool Call(uint h)
    {
        if (E.Handles.Get(h)is MutexObject m)
        {
            if (m.Count > 0)
                m.Count--;
            return true;
        }

        return FailB(ERROR_INVALID_HANDLE);
    }
}
