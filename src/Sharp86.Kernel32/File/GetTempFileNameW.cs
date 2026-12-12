using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetTempFileNameW
{
    public static uint Call(uint path, uint prefix, uint unique, uint buf) => TempName(U(path), U(prefix), unique, buf, true);
}
