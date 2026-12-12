using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _popen
{
    public static uint Call(uint cmd, uint mode)
    {
        ExecUnsupported("_popen(\"" + A(cmd) + "\")");
        return 0;
    }
}
