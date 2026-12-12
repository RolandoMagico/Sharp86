using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Installs a custom I/O procedure. Not supported, returns NULL.</summary>
[Dll("winmm.dll")]
public static class mmioInstallIOProcA
{
    public static uint Call(uint fcc, uint proc, uint flags) => 0;
}
