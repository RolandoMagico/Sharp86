namespace Sharp86.Runtime;

/// <summary>
/// Data of one Windows locale as reported by GetLocaleInfo and friends. Only locales that use the ANSI code
/// page 1252 are included, because Sharp86 always runs with code page 1252.
/// </summary>
/// <param name="Lcid">Locale ID, e.g. 0x0409.</param>
/// <param name="Name">Locale name, e.g. "en-US".</param>
/// <param name="EnglishLanguage">English name of the language.</param>
/// <param name="EnglishCountry">English name of the country.</param>
/// <param name="NativeLanguage">Name of the language in that language.</param>
/// <param name="NativeCountry">Name of the country in that language.</param>
/// <param name="AbbrevLanguage">Three-letter Windows abbreviation of the language, e.g. "ENU".</param>
/// <param name="AbbrevCountry">Three-letter country code, e.g. "USA".</param>
/// <param name="CountryCode">Country code (the telephone code).</param>
/// <param name="OemCodePage">OEM code page used by the console.</param>
/// <param name="List">Separator of list items.</param>
/// <param name="Decimal">Decimal separator.</param>
/// <param name="Thousand">Thousands separator.</param>
/// <param name="Currency">Currency symbol.</param>
/// <param name="IntlCurrency">International currency code, e.g. "USD".</param>
/// <param name="MonDecimal">Decimal separator of amounts of money.</param>
/// <param name="MonThousand">Thousands separator of amounts of money.</param>
/// <param name="CurrencyPos">Position of the currency symbol for positive amounts (LOCALE_ICURRENCY).</param>
/// <param name="NegCurrency">Format of negative amounts (LOCALE_INEGCURR).</param>
/// <param name="DateSep">Date separator.</param>
/// <param name="ShortDate">Format of the short date.</param>
/// <param name="LongDate">Format of the long date.</param>
/// <param name="TimeFormat">Format of the time.</param>
/// <param name="FirstDay">First day of the week (0 = Monday … 6 = Sunday).</param>
/// <param name="Days">Day names from Monday to Sunday, separated by "|".</param>
/// <param name="Months">Month names from January to December, separated by "|".</param>
public sealed record LocaleData(
    uint Lcid,
    string Name,
    string EnglishLanguage,
    string EnglishCountry,
    string NativeLanguage,
    string NativeCountry,
    string AbbrevLanguage,
    string AbbrevCountry,
    int CountryCode,
    int OemCodePage,
    string List,
    string Decimal,
    string Thousand,
    string Currency,
    string IntlCurrency,
    string MonDecimal,
    string MonThousand,
    int CurrencyPos,
    int NegCurrency,
    string DateSep,
    string ShortDate,
    string LongDate,
    string TimeFormat,
    int FirstDay,
    string Days,
    string Months)
{
    /// <summary>Day names Monday..Sunday (as Windows LOCALE_SDAYNAME1..7).</summary>
    public string[] DayNames => this.Days.Split('|');

    /// <summary>Month names January..December.</summary>
    public string[] MonthNames => this.Months.Split('|');

    /// <summary>Gets the two-letter language code, e.g. "de".</summary>
    public string LanguageCode => this.Name[..2];

    /// <summary>Gets the two-letter country code, e.g. "DE".</summary>
    public string CountryIso => this.Name[3..];
}

