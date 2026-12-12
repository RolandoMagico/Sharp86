using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_ftime"), Export("_ftime32")]
public static class _ftime
{
    public static void Call(uint p)
    {
        var now = DateTimeOffset.UtcNow;
        M.Write32(p, (uint)now.ToUnixTimeSeconds());
        M.Write16(p + 4, (ushort)now.Millisecond);
        M.Write16(p + 6, (ushort)(short)-TimeZoneInfo.Local.BaseUtcOffset.TotalMinutes);
        M.Write16(p + 8, 0);
    }
}
