using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Looks up a string in the global atom table.</summary>
[Dll("kernel32.dll")]
public static class GlobalFindAtomA
{
    public static uint Call(uint name)
    {
        var atom = Atoms(true).Find(AtomArg(name, false));
        if (atom == 0) E.LastError = ERROR_FILE_NOT_FOUND;
        return atom;
    }
}
