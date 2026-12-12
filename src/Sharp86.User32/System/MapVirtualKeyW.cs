using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Translates virtual-key codes and scan codes (US layout).</summary>
[Dll("user32.dll")]
public static class MapVirtualKeyW
{
    public static uint Call(uint code, uint type)
    {
        switch (type)
        {
            case 0 or 4: return (uint)(ScanCode((int)code) & 0xFF);                     // MAPVK_VK_TO_VSC(_EX)
            case 1 or 3:                                                                 // MAPVK_VSC_TO_VK(_EX)
                for (int vk = 1; vk < 256; vk++) if ((ScanCode(vk) & 0xFF) == code && vk is not (0xA0 or 0xA2 or 0xA4)) return (uint)vk;
                return 0;
            case 2: return code is >= 0x30 and <= 0x39 or >= 0x41 and <= 0x5A ? code : 0; // MAPVK_VK_TO_CHAR
            default: return 0;
        }
    }
}
