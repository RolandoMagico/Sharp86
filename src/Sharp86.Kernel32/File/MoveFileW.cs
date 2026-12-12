using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class MoveFileW
{
    public static bool Call(uint a, uint b) => MoveCore(U(a), U(b), 0);
}
