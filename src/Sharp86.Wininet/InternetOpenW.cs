using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Opens an internet session (works; connections then fail because there is no network).</summary>
[Dll("wininet.dll")]
public static class InternetOpenW
{
    public static uint Call(uint agent, uint access, uint proxy, uint bypass, uint flags) => NewHandle("session");
}
