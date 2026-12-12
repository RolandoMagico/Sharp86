using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the WNDCLASSEX of a registered class.</summary>
[Dll("user32.dll")]
public static class GetClassInfoExA
{
    public static bool Call(uint hInstance, uint name, uint wc) => GetClassInfoCore(name, wc + 4, true, false);
}
