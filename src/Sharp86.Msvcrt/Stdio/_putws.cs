using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _putws
{
    public static int Call(uint s) => WriteString(StdoutFile, U(s) + "\n", true) >= 0 ? 0 : -1;
}
