using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Creates a connection handle (no data is sent until a request).</summary>
[Dll("wininet.dll")]
public static class InternetConnectA
{
    public static uint Call(uint session, uint server, uint port, uint user, uint password, uint service, uint flags, uint context)
    {
        if (E.Handles.Get(session) is not InternetHandle) return Fail(6);
        return NewHandle("connection", A(server));
    }
}
