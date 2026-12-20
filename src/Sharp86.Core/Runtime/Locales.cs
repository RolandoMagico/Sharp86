namespace Sharp86.Runtime;

/// <summary>The locales Sharp86 can report, and detection of the host's language.</summary>
public static class Locales
{
    /// <summary>English (United States), the default.</summary>
    public static readonly LocaleData EnUs = new()
    {
        Lcid = 0x0409, Name = "en-US",
        EnglishLanguage = "English", EnglishCountry = "United States",
        NativeLanguage = "English", NativeCountry = "United States",
        AbbrevLanguage = "ENU", AbbrevCountry = "USA", CountryCode = 1, OemCodePage = 437,
        List = ",", Decimal = ".", Thousand = ",", DateSep = "/",
        Currency = "$", IntlCurrency = "USD", MonDecimal = ".", MonThousand = ",", CurrencyPos = 0, NegCurrency = 0,
        ShortDate = "M/d/yyyy", LongDate = "dddd, MMMM d, yyyy", TimeFormat = "h:mm:ss tt",
        FirstDay = 6, Days = EnDays, Months = EnMonths,
    };

    /// <summary>All supported locales.</summary>
    public static readonly LocaleData[] All =
    [
        EnUs,
        new()
        {
            Lcid = 0x0809, Name = "en-GB",
            EnglishLanguage = "English", EnglishCountry = "United Kingdom",
            NativeLanguage = "English", NativeCountry = "United Kingdom",
            AbbrevLanguage = "ENG", AbbrevCountry = "GBR", CountryCode = 44, OemCodePage = 850,
            List = ",", Decimal = ".", Thousand = ",", DateSep = "/",
            Currency = "£", IntlCurrency = "GBP", MonDecimal = ".", MonThousand = ",", CurrencyPos = 0, NegCurrency = 1,
            ShortDate = "dd/MM/yyyy", LongDate = "dd MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = EnDays, Months = EnMonths,
        },
        new()
        {
            Lcid = 0x0C09, Name = "en-AU",
            EnglishLanguage = "English", EnglishCountry = "Australia",
            NativeLanguage = "English", NativeCountry = "Australia",
            AbbrevLanguage = "ENA", AbbrevCountry = "AUS", CountryCode = 61, OemCodePage = 850,
            List = ",", Decimal = ".", Thousand = ",", DateSep = "/",
            Currency = "$", IntlCurrency = "AUD", MonDecimal = ".", MonThousand = ",", CurrencyPos = 0, NegCurrency = 1,
            ShortDate = "d/MM/yyyy", LongDate = "dddd, d MMMM yyyy", TimeFormat = "h:mm:ss tt",
            FirstDay = 0, Days = EnDays, Months = EnMonths,
        },
        new()
        {
            Lcid = 0x1009, Name = "en-CA",
            EnglishLanguage = "English", EnglishCountry = "Canada",
            NativeLanguage = "English", NativeCountry = "Canada",
            AbbrevLanguage = "ENC", AbbrevCountry = "CAN", CountryCode = 2, OemCodePage = 850,
            List = ",", Decimal = ".", Thousand = ",", DateSep = "-",
            Currency = "$", IntlCurrency = "CAD", MonDecimal = ".", MonThousand = ",", CurrencyPos = 0, NegCurrency = 1,
            ShortDate = "yyyy-MM-dd", LongDate = "MMMM d, yyyy", TimeFormat = "h:mm:ss tt",
            FirstDay = 6, Days = EnDays, Months = EnMonths,
        },
        new()
        {
            Lcid = 0x1809, Name = "en-IE",
            EnglishLanguage = "English", EnglishCountry = "Ireland",
            NativeLanguage = "English", NativeCountry = "Ireland",
            AbbrevLanguage = "ENI", AbbrevCountry = "IRL", CountryCode = 353, OemCodePage = 850,
            List = ",", Decimal = ".", Thousand = ",", DateSep = "/",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ".", MonThousand = ",", CurrencyPos = 0, NegCurrency = 1,
            ShortDate = "dd/MM/yyyy", LongDate = "d MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = EnDays, Months = EnMonths,
        },
        new()
        {
            Lcid = 0x0407, Name = "de-DE",
            EnglishLanguage = "German", EnglishCountry = "Germany",
            NativeLanguage = "Deutsch", NativeCountry = "Deutschland",
            AbbrevLanguage = "DEU", AbbrevCountry = "DEU", CountryCode = 49, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = ".",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = ".", CurrencyPos = 3, NegCurrency = 8,
            ShortDate = "dd.MM.yyyy", LongDate = "dddd, d. MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = DeDays, Months = DeMonths,
        },
        new()
        {
            Lcid = 0x0C07, Name = "de-AT",
            EnglishLanguage = "German", EnglishCountry = "Austria",
            NativeLanguage = "Deutsch", NativeCountry = "Österreich",
            AbbrevLanguage = "DEA", AbbrevCountry = "AUT", CountryCode = 43, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = ".",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = ".", CurrencyPos = 2, NegCurrency = 9,
            ShortDate = "dd.MM.yyyy", LongDate = "dddd, d. MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = DeDays, Months = DeMonths.Replace("Januar", "Jänner"),
        },
        new()
        {
            Lcid = 0x0807, Name = "de-CH",
            EnglishLanguage = "German", EnglishCountry = "Switzerland",
            NativeLanguage = "Deutsch", NativeCountry = "Schweiz",
            AbbrevLanguage = "DES", AbbrevCountry = "CHE", CountryCode = 41, OemCodePage = 850,
            List = ";", Decimal = ".", Thousand = "'", DateSep = ".",
            Currency = "CHF", IntlCurrency = "CHF", MonDecimal = ".", MonThousand = "'", CurrencyPos = 2, NegCurrency = 2,
            ShortDate = "dd.MM.yyyy", LongDate = "dddd, d. MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = DeDays, Months = DeMonths,
        },
        new()
        {
            Lcid = 0x040C, Name = "fr-FR",
            EnglishLanguage = "French", EnglishCountry = "France",
            NativeLanguage = "français", NativeCountry = "France",
            AbbrevLanguage = "FRA", AbbrevCountry = "FRA", CountryCode = 33, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = " ", DateSep = "/",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = " ", CurrencyPos = 3, NegCurrency = 8,
            ShortDate = "dd/MM/yyyy", LongDate = "dddd d MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = FrDays, Months = FrMonths,
        },
        new()
        {
            Lcid = 0x080C, Name = "fr-BE",
            EnglishLanguage = "French", EnglishCountry = "Belgium",
            NativeLanguage = "français", NativeCountry = "Belgique",
            AbbrevLanguage = "FRB", AbbrevCountry = "BEL", CountryCode = 32, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = "/",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = ".", CurrencyPos = 3, NegCurrency = 8,
            ShortDate = "dd-MM-yy", LongDate = "dddd d MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = FrDays, Months = FrMonths,
        },
        new()
        {
            Lcid = 0x0C0C, Name = "fr-CA",
            EnglishLanguage = "French", EnglishCountry = "Canada",
            NativeLanguage = "français", NativeCountry = "Canada",
            AbbrevLanguage = "FRC", AbbrevCountry = "CAN", CountryCode = 2, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = " ", DateSep = "-",
            Currency = "$", IntlCurrency = "CAD", MonDecimal = ",", MonThousand = " ", CurrencyPos = 3, NegCurrency = 15,
            ShortDate = "yyyy-MM-dd", LongDate = "d MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 6, Days = FrDays, Months = FrMonths,
        },
        new()
        {
            Lcid = 0x100C, Name = "fr-CH",
            EnglishLanguage = "French", EnglishCountry = "Switzerland",
            NativeLanguage = "français", NativeCountry = "Suisse",
            AbbrevLanguage = "FRS", AbbrevCountry = "CHE", CountryCode = 41, OemCodePage = 850,
            List = ";", Decimal = ".", Thousand = "'", DateSep = ".",
            Currency = "CHF", IntlCurrency = "CHF", MonDecimal = ".", MonThousand = "'", CurrencyPos = 2, NegCurrency = 2,
            ShortDate = "dd.MM.yyyy", LongDate = "dddd, d MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = FrDays, Months = FrMonths,
        },
        new()
        {
            Lcid = 0x0410, Name = "it-IT",
            EnglishLanguage = "Italian", EnglishCountry = "Italy",
            NativeLanguage = "italiano", NativeCountry = "Italia",
            AbbrevLanguage = "ITA", AbbrevCountry = "ITA", CountryCode = 39, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = "/",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = ".", CurrencyPos = 2, NegCurrency = 9,
            ShortDate = "dd/MM/yyyy", LongDate = "dddd d MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = ItDays, Months = ItMonths,
        },
        new()
        {
            Lcid = 0x0C0A, Name = "es-ES",
            EnglishLanguage = "Spanish", EnglishCountry = "Spain",
            NativeLanguage = "español", NativeCountry = "España",
            AbbrevLanguage = "ESN", AbbrevCountry = "ESP", CountryCode = 34, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = "/",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = ".", CurrencyPos = 3, NegCurrency = 8,
            ShortDate = "dd/MM/yyyy", LongDate = "dddd, d' de 'MMMM' de 'yyyy", TimeFormat = "H:mm:ss",
            FirstDay = 0, Days = EsDays, Months = EsMonths,
        },
        new()
        {
            Lcid = 0x080A, Name = "es-MX",
            EnglishLanguage = "Spanish", EnglishCountry = "Mexico",
            NativeLanguage = "español", NativeCountry = "México",
            AbbrevLanguage = "ESM", AbbrevCountry = "MEX", CountryCode = 52, OemCodePage = 850,
            List = ",", Decimal = ".", Thousand = ",", DateSep = "/",
            Currency = "$", IntlCurrency = "MXN", MonDecimal = ".", MonThousand = ",", CurrencyPos = 0, NegCurrency = 1,
            ShortDate = "dd/MM/yyyy", LongDate = "dddd, d' de 'MMMM' de 'yyyy", TimeFormat = "hh:mm:ss tt",
            FirstDay = 6, Days = EsDays, Months = EsMonths,
        },
        new()
        {
            Lcid = 0x0413, Name = "nl-NL",
            EnglishLanguage = "Dutch", EnglishCountry = "Netherlands",
            NativeLanguage = "Nederlands", NativeCountry = "Nederland",
            AbbrevLanguage = "NLD", AbbrevCountry = "NLD", CountryCode = 31, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = "-",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = ".", CurrencyPos = 2, NegCurrency = 12,
            ShortDate = "d-M-yyyy", LongDate = "dddd d MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = NlDays, Months = NlMonths,
        },
        new()
        {
            Lcid = 0x0813, Name = "nl-BE",
            EnglishLanguage = "Dutch", EnglishCountry = "Belgium",
            NativeLanguage = "Nederlands", NativeCountry = "België",
            AbbrevLanguage = "NLB", AbbrevCountry = "BEL", CountryCode = 32, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = "/",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = ".", CurrencyPos = 2, NegCurrency = 12,
            ShortDate = "d/MM/yyyy", LongDate = "dddd d MMMM yyyy", TimeFormat = "H:mm:ss",
            FirstDay = 0, Days = NlDays, Months = NlMonths,
        },
        new()
        {
            Lcid = 0x0816, Name = "pt-PT",
            EnglishLanguage = "Portuguese", EnglishCountry = "Portugal",
            NativeLanguage = "português", NativeCountry = "Portugal",
            AbbrevLanguage = "PTG", AbbrevCountry = "PRT", CountryCode = 351, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = " ", DateSep = "/",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = " ", CurrencyPos = 3, NegCurrency = 8,
            ShortDate = "dd/MM/yyyy", LongDate = "dddd, d' de 'MMMM' de 'yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = PtDays, Months = PtMonths,
        },
        new()
        {
            Lcid = 0x0416, Name = "pt-BR",
            EnglishLanguage = "Portuguese", EnglishCountry = "Brazil",
            NativeLanguage = "português", NativeCountry = "Brasil",
            AbbrevLanguage = "PTB", AbbrevCountry = "BRA", CountryCode = 55, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = "/",
            Currency = "R$", IntlCurrency = "BRL", MonDecimal = ",", MonThousand = ".", CurrencyPos = 2, NegCurrency = 9,
            ShortDate = "dd/MM/yyyy", LongDate = "dddd, d' de 'MMMM' de 'yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 6, Days = PtDays, Months = PtMonths,
        },
        new()
        {
            Lcid = 0x041D, Name = "sv-SE",
            EnglishLanguage = "Swedish", EnglishCountry = "Sweden",
            NativeLanguage = "svenska", NativeCountry = "Sverige",
            AbbrevLanguage = "SVE", AbbrevCountry = "SWE", CountryCode = 46, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = " ", DateSep = "-",
            Currency = "kr", IntlCurrency = "SEK", MonDecimal = ",", MonThousand = ".", CurrencyPos = 3, NegCurrency = 8,
            ShortDate = "yyyy-MM-dd", LongDate = "'den 'd MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = SvDays, Months = SvMonths,
        },
        new()
        {
            Lcid = 0x0406, Name = "da-DK",
            EnglishLanguage = "Danish", EnglishCountry = "Denmark",
            NativeLanguage = "dansk", NativeCountry = "Danmark",
            AbbrevLanguage = "DAN", AbbrevCountry = "DNK", CountryCode = 45, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = ".", DateSep = "-",
            Currency = "kr.", IntlCurrency = "DKK", MonDecimal = ",", MonThousand = ".", CurrencyPos = 2, NegCurrency = 12,
            ShortDate = "dd-MM-yyyy", LongDate = "d. MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = DaDays, Months = DaMonths,
        },
        new()
        {
            Lcid = 0x0414, Name = "nb-NO",
            EnglishLanguage = "Norwegian (Bokmål)", EnglishCountry = "Norway",
            NativeLanguage = "norsk (bokmål)", NativeCountry = "Norge",
            AbbrevLanguage = "NOR", AbbrevCountry = "NOR", CountryCode = 47, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = " ", DateSep = ".",
            Currency = "kr", IntlCurrency = "NOK", MonDecimal = ",", MonThousand = " ", CurrencyPos = 2, NegCurrency = 12,
            ShortDate = "dd.MM.yyyy", LongDate = "d. MMMM yyyy", TimeFormat = "HH:mm:ss",
            FirstDay = 0, Days = NbDays, Months = NbMonths,
        },
        new()
        {
            Lcid = 0x040B, Name = "fi-FI",
            EnglishLanguage = "Finnish", EnglishCountry = "Finland",
            NativeLanguage = "suomi", NativeCountry = "Suomi",
            AbbrevLanguage = "FIN", AbbrevCountry = "FIN", CountryCode = 358, OemCodePage = 850,
            List = ";", Decimal = ",", Thousand = " ", DateSep = ".",
            Currency = "€", IntlCurrency = "EUR", MonDecimal = ",", MonThousand = " ", CurrencyPos = 3, NegCurrency = 8,
            ShortDate = "d.M.yyyy", LongDate = "d. MMMM yyyy", TimeFormat = "H:mm:ss",
            FirstDay = 0, Days = FiDays, Months = FiMonths,
        },
    ];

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
