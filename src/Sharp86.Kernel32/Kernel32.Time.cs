using System.Diagnostics;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll: clocks, dates and time zones.</summary>
public static partial class Kernel32
{
    public static readonly Stopwatch Uptime = Stopwatch.StartNew();
    public static readonly long BootTicks = Environment.TickCount64;

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int CompareFileTime(uint a, uint b) => M.Read64(a).CompareTo(M.Read64(b)) switch
    {
        < 0 => -1,
        > 0 => 1,
        _ => 0,
    };

    [Export]
    public static bool DosDateTimeToFileTime(uint date, uint time, uint ft)
    {
        date &= 0xFFFF;
        time &= 0xFFFF;
        var t = new DateTime(1980 + (int)(date >> 9), Math.Max(1, (int)((date >> 5) & 15)), Math.Max(1, (int)(date & 31)), (int)(time >> 11), (int)((time >> 5) & 63), (int)(time & 31) * 2, DateTimeKind.Utc);
        M.Write64(ft, ToFileTime(t));
        return true;
    }

    [Export]
    public static bool FileTimeToDosDateTime(uint ft, uint pDate, uint pTime)
    {
        var t = FromFileTime(M.Read64(ft));
        M.Write16(pDate, (ushort)(((t.Year - 1980) << 9) | (t.Month << 5) | t.Day));
        M.Write16(pTime, (ushort)((t.Hour << 11) | (t.Minute << 5) | (t.Second / 2)));
        return true;
    }

    [Export]
    public static bool FileTimeToLocalFileTime(uint src, uint dst)
    {
        var utc = FromFileTime(M.Read64(src));
        M.Write64(dst, (ulong)(utc.ToLocalTime() - DateTime.SpecifyKind(FileTimeEpoch, DateTimeKind.Unspecified)).Ticks);
        return true;
    }

    [Export]
    public static bool FileTimeToSystemTime(uint ft, uint st)
    {
        WriteSystemTime(st, FromFileTime(M.Read64(ft)));
        return true;
    }

    [Export]
    public static uint GetDynamicTimeZoneInformation(uint p)
    {
        M.Fill(p, 0, 432);
        return GetTimeZoneInformation(p);
    }

    [Export]
    public static void GetLocalTime(uint p) => WriteSystemTime(p, DateTime.Now);

    [Export]
    public static void GetSystemTime(uint p) => WriteSystemTime(p, DateTime.UtcNow);

    [Export]
    public static void GetSystemTimeAsFileTime(uint p) => M.Write64(p, ToFileTime(DateTime.UtcNow));

    [Export]
    public static void GetSystemTimePreciseAsFileTime(uint p) => M.Write64(p, ToFileTime(DateTime.UtcNow));

    [Export]
    public static uint GetTickCount() => E.TickCount;

    [Export]
    public static ulong GetTickCount64() => (ulong)(Environment.TickCount64 - BootTicks + 3_600_000);

    [Export]
    public static uint GetTimeZoneInformation(uint p)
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

    [Export]
    public static bool LocalFileTimeToFileTime(uint src, uint dst)
    {
        var local = DateTime.SpecifyKind(FileTimeEpoch.AddTicks((long)M.Read64(src)), DateTimeKind.Local);
        M.Write64(dst, ToFileTime(local.ToUniversalTime()));
        return true;
    }

    [Export]
    public static bool QueryPerformanceCounter(uint p)
    {
        M.Write64(p, (ulong)Stopwatch.GetTimestamp());
        return true;
    }

    [Export]
    public static bool QueryPerformanceFrequency(uint p)
    {
        M.Write64(p, (ulong)Stopwatch.Frequency);
        return true;
    }

    [Export]
    public static bool QueryUnbiasedInterruptTime(uint p)
    {
        M.Write64(p, (ulong)Environment.TickCount64 * 10000);
        return true;
    }

    [Export]
    public static bool SetLocalTime(uint p) => FailB(ERROR_ACCESS_DENIED);

    [Export]
    public static bool SystemTimeToFileTime(uint st, uint ft)
    {
        M.Write64(ft, (ulong)(ReadSystemTime(st, DateTimeKind.Utc) - FileTimeEpoch).Ticks);
        return true;
    }

    [Export]
    public static bool SystemTimeToTzSpecificLocalTime(uint tz, uint utc, uint local)
    {
        WriteSystemTime(local, ReadSystemTime(utc, DateTimeKind.Utc).ToLocalTime());
        return true;
    }

    [Export]
    public static bool TzSpecificLocalTimeToSystemTime(uint tz, uint local, uint utc)
    {
        WriteSystemTime(utc, ReadSystemTime(local, DateTimeKind.Local).ToUniversalTime());
        return true;
    }
}
