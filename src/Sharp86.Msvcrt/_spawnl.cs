using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_spawnl"), Export("_spawnlp")]
public static class _spawnl
{
    public static int Call(int mode, uint path) => ExecUnsupported("_spawn(\"" + A(path) + "\")");
}
