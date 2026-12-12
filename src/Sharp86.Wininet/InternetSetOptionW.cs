using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Sets an internet option (accepted).</summary>
[Dll("wininet.dll")]
public static class InternetSetOptionW
{
    public static bool Call(uint handle, uint option, uint buf, uint length) => true;
}
