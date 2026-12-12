using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Version.VersionShared;

namespace Sharp86.Version;

/// <summary>Returns a value from a version resource; strings are returned as ANSI.</summary>
[Dll("version.dll")]
public static class VerQueryValueA
{
    public static bool Call(uint block, uint subBlock, uint ppBuffer, uint pLength)
    {
        var r = FindValue(block, A(subBlock));
        if (r == null) return false;
        uint value = r.Value.value;
        if (r.Value.text)
        {
            // ANSI copy in the second half of the buffer (GetFileVersionInfoSize returned twice the size)
            string s = M.ReadUtf16(value, (int)r.Value.length);
            uint size = M.Read16(block);
            value = block + size + (value - block) / 2;
            E.WriteAnsiString(value, s);
        }
        M.Write32(ppBuffer, value);
        if (pLength != 0) M.Write32(pLength, r.Value.length);
        return r.Value.length > 0 || !r.Value.text;
    }
}
