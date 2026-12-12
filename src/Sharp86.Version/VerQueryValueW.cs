using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Version.VersionShared;

namespace Sharp86.Version;

/// <summary>Returns a value from a version resource ("\\", "\\VarFileInfo\\Translation", "\\StringFileInfo\\lang\\Name").</summary>
[Dll("version.dll")]
public static class VerQueryValueW
{
    public static bool Call(uint block, uint subBlock, uint ppBuffer, uint pLength)
    {
        var r = FindValue(block, U(subBlock));
        if (r == null) return false;
        M.Write32(ppBuffer, r.Value.value);
        if (pLength != 0) M.Write32(pLength, r.Value.length);
        return r.Value.length > 0 || !r.Value.text;
    }
}
