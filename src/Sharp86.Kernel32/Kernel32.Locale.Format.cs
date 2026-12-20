using System.Globalization;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: formatting of dates, times and numbers.</content>
public static partial class Kernel32
{
    public static string DateOrTime(uint st, string fmt, bool date) => DateOrTime(DefaultLocale, st, fmt, date);

    /// <summary>Formats a SYSTEMTIME (0 = now) with a Windows date/time picture and the locale's names.</summary>
    public static string DateOrTime(LocaleData l, uint st, string fmt, bool date)
    {
        var t = st == 0 ? DateTime.Now : ReadSystemTime(st, DateTimeKind.Local);
        var dtf = (DateTimeFormatInfo)CultureInfo.InvariantCulture.DateTimeFormat.Clone();
        var days = l.DayNames;
        dtf.DayNames = [days[6], days[0], days[1], days[2], days[3], days[4], days[5]]; // .NET starts with Sunday
        dtf.AbbreviatedDayNames = dtf.DayNames.Select(d => Abbrev(d, l)).ToArray();
        dtf.MonthNames = [.. l.MonthNames, string.Empty];
        dtf.AbbreviatedMonthNames = [.. l.MonthNames.Select(m => Abbrev(m, l)), string.Empty];
        dtf.MonthGenitiveNames = dtf.MonthNames;
        dtf.AbbreviatedMonthGenitiveNames = dtf.AbbreviatedMonthNames;
        dtf.AMDesignator = "AM";
        dtf.PMDesignator = "PM";
        dtf.DateSeparator = "/"; // separators in a Windows picture are literal characters
        dtf.TimeSeparator = ":";
        string netFmt = fmt.Replace("gg", "g");
        if (netFmt.Length == 1)
        {
            netFmt = "%" + netFmt; // a single letter is a standard format in .NET
        }

        try
        {
            return t.ToString(netFmt, dtf);
        }
        catch
        {
            return t.ToString(date ? l.ShortDate : l.TimeFormat, dtf);
        }
    }

    public static int FormatOut(string s, uint buf, int size, bool wide)
    {
        if (size == 0)
        {
            return s.Length + 1;
        }

        if (size < s.Length + 1)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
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

        return s.Length + 1;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>GetDateFormatA, GetDateFormatW: formats a date.</summary>
    [ExportAnsiAndWide]
    public static int GetDateFormat(uint lcid, uint flags, uint st, uint fmt, uint buf, int size, bool wide) => FormatOut(DateOrTime(LocaleFor(lcid), st, fmt == 0 ? ((flags & 2) != 0 ? LocaleFor(lcid).LongDate : LocaleFor(lcid).ShortDate) : Utf16OrAnsi(fmt, wide), true), buf, size, wide);

    /// <summary>GetNumberFormatA, GetNumberFormatW: formats a number.</summary>
    [ExportAnsiAndWide]
    public static int GetNumberFormat(uint lcid, uint flags, uint value, uint fmt, uint buf, int size, bool wide) => FormatOut(Utf16OrAnsi(value, wide), buf, size, wide);

    /// <summary>GetTimeFormatA, GetTimeFormatW: formats a time.</summary>
    [ExportAnsiAndWide]
    public static int GetTimeFormat(uint lcid, uint flags, uint st, uint fmt, uint buf, int size, bool wide) => FormatOut(DateOrTime(LocaleFor(lcid), st, fmt == 0 ? ((flags & 2) != 0 ? LocaleFor(lcid).TimeFormat.Replace(":ss", string.Empty) : LocaleFor(lcid).TimeFormat) : Utf16OrAnsi(fmt, wide), false), buf, size, wide);
}
