using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dplayx.dll (DirectPlay, multiplayer games): there are no connections to play over, so multiplayer is not available.</summary>
[Dll("dplayx.dll")]
public static class Dplayx
{
    private const uint DP_OK = 0;
    private const uint DPERR_UNAVAILABLE = 0x887700FA;

    /// <summary>Creates a DirectPlay object. Not available.</summary>
    [Export]
    [Ordinal(1)]
    public static uint DirectPlayCreate(uint guid, uint ppDp, uint outer)
    {
        M.WriteOptional32(ppDp, 0);
        return DPERR_UNAVAILABLE;
    }

    /// <summary>Enumerates the service providers (none).</summary>
    [Export]
    [Ordinal(2)]
    public static uint DirectPlayEnumerateA(uint callback, uint context) => DP_OK;

    /// <summary>Enumerates the service providers (none).</summary>
    [Export]
    [Ordinal(3)]
    public static uint DirectPlayEnumerateW(uint callback, uint context) => DP_OK;

    /// <summary>Creates a lobby object. Not available.</summary>
    [Export]
    [Ordinal(4)]
    public static uint DirectPlayLobbyCreateA(uint guid, uint ppLobby, uint outer, uint data, uint size) => DirectPlayCreate(guid, ppLobby, outer);

    /// <summary>Creates a lobby object. Not available.</summary>
    [Export]
    [Ordinal(5)]
    public static uint DirectPlayLobbyCreateW(uint guid, uint ppLobby, uint outer, uint data, uint size) => DirectPlayCreate(guid, ppLobby, outer);
}
