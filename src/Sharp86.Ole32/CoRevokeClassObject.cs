using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Revokes a registered class factory.</summary>
[Dll("ole32.dll")]
public static class CoRevokeClassObject
{
    public static uint Call(uint cookie) => S_OK;
}
