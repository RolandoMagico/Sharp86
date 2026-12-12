using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Creates a new GUID.</summary>
[Dll("ole32.dll")]
public static class CoCreateGuid
{
    public static uint Call(uint p)
    {
        WriteGuid(p, Guid.NewGuid());
        return S_OK;
    }
}
