using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WaitForMultipleObjectsEx
{
    public static uint Call(uint n, uint handles, bool waitAll, uint ms, bool alertable) => WaitForMultipleObjects.Call(n, handles, waitAll, ms);
}
