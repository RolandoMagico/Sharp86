namespace Sharp86.Runtime;

/// <summary>
/// Data of one Windows locale as reported by GetLocaleInfo and friends. Only locales that use the ANSI code
/// page 1252 are included, because Sharp86 always runs with code page 1252.
/// </summary>
public sealed record LocaleData
{
    /// <summary>Gets the locale ID, e.g. 0x0409.</summary>
    public required uint Lcid { get; init; }

    /// <summary>Gets the locale name, e.g. "en-US".</summary>
    public required string Name { get; init; }

    /// <summary>Gets the English name of the language.</summary>
    public required string EnglishLanguage { get; init; }

    /// <summary>Gets the English name of the country.</summary>
    public required string EnglishCountry { get; init; }

    /// <summary>Gets the name of the language in that language.</summary>
    public required string NativeLanguage { get; init; }

    /// <summary>Gets the name of the country in that language.</summary>
    public required string NativeCountry { get; init; }

    /// <summary>Gets the three-letter Windows abbreviation of the language, e.g. "ENU".</summary>
    public required string AbbrevLanguage { get; init; }

    /// <summary>Gets the three-letter country code, e.g. "USA".</summary>
    public required string AbbrevCountry { get; init; }

    /// <summary>Gets the country code (the telephone code).</summary>
    public required int CountryCode { get; init; }

    /// <summary>Gets the OEM code page used by the console.</summary>
    public required int OemCodePage { get; init; }

    /// <summary>Gets the separator of list items.</summary>
    public required string List { get; init; }

    /// <summary>Gets the decimal separator.</summary>
    public required string Decimal { get; init; }

    /// <summary>Gets the thousands separator.</summary>
    public required string Thousand { get; init; }

    /// <summary>Gets the currency symbol.</summary>
    public required string Currency { get; init; }

    /// <summary>Gets the international currency code, e.g. "USD".</summary>
    public required string IntlCurrency { get; init; }

    /// <summary>Gets the decimal separator of amounts of money.</summary>
    public required string MonDecimal { get; init; }

    /// <summary>Gets the thousands separator of amounts of money.</summary>
    public required string MonThousand { get; init; }

    /// <summary>Gets the position of the currency symbol for positive amounts (LOCALE_ICURRENCY).</summary>
    public required int CurrencyPos { get; init; }

    /// <summary>Gets the format of negative amounts (LOCALE_INEGCURR).</summary>
    public required int NegCurrency { get; init; }

    /// <summary>Gets the date separator.</summary>
    public required string DateSep { get; init; }

    /// <summary>Gets the format of the short date.</summary>
    public required string ShortDate { get; init; }

    /// <summary>Gets the format of the long date.</summary>
    public required string LongDate { get; init; }

    /// <summary>Gets the format of the time.</summary>
    public required string TimeFormat { get; init; }

    /// <summary>Gets the first day of the week (0 = Monday … 6 = Sunday).</summary>
    public required int FirstDay { get; init; }

    /// <summary>Gets the day names from Monday to Sunday, separated by "|".</summary>
    public required string Days { get; init; }

    /// <summary>Gets the month names from January to December, separated by "|".</summary>
    public required string Months { get; init; }

    /// <summary>Gets the day names Monday..Sunday (as Windows LOCALE_SDAYNAME1..7).</summary>
    public string[] DayNames => this.Days.Split('|');

    /// <summary>Gets the month names January..December.</summary>
    public string[] MonthNames => this.Months.Split('|');

    /// <summary>Gets the two-letter language code, e.g. "de".</summary>
    public string LanguageCode => this.Name[..2];

    /// <summary>Gets the two-letter country code, e.g. "DE".</summary>
    public string CountryIso => this.Name[3..];
}
