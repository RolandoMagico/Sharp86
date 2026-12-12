using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetTempFileNameA
{
    public static uint Call(uint path, uint prefix, uint unique, uint buf) => TempName(A(path), A(prefix), unique, buf, false);
}
