using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: dates and times.</content>
public static partial class Msvcrt
{
    // ------------------------------------------------------------------ Time (time_t: msvcrt = 32 bit, _time64 = 64 bit)
    public static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    public static readonly long ClockStart = Environment.TickCount64;

    public static void WriteTm(uint p, DateTime t, bool dst)
    {
        M.Write32(p, (uint)t.Second);
        M.Write32(p + 4, (uint)t.Minute);
        M.Write32(p + 8, (uint)t.Hour);
        M.Write32(p + 12, (uint)t.Day);
        M.Write32(p + 16, (uint)(t.Month - 1));
        M.Write32(p + 20, (uint)(t.Year - 1900));
        M.Write32(p + 24, (uint)t.DayOfWeek);
        M.Write32(p + 28, (uint)(t.DayOfYear - 1));
        M.Write32(p + 32, dst ? 1u : 0u);
    }

    public static DateTime ReadTm(uint p)
    {
        int sec = (int)M.Read32(p), min = (int)M.Read32(p + 4), hour = (int)M.Read32(p + 8), mday = (int)M.Read32(p + 12);
        int mon = (int)M.Read32(p + 16), year = (int)M.Read32(p + 20) + 1900;
        var t = new DateTime(year, 1, 1).AddMonths(mon).AddDays(mday - 1).AddHours(hour).AddMinutes(min).AddSeconds(sec);
        return t;
    }

    public static uint LocalTimeCore(long t, uint dst)
    {
        if (t < 0)
        {
            return 0;
        }

        var local = DateTimeOffset.FromUnixTimeSeconds(t).ToLocalTime();
        if (dst == 0)
        {
            dst = D(O_tm);
        }

        WriteTm(dst, local.DateTime, TimeZoneInfo.Local.IsDaylightSavingTime(local));
        return dst;
    }

    public static uint GmTimeCore(long t, uint dst)
    {
        if (t < 0)
        {
            return 0;
        }

        if (dst == 0)
        {
            dst = D(O_tm);
        }

        WriteTm(dst, DateTimeOffset.FromUnixTimeSeconds(t).UtcDateTime, false);
        return dst;
    }

    public static long MkTimeCore(uint tm)
    {
        try
        {
            var local = DateTime.SpecifyKind(ReadTm(tm), DateTimeKind.Local);
            long t = new DateTimeOffset(local).ToUnixTimeSeconds();
            WriteTm(tm, local, TimeZoneInfo.Local.IsDaylightSavingTime(local));
            return t;
        }
        catch
        {
            return -1;
        }
    }

    public static string AscTime(DateTime t) => t.ToString("ddd MMM ", CultureInfo.InvariantCulture) + t.Day.ToString().PadLeft(2) + t.ToString(" HH:mm:ss yyyy", CultureInfo.InvariantCulture) + "\n";

