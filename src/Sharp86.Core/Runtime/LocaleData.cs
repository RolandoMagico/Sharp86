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
    /// <summary>Gets the day names Monday..Sunday (as Windows LOCALE_SDAYNAME1..7).</summary>
    public string[] DayNames => this.Days.Split('|');

    /// <summary>Gets the month names January..December.</summary>
    public string[] MonthNames => this.Months.Split('|');

    /// <summary>Gets the two-letter language code, e.g. "de".</summary>
    public string LanguageCode => this.Name[..2];

    /// <summary>Gets the two-letter country code, e.g. "DE".</summary>
    public string CountryIso => this.Name[3..];
}
