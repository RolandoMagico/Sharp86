using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Frees a resource (no-op; resources live as long as their module).</summary>
[Dll("kernel32.dll")]
public static class FreeResource
{
    public static bool Call(uint hResData) => false;
}
