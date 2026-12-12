using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class RtlCaptureContext
{
    public static void Call(ApiCall c, uint ctx)
    {
        E.SaveContext(ctx);
        M.Write32(ctx + 0xB8, c.ReturnAddress);
        M.Write32(ctx + 0xC4, c.ArgBase + 4);
    }
}
