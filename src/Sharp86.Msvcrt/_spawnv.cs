using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_spawnv"), Export("_spawnvp")]
public static class _spawnv
{
    public static int Call(int mode, uint path, uint argv) => ExecUnsupported("_spawn(\"" + A(path) + "\")");
}
