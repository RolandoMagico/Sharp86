using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Formats a CLSID as a string allocated with CoTaskMemAlloc.</summary>
[Dll("ole32.dll")]
public static class StringFromCLSID
{
    public static uint Call(uint clsid, uint pp)
    {
        M.Write32(pp, E.AllocUtf16(GuidText(ReadGuid(clsid))));
        return S_OK;
    }
}
