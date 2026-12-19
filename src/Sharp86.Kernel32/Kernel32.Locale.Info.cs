using System.Globalization;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: locale data and the configured locale.</content>
public static partial class Kernel32
{
    /// <summary>Gets the default locale (system, user and UI language are the same).</summary>
    public static LocaleData DefaultLocale => E.Options.Locale;

    public static uint DefaultLcid => E.Options.Locale.Lcid;

    /// <summary>Gets or sets the locale and UI language of the (single) thread; SetThreadLocale/SetThreadUILanguage change them.</summary>
    public static uint ThreadLocale
    {
        get => E.State.TryGetValue("kernel32.threadlocale", out var v) ? (uint)v : DefaultLcid;
        set => E.State["kernel32.threadlocale"] = value;
    }

    public static uint ThreadUILanguage
    {
        get => E.State.TryGetValue("kernel32.threaduilang", out var v) ? (uint)v : DefaultLcid;
        set => E.State["kernel32.threaduilang"] = value;
    }

    // ------------------------------------------------------------------ Locale (from --lang / the host, ANSI 1252)

    /// <summary>The locale an LCID argument names (0, LOCALE_USER/SYSTEM_DEFAULT and unknown IDs: the default).</summary>
    public static LocaleData LocaleFor(uint lcid) =>
        lcid is 0 or 0x400 or 0x800 ? DefaultLocale : Locales.ByLcid(lcid) ?? DefaultLocale;

    public static string? LocaleValue(uint type) => LocaleValue(DefaultLocale, type);

    public static string? LocaleValue(LocaleData l, uint type) => (type & 0x0FFFFFFF) switch
    {
        0x01 => l.Lcid.ToString("X4"), // LOCALE_ILANGUAGE
        0x02 => $"{l.NativeLanguage} ({l.NativeCountry})", // LOCALE_SLANGUAGE (localized)
        0x03 => l.AbbrevLanguage, // LOCALE_SABBREVLANGNAME
        0x04 => l.NativeLanguage, // LOCALE_SNATIVELANGNAME
        0x05 => l.CountryCode.ToString(), // LOCALE_ICOUNTRY
        0x06 => l.NativeCountry, // LOCALE_SCOUNTRY (localized)
        0x07 => l.AbbrevCountry, // LOCALE_SABBREVCTRYNAME
        0x08 => l.NativeCountry, // LOCALE_SNATIVECTRYNAME
        0x09 => l.Lcid.ToString("X4"), // LOCALE_IDEFAULTLANGUAGE
        0x0A => l.CountryCode.ToString(), // LOCALE_IDEFAULTCOUNTRY
        0x0B => l.OemCodePage.ToString(), // LOCALE_IDEFAULTCODEPAGE
        0x0C => l.List, // SLIST
        0x0D => l.Name == "en-US" ? "1" : "0", // IMEASURE (1 = U.S.)
        0x0E => l.Decimal, // SDECIMAL
        0x0F => l.Thousand, // STHOUSAND
        0x10 => "3;0", // SGROUPING
        0x11 => "2", // IDIGITS
        0x12 => "1", // ILZERO
        0x14 => l.Currency, // SCURRENCY
        0x15 => l.IntlCurrency,
        0x16 => l.MonDecimal,
        0x17 => l.MonThousand,
        0x18 => "3;0",
        0x19 => "2",
        0x1A => "2",
        0x1B => l.CurrencyPos.ToString(), // ICURRENCY
        0x1C => l.NegCurrency.ToString(), // INEGCURR
        0x1D => l.DateSep, // SDATE
        0x1E => ":", // STIME
        0x1F => l.ShortDate, // SSHORTDATE
        0x20 => l.LongDate, // SLONGDATE
        0x21 => l.ShortDate.StartsWith('M') ? "0" : l.ShortDate.StartsWith('y') ? "2" : "1", // IDATE
        0x22 => l.LongDate.Contains("MMMM d") || l.LongDate.StartsWith("MMMM") ? "0" : "1", // ILDATE
        0x23 => l.TimeFormat.StartsWith('H') ? "1" : "0", // ITIME
        0x24 => "0",
        0x25 => l.ShortDate.Contains("dd") ? "1" : "0", // IDAYLZERO
        0x26 => l.ShortDate.Contains("MM") ? "1" : "0", // IMONLZERO
        0x27 => l.TimeFormat.StartsWith("HH") || l.TimeFormat.StartsWith("hh") ? "1" : "0", // ITLZERO
        0x28 => l.TimeFormat.Contains("tt") ? "AM" : string.Empty,
        0x29 => l.TimeFormat.Contains("tt") ? "PM" : string.Empty,
        >= 0x2A and <= 0x30 => l.DayNames[(type & 0xFF) - 0x2A],
        >= 0x31 and <= 0x37 => Abbrev(l.DayNames[(type & 0xFF) - 0x31], l),
        >= 0x38 and <= 0x43 => l.MonthNames[(type & 0xFF) - 0x38],
        >= 0x44 and <= 0x4F => Abbrev(l.MonthNames[(type & 0xFF) - 0x44], l),
        0x50 => string.Empty,
        0x51 => "-",
        0x59 => l.LanguageCode, // SISO639LANGNAME
        0x5A => l.CountryIso, // SISO3166CTRYNAME
        0x5C => l.Name, // SNAME
        0x6D => l.Name, // SPARENT-ish / LOCALE_SCONSOLEFALLBACKNAME
        0x1001 => l.EnglishLanguage, // SENGLANGUAGE
        0x1002 => l.EnglishCountry, // SENGCOUNTRY
        0x1003 => l.TimeFormat, // STIMEFORMAT
        0x1004 => "1252", // IDEFAULTANSICODEPAGE (Sharp86 always uses code page 1252)
        0x1009 => "0", // ICALENDARTYPE
        0x100C => l.FirstDay.ToString(), // IFIRSTDAYOFWEEK (0 = Monday)
        0x100D => "0", // IFIRSTWEEKOFYEAR
        0x1014 => "0",
        0x101A => "1",
        0x1074 => l.Name,
        _ => null,
    };

