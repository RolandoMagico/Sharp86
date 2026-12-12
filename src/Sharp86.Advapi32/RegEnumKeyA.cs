using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

/// <summary>Returns the name of a subkey by index.</summary>
[Dll("advapi32.dll")]
public static class RegEnumKeyA
{
    public static uint Call(uint hKey, uint index, uint buf, uint size) => EnumKey(hKey, index, buf, size, false, out _);
}
