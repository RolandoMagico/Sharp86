using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_execv"), Export("_execvp"), Export("_execve"), Export("_execvpe")]
public static class _execv
{
    public static int Call(uint path, uint argv) => ExecUnsupported("_exec(\"" + A(path) + "\")");
}
