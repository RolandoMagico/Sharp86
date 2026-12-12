using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetExitCodeThread
{
    public static bool Call(uint h, uint p)
    {
        if (E.Handles.Get(h)is not ThreadObject t)
        {
            M.Write32(p, 259);
            return h == 0xFFFFFFFE;
        }

        M.Write32(p, t.Finished ? t.ExitCode : 259);
        return true;
    }
}
