using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the display adapter (one).</summary>
[Dll("user32.dll")]
public static class EnumDisplayDevicesA
{
    public static bool Call(uint device, uint index, uint dd, uint flags)
    {
        if (index > 0) return false;
        // DISPLAY_DEVICE: cb, DeviceName[32], DeviceString[128], StateFlags, DeviceID[128], DeviceKey[128]
        uint cs = false ? 2u : 1u;
        WriteText(dd + 4, @"\\.\DISPLAY1", 32, false);
        WriteText(dd + 4 + 32 * cs, "Sharp86 Display", 128, false);
        M.Write32(dd + 4 + 160 * cs, 0x5); // ATTACHED_TO_DESKTOP | PRIMARY_DEVICE
        return true;
    }
}
