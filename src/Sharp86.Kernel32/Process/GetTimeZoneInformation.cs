using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetTimeZoneInformation
{
    public static uint Call(uint p)
    {
        M.Fill(p, 0, 172);
        var tz = TimeZoneInfo.Local;
        var off = tz.GetUtcOffset(DateTime.Now) - (tz.IsDaylightSavingTime(DateTime.Now) ? TimeSpan.FromHours(1) : TimeSpan.Zero);
        M.Write32(p, (uint)(int)-off.TotalMinutes);
        M.WriteUtf16(p + 4, tz.StandardName.Length > 31 ? tz.StandardName[..31] : tz.StandardName);
        M.WriteUtf16(p + 88, tz.DaylightName.Length > 31 ? tz.DaylightName[..31] : tz.DaylightName);
        if (tz.SupportsDaylightSavingTime)
        {
            M.Write32(p + 168, unchecked((uint)-60));
            return tz.IsDaylightSavingTime(DateTime.Now) ? 2u : 1u;
        }

        return 0;
    }
}
