using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Parses an IID string.</summary>
[Dll("ole32.dll")]
public static class IIDFromString
{
    public static uint Call(uint text, uint iid) => CLSIDFromString.Call(text, iid);
}
