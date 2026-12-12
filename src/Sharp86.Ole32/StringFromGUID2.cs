using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Formats a GUID as "{XXXXXXXX-XXXX-…}".</summary>
[Dll("ole32.dll")]
public static class StringFromGUID2
{
    public static int Call(uint guid, uint buf, int max)
    {
        string s = GuidText(ReadGuid(guid));
        if (max < s.Length + 1) return 0;
        M.WriteUtf16(buf, s);
        return s.Length + 1;
    }
}
