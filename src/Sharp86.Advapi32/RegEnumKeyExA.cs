using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

/// <summary>Returns the name of a subkey by index.</summary>
[Dll("advapi32.dll")]
public static class RegEnumKeyExA
{
    public static uint Call(uint hKey, uint index, uint buf, uint pLen, uint reserved, uint cls, uint pClsLen, uint lastWrite)
    {
        if (pLen == 0) return ERROR_INVALID_PARAMETER;
        uint r = EnumKey(hKey, index, buf, M.Read32(pLen), false, out int length);
        if (r == 0 || r == ERROR_MORE_DATA) M.Write32(pLen, (uint)length);
        if (r == 0)
        {
            if (pClsLen != 0) M.Write32(pClsLen, 0);
            if (cls != 0) M.Write8(cls, 0);
            if (lastWrite != 0) M.Write64(lastWrite, ToFileTime(DateTime.UtcNow));
        }
        return r;
    }
}
