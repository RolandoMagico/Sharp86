using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Compares two GUIDs.</summary>
[Dll("ole32.dll")]
public static class IsEqualGUID
{
    public static bool Call(uint a, uint b) => ReadGuid(a) == ReadGuid(b);
}
