using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_wexecv"), Export("_wexecvp")]
public static class _wexecv
{
    public static int Call(uint path, uint argv) => ExecUnsupported("_wexec(\"" + U(path) + "\")");
}