    public static uint StrFTime(uint buf, uint max, string fmt, uint tm, bool wide)
    {
        var t = ReadTm(tm);
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        for (int i = 0; i < fmt.Length; i++)
        {
            if (fmt[i] != '%' || i + 1 >= fmt.Length)
            {
                sb.Append(fmt[i]);
                continue;
            }

            char c = fmt[++i];
            if (c == '#' && i + 1 < fmt.Length)
            {
                c = fmt[++i];
            }

            sb.Append(c switch
            {
                'a' => t.ToString("ddd", ci),
                'A' => t.ToString("dddd", ci),
                'b' or 'h' => t.ToString("MMM", ci),
                'B' => t.ToString("MMMM", ci),
                'c' => t.ToString("MM/dd/yy HH:mm:ss", ci),
                'C' => (t.Year / 100).ToString("00"),
                'd' => t.ToString("dd", ci),
                'D' => t.ToString("MM/dd/yy", ci),
                'e' => t.Day.ToString().PadLeft(2),
                'F' => t.ToString("yyyy-MM-dd", ci),
                'H' => t.ToString("HH", ci),
                'I' => t.ToString("hh", ci),
                'j' => t.DayOfYear.ToString("000"),
                'm' => t.ToString("MM", ci),
                'M' => t.ToString("mm", ci),
                'n' => "\n",
                'p' => t.Hour < 12 ? "AM" : "PM",
                'r' => t.ToString("hh:mm:ss tt", ci),
                'R' => t.ToString("HH:mm", ci),
                'S' => t.ToString("ss", ci),
                't' => "\t",
                'T' => t.ToString("HH:mm:ss", ci),
                'u' => (t.DayOfWeek == 0 ? 7 : (int)t.DayOfWeek).ToString(),
                'w' => ((int)t.DayOfWeek).ToString(),
                'x' => t.ToString("MM/dd/yy", ci),
                'X' => t.ToString("HH:mm:ss", ci),
                'y' => t.ToString("yy", ci),
                'Y' => t.Year.ToString(),
                'z' => TimeZoneInfo.Local.GetUtcOffset(t) is var o ? (o < TimeSpan.Zero ? "-" : "+") + o.ToString("hhmm") : string.Empty,
                'Z' => TimeZoneInfo.Local.StandardName,
                '%' => "%",
                'U' => ((t.DayOfYear + 6 - (int)t.DayOfWeek) / 7).ToString("00"),
                'W' => ((t.DayOfYear + 6 - (((int)t.DayOfWeek + 6) % 7)) / 7).ToString("00"),
                'V' => ISOWeek.GetWeekOfYear(t).ToString("00"),
                'G' => ISOWeek.GetYear(t).ToString(),
                'g' => (ISOWeek.GetYear(t) % 100).ToString("00"),
                _ => "%" + c,
            });
        }

        string s = sb.ToString();
        if (s.Length + 1 > max)
        {
            return 0;
        }

        if (wide)
        {
            M.WriteUtf16(buf, s);
        }
        else
        {
            E.WriteAnsiString(buf, s);
        }

        return (uint)s.Length;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint asctime(uint tm)
    {
        uint b = D(O_asctime);
        E.WriteAnsiString(b, AscTime(ReadTm(tm)));
        return b;
    }

    [Export]
    public static int asctime_s(uint buf, uint size, uint tm)
    {
        OutA(AscTime(ReadTm(tm)), buf, size);
        return 0;
    }

    [Export]
    public static int clock() => (int)(Environment.TickCount64 - ClockStart);

    [Export("ctime")]
    [Export("_ctime32")]
    public static uint ctime(uint pt)
    {
        uint tm = localtime(pt);
        return tm == 0 ? 0 : asctime(tm);
    }

    [Export("ctime_s")]
    [Export("_ctime32_s")]
    public static int ctime_s(uint buf, uint size, uint pt)
    {
        OutA(AscTime(DateTimeOffset.FromUnixTimeSeconds((int)M.Read32(pt)).LocalDateTime), buf, size);
        return 0;
    }

    [Export("difftime")]
    [Export("_difftime32")]
    public static double difftime(int a, int b) => a - (double)b;

    [Export("gmtime")]
    [Export("_gmtime32")]
    public static uint gmtime(uint pt) => GmTimeCore((int)M.Read32(pt), 0);

    [Export("gmtime_s")]
    [Export("_gmtime32_s")]
    public static int gmtime_s(uint tm, uint pt) => GmTimeCore((int)M.Read32(pt), tm) != 0 ? 0 : 22;

    [Export("localtime")]
    [Export("_localtime32")]
    public static uint localtime(uint pt) => LocalTimeCore((int)M.Read32(pt), 0);

    [Export("localtime_s")]
    [Export("_localtime32_s")]
    public static int localtime_s(uint tm, uint pt) => LocalTimeCore((int)M.Read32(pt), tm) != 0 ? 0 : 22;

    [Export("mktime")]
    [Export("_mktime32")]
    public static int mktime(uint tm) => (int)MkTimeCore(tm);

    [Export]
    public static uint strftime(uint buf, uint max, uint fmt, uint tm) => StrFTime(buf, max, M.ReadAnsi(fmt), tm, false);

    [Export("time")]
    [Export("_time32")]
    public static int time(uint p)
    {
        int t = (int)Now();
        if (p != 0)
        {
            M.Write32(p, (uint)t);
        }

        return t;
    }

    [Export]
    public static int timespec_get(uint p, int b)
    {
        var n = DateTimeOffset.UtcNow;
        M.Write64(p, (ulong)n.ToUnixTimeSeconds());
        M.Write32(p + 8, (uint)(n.Millisecond * 1000000));
        return b;
    }

    [Export]
    public static void tzset()
    {
    }

    [Export]
    public static uint wcsftime(uint buf, uint max, uint fmt, uint tm) => StrFTime(buf, max, U(fmt), tm, true);

    [Export]
    public static uint _ctime64(uint pt)
    {
        uint tm = _localtime64(pt);
        return tm == 0 ? 0 : asctime(tm);
    }

    [Export]
    public static int _ctime64_s(uint buf, uint size, uint pt)
    {
        OutA(AscTime(DateTimeOffset.FromUnixTimeSeconds((long)M.Read64(pt)).LocalDateTime), buf, size);
        return 0;
    }

    [Export]
    [DataExport]
    public static uint _daylight(ApiCall c) => D(O_daylight);

    [Export]
    public static double _difftime64(long a, long b) => a - (double)b;

    [Export]
    [DataExport]
    public static uint _dstbias(ApiCall c) => D(O_dstbias);

    [Export("_ftime")]
    [Export("_ftime32")]
    public static void _ftime(uint p)
    {
        var now = DateTimeOffset.UtcNow;
        M.Write32(p, (uint)now.ToUnixTimeSeconds());
        M.Write16(p + 4, (ushort)now.Millisecond);
        M.Write16(p + 6, (ushort)(short)-TimeZoneInfo.Local.BaseUtcOffset.TotalMinutes);
        M.Write16(p + 8, 0);
    }

    [Export]
    public static void _ftime64(uint p)
    {
        var now = DateTimeOffset.UtcNow;
        M.Write64(p, (ulong)now.ToUnixTimeSeconds());
        M.Write16(p + 8, (ushort)now.Millisecond);
        M.Write16(p + 10, (ushort)(short)-TimeZoneInfo.Local.BaseUtcOffset.TotalMinutes);
        M.Write16(p + 12, 0);
    }

    [Export]
    public static int _ftime64_s(uint p)
    {
        _ftime64(p);
        return 0;
    }

    [Export]
    public static int _ftime_s(uint p)
    {
        _ftime(p);
        return 0;
    }

    [Export]
    public static int _get_daylight(uint p)
    {
        M.Write32(p, M.Read32(D(O_daylight)));
        return 0;
    }

    [Export]
    public static int _get_dstbias(uint p)
    {
        M.Write32(p, M.Read32(D(O_dstbias)));
        return 0;
    }

    [Export]
    public static int _get_timezone(uint p)
    {
        M.Write32(p, M.Read32(D(O_timezone)));
        return 0;
    }

    [Export]
    public static uint _gmtime64(uint pt) => GmTimeCore((long)M.Read64(pt), 0);

    [Export]
    public static int _gmtime64_s(uint tm, uint pt) => GmTimeCore((long)M.Read64(pt), tm) != 0 ? 0 : 22;

    [Export]
    public static uint _localtime64(uint pt) => LocalTimeCore((long)M.Read64(pt), 0);

    [Export]
    public static int _localtime64_s(uint tm, uint pt) => LocalTimeCore((long)M.Read64(pt), tm) != 0 ? 0 : 22;

    [Export("_mkgmtime")]
    [Export("_mkgmtime32")]
    public static int _mkgmtime(uint tm) => (int)new DateTimeOffset(DateTime.SpecifyKind(ReadTm(tm), DateTimeKind.Utc)).ToUnixTimeSeconds();

    [Export]
    public static long _mkgmtime64(uint tm) => new DateTimeOffset(DateTime.SpecifyKind(ReadTm(tm), DateTimeKind.Utc)).ToUnixTimeSeconds();

    [Export]
    public static long _mktime64(uint tm) => MkTimeCore(tm);

    [Export]
    public static uint _strdate(uint buf)
    {
        E.WriteAnsiString(buf, DateTime.Now.ToString("MM/dd/yy", CultureInfo.InvariantCulture));
        return buf;
    }

    [Export]
    public static int _strdate_s(uint buf, uint size)
    {
        _strdate(buf);
        return 0;
    }

    [Export]
    public static uint _Strftime(uint buf, uint max, uint fmt, uint tm, uint lc) => strftime(buf, max, fmt, tm);

    [Export]
    public static uint _strftime_l(uint buf, uint max, uint fmt, uint tm, uint loc) => strftime(buf, max, fmt, tm);

    [Export]
    public static uint _strtime(uint buf)
    {
        E.WriteAnsiString(buf, DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
        return buf;
    }

    [Export]
    public static int _strtime_s(uint buf, uint size)
    {
        _strtime(buf);
        return 0;
    }

    [Export]
    public static long _time64(uint p)
    {
        long t = Now();
        if (p != 0)
        {
            M.Write64(p, (ulong)t);
        }

        return t;
    }

    [Export]
    public static int _timespec32_get(uint p, int b)
    {
        var n = DateTimeOffset.UtcNow;
        M.Write32(p, (uint)n.ToUnixTimeSeconds());
        M.Write32(p + 4, (uint)(n.Millisecond * 1000000));
        return b;
    }

    [Export]
    public static int _timespec64_get(uint p, int b) => timespec_get(p, b);

    [Export]
    [DataExport]
    public static uint _timezone(ApiCall c) => D(O_timezone);

    [Export]
    [DataExport]
    public static uint _tzname(ApiCall c) => D(O_tzname);

    [Export]
    public static void _tzset()
    {
    }

    [Export("_utime")]
    [Export("_utime32")]
    [Export("_utime64")]
    public static int _utime(uint path, uint times)
    {
        try
        {
            File.SetLastWriteTimeUtc(E.Paths.ToHost(A(path)), DateTime.UtcNow);
            return 0;
        }
        catch
        {
            SetErrno(2);
            return -1;
        }
    }

    [Export]
    public static uint __daylight() => D(O_daylight);

    [Export]
    public static uint __dstbias() => D(O_dstbias);

    [Export]
    public static uint __p__daylight() => D(O_daylight);

    [Export]
    public static uint __p__dstbias() => D(O_dstbias);

    [Export]
    public static uint __p__timezone() => D(O_timezone);

    [Export]
    public static uint __p__tzname() => D(O_tzname);

    [Export]
    public static uint __timezone() => D(O_timezone);

    [Export]
    public static uint __tzname() => D(O_tzname);
}
