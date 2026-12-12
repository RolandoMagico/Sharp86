using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Uninitializes COM for the thread.</summary>
[Dll("ole32.dll")]
public static class CoUninitialize
{
    public static void Call()
    {
        if (InitCount > 0) InitCount--;;
    }
}