/// <summary>The locales Sharp86 can report, and detection of the host's language.</summary>
public static class Locales
{
    private const string EnDays = "Monday|Tuesday|Wednesday|Thursday|Friday|Saturday|Sunday";
    private const string EnMonths = "January|February|March|April|May|June|July|August|September|October|November|December";
    private const string DeDays = "Montag|Dienstag|Mittwoch|Donnerstag|Freitag|Samstag|Sonntag";
    private const string DeMonths = "Januar|Februar|März|April|Mai|Juni|Juli|August|September|Oktober|November|Dezember";
    private const string FrDays = "lundi|mardi|mercredi|jeudi|vendredi|samedi|dimanche";
    private const string FrMonths = "janvier|février|mars|avril|mai|juin|juillet|août|septembre|octobre|novembre|décembre";
    private const string ItDays = "lunedì|martedì|mercoledì|giovedì|venerdì|sabato|domenica";
    private const string ItMonths = "gennaio|febbraio|marzo|aprile|maggio|giugno|luglio|agosto|settembre|ottobre|novembre|dicembre";
    private const string EsDays = "lunes|martes|miércoles|jueves|viernes|sábado|domingo";
    private const string EsMonths = "enero|febrero|marzo|abril|mayo|junio|julio|agosto|septiembre|octubre|noviembre|diciembre";
    private const string NlDays = "maandag|dinsdag|woensdag|donderdag|vrijdag|zaterdag|zondag";
    private const string NlMonths = "januari|februari|maart|april|mei|juni|juli|augustus|september|oktober|november|december";
    private const string PtDays = "segunda-feira|terça-feira|quarta-feira|quinta-feira|sexta-feira|sábado|domingo";
    private const string PtMonths = "janeiro|fevereiro|março|abril|maio|junho|julho|agosto|setembro|outubro|novembro|dezembro";
    private const string SvDays = "måndag|tisdag|onsdag|torsdag|fredag|lördag|söndag";
    private const string SvMonths = "januari|februari|mars|april|maj|juni|juli|augusti|september|oktober|november|december";
    private const string DaDays = "mandag|tirsdag|onsdag|torsdag|fredag|lørdag|søndag";
    private const string DaMonths = "januar|februar|marts|april|maj|juni|juli|august|september|oktober|november|december";
    private const string NbDays = "mandag|tirsdag|onsdag|torsdag|fredag|lørdag|søndag";
    private const string NbMonths = "januar|februar|mars|april|mai|juni|juli|august|september|oktober|november|desember";
    private const string FiDays = "maanantai|tiistai|keskiviikko|torstai|perjantai|lauantai|sunnuntai";
    private const string FiMonths = "tammikuu|helmikuu|maaliskuu|huhtikuu|toukokuu|kesäkuu|heinäkuu|elokuu|syyskuu|lokakuu|marraskuu|joulukuu";

    /// <summary>English (United States), the default.</summary>
    public static readonly LocaleData EnUs = new(
        0x0409,
        "en-US",
        "English",
        "United States",
        "English",
        "United States",
        "ENU",
        "USA",
        1,
        437,
        ",",
        ".",
        ",",
        "$",
        "USD",
        ".",
        ",",
        0,
        0,
        "/",
        "M/d/yyyy",
        "dddd, MMMM d, yyyy",
        "h:mm:ss tt",
        6,
        EnDays,
        EnMonths);

