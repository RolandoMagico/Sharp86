using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ResetEvent
{
    public static bool Call(uint h)
    {
        if (E.Handles.Get(h)is EventObject e)
        {
            e.Signaled = false;
            return true;
        }

        return FailB(ERROR_INVALID_HANDLE);
    }
}
