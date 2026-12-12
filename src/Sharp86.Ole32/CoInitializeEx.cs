using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Initializes COM for the thread.</summary>
[Dll("ole32.dll")]
public static class CoInitializeEx
{
    public static uint Call(uint reserved, uint model) => InitCount++ == 0 ? S_OK : S_FALSE;
}