    /// <summary>All supported locales.</summary>
    public static readonly LocaleData[] All =
    [
        EnUs,
        new(
            0x0809,
            "en-GB",
            "English",
            "United Kingdom",
            "English",
            "United Kingdom",
            "ENG",
            "GBR",
            44,
            850,
            ",",
            ".",
            ",",
            "£",
            "GBP",
            ".",
            ",",
            0,
            1,
            "/",
            "dd/MM/yyyy",
            "dd MMMM yyyy",
            "HH:mm:ss",
            0,
            EnDays,
            EnMonths),
        new(
            0x0C09,
            "en-AU",
            "English",
            "Australia",
            "English",
            "Australia",
            "ENA",
            "AUS",
            61,
            850,
            ",",
            ".",
            ",",
            "$",
            "AUD",
            ".",
            ",",
            0,
            1,
            "/",
            "d/MM/yyyy",
            "dddd, d MMMM yyyy",
            "h:mm:ss tt",
            0,
            EnDays,
            EnMonths),
        new(
            0x1009,
            "en-CA",
            "English",
            "Canada",
            "English",
            "Canada",
            "ENC",
            "CAN",
            2,
            850,
            ",",
            ".",
            ",",
            "$",
            "CAD",
            ".",
            ",",
            0,
            1,
            "-",
            "yyyy-MM-dd",
            "MMMM d, yyyy",
            "h:mm:ss tt",
            6,
            EnDays,
            EnMonths),
        new(
            0x1809,
            "en-IE",
            "English",
            "Ireland",
            "English",
            "Ireland",
            "ENI",
            "IRL",
            353,
            850,
            ",",
            ".",
            ",",
            "€",
            "EUR",
            ".",
            ",",
            0,
            1,
            "/",
            "dd/MM/yyyy",
            "d MMMM yyyy",
            "HH:mm:ss",
            0,
            EnDays,
            EnMonths),
        new(
            0x0407,
            "de-DE",
            "German",
            "Germany",
            "Deutsch",
            "Deutschland",
            "DEU",
            "DEU",
            49,
            850,
            ";",
            ",",
            ".",
            "€",
            "EUR",
            ",",
            ".",
            3,
            8,
            ".",
            "dd.MM.yyyy",
            "dddd, d. MMMM yyyy",
            "HH:mm:ss",
            0,
            DeDays,
            DeMonths),
        new(
            0x0C07,
            "de-AT",
            "German",
            "Austria",
            "Deutsch",
            "Österreich",
            "DEA",
            "AUT",
            43,
            850,
            ";",
            ",",
            ".",
            "€",
            "EUR",
            ",",
            ".",
            2,
            9,
            ".",
            "dd.MM.yyyy",
            "dddd, d. MMMM yyyy",
            "HH:mm:ss",
            0,
            DeDays,
            DeMonths.Replace("Januar", "Jänner")),
        new(
            0x0807,
            "de-CH",
            "German",
            "Switzerland",
            "Deutsch",
            "Schweiz",
            "DES",
            "CHE",
            41,
            850,
            ";",
            ".",
            "'",
            "CHF",
            "CHF",
            ".",
            "'",
            2,
            2,
            ".",
            "dd.MM.yyyy",
            "dddd, d. MMMM yyyy",
            "HH:mm:ss",
            0,
            DeDays,
            DeMonths),
        new(
            0x040C,
            "fr-FR",
            "French",
            "France",
            "français",
            "France",
            "FRA",
            "FRA",
            33,
            850,
            ";",
            ",",
            " ",
            "€",
            "EUR",
            ",",
            " ",
            3,
            8,
            "/",
            "dd/MM/yyyy",
            "dddd d MMMM yyyy",
            "HH:mm:ss",
            0,
            FrDays,
            FrMonths),
        new(
            0x080C,
            "fr-BE",
            "French",
            "Belgium",
            "français",
            "Belgique",
            "FRB",
            "BEL",
            32,
            850,
            ";",
            ",",
            ".",
            "€",
            "EUR",
            ",",
            ".",
            3,
            8,
            "/",
            "dd-MM-yy",
            "dddd d MMMM yyyy",
            "HH:mm:ss",
            0,
            FrDays,
            FrMonths),
        new(
            0x0C0C,
            "fr-CA",
            "French",
            "Canada",
            "français",
            "Canada",
            "FRC",
            "CAN",
            2,
            850,
            ";",
            ",",
            " ",
            "$",
            "CAD",
            ",",
            " ",
            3,
            15,
            "-",
            "yyyy-MM-dd",
            "d MMMM yyyy",
            "HH:mm:ss",
            6,
            FrDays,
            FrMonths),
        new(
            0x100C,
            "fr-CH",
            "French",
            "Switzerland",
            "français",
            "Suisse",
            "FRS",
            "CHE",
            41,
            850,
            ";",
            ".",
            "'",
            "CHF",
            "CHF",
            ".",
            "'",
            2,
            2,
            ".",
            "dd.MM.yyyy",
            "dddd, d MMMM yyyy",
            "HH:mm:ss",
            0,
            FrDays,
            FrMonths),
        new(
            0x0410,
            "it-IT",
            "Italian",
            "Italy",
            "italiano",
            "Italia",
            "ITA",
            "ITA",
            39,
            850,
            ";",
            ",",
            ".",
            "€",
            "EUR",
            ",",
            ".",
            2,
            9,
            "/",
            "dd/MM/yyyy",
            "dddd d MMMM yyyy",
            "HH:mm:ss",
            0,
            ItDays,
            ItMonths),
        new(
            0x0C0A,
            "es-ES",
            "Spanish",
            "Spain",
            "español",
            "España",
            "ESN",
            "ESP",
            34,
            850,
            ";",
            ",",
            ".",
            "€",
            "EUR",
            ",",
            ".",
            3,
            8,
            "/",
            "dd/MM/yyyy",
            "dddd, d' de 'MMMM' de 'yyyy",
            "H:mm:ss",
            0,
            EsDays,
            EsMonths),
        new(
            0x080A,
            "es-MX",
            "Spanish",
            "Mexico",
            "español",
            "México",
            "ESM",
            "MEX",
            52,
            850,
            ",",
            ".",
            ",",
            "$",
            "MXN",
            ".",
            ",",
            0,
            1,
            "/",
            "dd/MM/yyyy",
            "dddd, d' de 'MMMM' de 'yyyy",
            "hh:mm:ss tt",
            6,
            EsDays,
            EsMonths),
        new(
            0x0413,
            "nl-NL",
            "Dutch",
            "Netherlands",
            "Nederlands",
            "Nederland",
            "NLD",
            "NLD",
            31,
            850,
            ";",
            ",",
            ".",
            "€",
            "EUR",
            ",",
            ".",
            2,
            12,
            "-",
            "d-M-yyyy",
            "dddd d MMMM yyyy",
            "HH:mm:ss",
            0,
            NlDays,
            NlMonths),
        new(
            0x0813,
            "nl-BE",
            "Dutch",
            "Belgium",
            "Nederlands",
            "België",
            "NLB",
            "BEL",
            32,
            850,
            ";",
            ",",
            ".",
            "€",
            "EUR",
            ",",
            ".",
            2,
            12,
            "/",
            "d/MM/yyyy",
            "dddd d MMMM yyyy",
            "H:mm:ss",
            0,
            NlDays,
            NlMonths),
        new(
            0x0816,
            "pt-PT",
            "Portuguese",
            "Portugal",
            "português",
            "Portugal",
            "PTG",
            "PRT",
            351,
            850,
            ";",
            ",",
            " ",
            "€",
            "EUR",
            ",",
            " ",
            3,
            8,
            "/",
            "dd/MM/yyyy",
            "dddd, d' de 'MMMM' de 'yyyy",
            "HH:mm:ss",
            0,
            PtDays,
            PtMonths),
        new(
            0x0416,
            "pt-BR",
            "Portuguese",
            "Brazil",
            "português",
            "Brasil",
            "PTB",
            "BRA",
            55,
            850,
            ";",
            ",",
            ".",
            "R$",
            "BRL",
            ",",
            ".",
            2,
            9,
            "/",
            "dd/MM/yyyy",
            "dddd, d' de 'MMMM' de 'yyyy",
            "HH:mm:ss",
            6,
            PtDays,
            PtMonths),
        new(
            0x041D,
            "sv-SE",
            "Swedish",
            "Sweden",
            "svenska",
            "Sverige",
            "SVE",
            "SWE",
            46,
            850,
            ";",
            ",",
            " ",
            "kr",
            "SEK",
            ",",
            ".",
            3,
            8,
            "-",
            "yyyy-MM-dd",
            "'den 'd MMMM yyyy",
            "HH:mm:ss",
            0,
            SvDays,
            SvMonths),
        new(
            0x0406,
            "da-DK",
            "Danish",
            "Denmark",
            "dansk",
            "Danmark",
            "DAN",
            "DNK",
            45,
            850,
            ";",
            ",",
            ".",
            "kr.",
            "DKK",
            ",",
            ".",
            2,
            12,
            "-",
            "dd-MM-yyyy",
            "d. MMMM yyyy",
            "HH:mm:ss",
            0,
            DaDays,
            DaMonths),
        new(
            0x0414,
            "nb-NO",
            "Norwegian (Bokmål)",
            "Norway",
            "norsk (bokmål)",
            "Norge",
            "NOR",
            "NOR",
            47,
            850,
            ";",
            ",",
            " ",
            "kr",
            "NOK",
            ",",
            " ",
            2,
            12,
            ".",
            "dd.MM.yyyy",
            "d. MMMM yyyy",
            "HH:mm:ss",
            0,
            NbDays,
            NbMonths),
        new(
            0x040B,
            "fi-FI",
            "Finnish",
            "Finland",
            "suomi",
            "Suomi",
            "FIN",
            "FIN",
            358,
            850,
            ";",
            ",",
            " ",
            "€",
            "EUR",
            ",",
            " ",
            3,
            8,
            ".",
            "d.M.yyyy",
            "d. MMMM yyyy",
            "H:mm:ss",
            0,
            FiDays,
            FiMonths),
    ];

