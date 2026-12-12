using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Creates an HTTP request handle.</summary>
[Dll("wininet.dll")]
public static class HttpOpenRequestW
{
    public static uint Call(uint connection, uint verb, uint objectName, uint version, uint referrer, uint acceptTypes, uint flags, uint context)
    {
        if (E.Handles.Get(connection) is not InternetHandle c) return Fail(6);
        return NewHandle("request", c.Host);
    }
}
