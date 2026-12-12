using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class UnlockFileEx
{
    public static bool Call(uint h, uint res, uint lo, uint hi, uint ov) => true;
}
