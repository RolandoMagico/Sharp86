using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Reports whether the DLL can be unloaded (S_FALSE).</summary>
[Dll(Dll)]
public static class DllCanUnloadNow
{
    public static uint Call() => 1;
}
