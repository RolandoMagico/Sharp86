using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ReleaseSemaphore
{
    public static bool Call(uint h, int n, uint pPrev)
    {
        if (E.Handles.Get(h)is not SemaphoreObject s)
            return FailB(ERROR_INVALID_HANDLE);
        if (pPrev != 0)
            M.Write32(pPrev, (uint)s.Count);
        s.Count = Math.Min(s.Max, s.Count + n);
        return true;
    }
}
