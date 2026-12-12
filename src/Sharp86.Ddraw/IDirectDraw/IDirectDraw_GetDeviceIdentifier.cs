using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Returns the name of the display driver.</summary>
[Dll(Dll), ComMethod("IDirectDraw4", "GetDeviceIdentifier"), ComMethod("IDirectDraw7", "GetDeviceIdentifier")]
public static class IDirectDraw_GetDeviceIdentifier
{
    public static uint Call(uint self, uint id, uint flags)
    {
        // DDDEVICEIDENTIFIER(2): szDriver[512], szDescription[512], liDriverVersion, dwVendorId, dwDeviceId, dwSubSysId, dwRevision, guidDeviceIdentifier [, dwWHQLLevel]
        M.Fill(id, 0, VersionOf(self) == 7 ? 1072u : 1068u);
        E.WriteAnsiString(id, "sharp86.drv");
        E.WriteAnsiString(id + 512, "Sharp86 Display Adapter");
        M.Write64(id + 1024, 0x0006000E00000001);
        ComRegistry.WriteGuid(id + 1048, DeviceGuid);
        return DD_OK;
    }
}
