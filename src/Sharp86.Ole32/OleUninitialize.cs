using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Uninitializes OLE.</summary>
[Dll("ole32.dll")]
public static class OleUninitialize
{
    public static void Call()
    {
        if (InitCount > 0) InitCount--;;
    }
}