    public static int LocaleInfo(uint type, uint buf, int size, bool wide) => LocaleInfo(DefaultLocale, type, buf, size, wide);

    public static int LocaleInfo(LocaleData locale, uint type, uint buf, int size, bool wide)
    {
        string? v = LocaleValue(locale, type);
        if (v == null)
        {
            E.LastError = 1004;
            return 0;
        } // ERROR_INVALID_FLAGS

        if ((type & 0x20000000) != 0)
        {
            // LOCALE_RETURN_NUMBER
            uint num = uint.TryParse(v, NumberStyles.HexNumber, null, out var hx) && (type & 0xFF) == 1 ? hx : uint.TryParse(v, out var n) ? n : 0;
            if (size == 0)
            {
                return wide ? 2 : 4;
            }

            M.Write32(buf, num);
            return wide ? 2 : 4;
        }

        if (size == 0)
        {
            return v.Length + 1;
        }

        if (size < v.Length + 1)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        if (wide)
        {
            M.WriteUtf16(buf, v);
        }
        else
        {
            E.WriteAnsiString(buf, v);
        }

        return v.Length + 1;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Replaces the special locale IDs (LOCALE_USER_DEFAULT, …) by a real locale.</summary>
    [Export]
    public static uint ConvertDefaultLocale(uint lcid)
    {
        if (lcid is 0 or 0x400 or 0x800)
        {
            return GetUserDefaultLCID();
        }

        if ((lcid & 0xFC00) == 0)
        {
            return lcid | 0x400; // SUBLANG_NEUTRAL -> SUBLANG_DEFAULT
        }

        return lcid;
    }

    [Export]
    public static bool EnumSystemLocalesA(uint proc, uint flags) => true;

    [Export]
    public static bool EnumSystemLocalesEx(uint proc, uint flags, uint param, uint res) => true;

    [Export]
    public static bool EnumSystemLocalesW(uint proc, uint flags) => true;

    [Export]
    public static int GetLocaleInfoA(uint lcid, uint type, uint buf, int size) => LocaleInfo(LocaleFor(lcid), type, buf, size, false);

    [Export]
    public static int GetLocaleInfoEx(uint name, uint type, uint buf, int size) =>
        LocaleInfo(name == 0 ? DefaultLocale : Locales.ByName(M.ReadUtf16(name)) ?? DefaultLocale, type, buf, size, true);

    [Export]
    public static int GetLocaleInfoW(uint lcid, uint type, uint buf, int size) => LocaleInfo(LocaleFor(lcid), type, buf, size, true);

    [Export]
    public static uint GetSystemDefaultLangID() => DefaultLcid;

    [Export]
    public static uint GetSystemDefaultLCID() => DefaultLcid;

    [Export]
    public static int GetSystemDefaultLocaleName(uint buf, int size) => GetUserDefaultLocaleName(buf, size);

    [Export]
    public static uint GetSystemDefaultUILanguage() => DefaultLcid;

    [Export]
    public static uint GetThreadLocale() => ThreadLocale;

    [Export]
    public static uint GetThreadUILanguage() => ThreadUILanguage;

    [Export]
    public static uint GetUserDefaultLangID() => DefaultLcid;

    [Export]
    public static uint GetUserDefaultLCID() => DefaultLcid;

    [Export]
    public static int GetUserDefaultLocaleName(uint buf, int size)
    {
        string n = DefaultLocale.Name;
        if (size < n.Length + 1)
        {
            return 0;
        }

        M.WriteUtf16(buf, n);
        return n.Length + 1;
    }

    [Export]
    public static uint GetUserDefaultUILanguage() => DefaultLcid;

    [Export]
    public static bool IsValidLocale(uint lcid, uint flags) => Locales.ByLcid(lcid) != null;

    [Export]
    public static bool IsValidLocaleName(uint name) => true;

    [Export]
    public static int LCIDToLocaleName(uint lcid, uint buf, int size, uint flags)
    {
        string n = LocaleFor(lcid).Name;
        if (buf == 0 || size == 0)
        {
            return n.Length + 1;
        }

        if (size < n.Length + 1)
        {
            return 0;
        }

        M.WriteUtf16(buf, n);
        return n.Length + 1;
    }

    [Export]
    public static uint LocaleNameToLCID(uint name, uint flags)
    {
        if (name == 0)
        {
            return DefaultLcid; // LOCALE_NAME_USER_DEFAULT
        }

        string n = M.ReadUtf16(name);
        if (n == string.Empty)
        {
            return 0x7F; // LOCALE_INVARIANT
        }

        if (n == "!x-sys-default-locale")
        {
            return DefaultLcid;
        }

        var l = Locales.ByName(n);
        if (l == null || (!l.Name.Equals(n, StringComparison.OrdinalIgnoreCase) && !l.LanguageCode.Equals(n, StringComparison.OrdinalIgnoreCase)))
        {
            E.LastError = 87;
            return 0;
        }

        return l.Lcid;
    }

    [Export]
    public static bool SetThreadLocale(uint lcid)
    {
        var l = Locales.ByLcid(lcid);
        if (l == null)
        {
            E.LastError = 87;
            return false;
        } // ERROR_INVALID_PARAMETER

        ThreadLocale = l.Lcid;
        return true;
    }

    [Export]
    public static uint SetThreadUILanguage(uint lang)
    {
        if (lang != 0 && Locales.ByLcid(lang) is { } l)
        {
            ThreadUILanguage = l.Lcid;
        }

        return ThreadUILanguage;
    }

    // ------------------------------------------------------------------ private helpers

    private static string Abbrev(string name, LocaleData l) => l.LanguageCode == "en" || name.Length <= 3 ? name[..Math.Min(3, name.Length)] : name[..3] + (l.LanguageCode == "de" ? string.Empty : ".");
}