    /// <summary>Finds a locale by LCID (a neutral language ID such as 0x07 picks the default country).</summary>
    /// <param name="lcid">The locale ID.</param>
    /// <returns>The locale, or null if it is not supported.</returns>
    public static LocaleData? ByLcid(uint lcid)
    {
        lcid &= 0xFFFF;
        foreach (var l in All)
        {
            if (l.Lcid == lcid)
            {
                return l;
            }
        }

        foreach (var l in All)
        {
            if ((l.Lcid & 0x3FF) == (lcid & 0x3FF) && (lcid & 0xFC00) is 0 or 0x400)
            {
                return l;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds a locale by name: "de-DE", "de_DE.UTF-8", "de" (language only picks its first country; "no" and "nn" are
    /// treated as Norwegian Bokmål).
    /// </summary>
    /// <param name="name">The name; null gives null.</param>
    /// <returns>The locale, or null if it is not supported (e.g. languages that need another code page than 1252).</returns>
    public static LocaleData? ByName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        string n = name.Trim().Split('.', '@')[0].Replace('_', '-');
        if (n is "C" or "POSIX")
        {
            return null;
        }

        var parts = n.Split('-');
        string lang = parts[0].ToLowerInvariant();
        if (lang is "no" or "nn")
        {
            lang = "nb";
        }

        string? region = parts.Length > 1 ? parts[^1].ToUpperInvariant() : null;
        if (region != null && region.Length != 2)
        {
            region = null; // e.g. "zh-Hans"
        }

        LocaleData? first = null;
        foreach (var l in All)
        {
            if (l.LanguageCode != lang)
            {
                continue;
            }

            first ??= l;
            if (region != null && l.CountryIso == region)
            {
                return l;
            }
        }

        return first;
    }

    /// <summary>Determines the host's language, as Wine does it: LC_ALL, LC_MESSAGES, LANG, and on macOS the system setting (AppleLocale).</summary>
    /// <returns>The locale; en-US if the language is unknown or not supported.</returns>
    public static LocaleData DetectHost()
    {
        foreach (var v in new[] { "LC_ALL", "LC_MESSAGES", "LANG" })
        {
            string? s = Environment.GetEnvironmentVariable(v);
            if (string.IsNullOrEmpty(s) || s is "C" or "POSIX" || s.StartsWith("C."))
            {
                continue;
            }

            return ByName(s) ?? EnUs;
        }

        if (OperatingSystem.IsMacOS())
        {
            var l = ByName(ReadMacDefault("AppleLocale"));
            if (l != null)
            {
                return l;
            }
        }

        return EnUs;
    }

    private static string? ReadMacDefault(string key)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("/usr/bin/defaults", ["read", "-g", key])
            { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            using var p = System.Diagnostics.Process.Start(psi);
            if (p == null)
            {
                return null;
            }

            string output = p.StandardOutput.ReadToEnd().Trim();
            return p.WaitForExit(2000) && p.ExitCode == 0 ? output : null;
        }
        catch
        {
            return null;
        }
    }
}
