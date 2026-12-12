using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Sharp86.Kernel32;

/// <summary>Shared state and helpers of the Kernel32 implementation (no exports).</summary>
public static partial class Kernel32Shared
{
    public static uint FinalPath(uint h, uint buf, uint size, bool wide)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null || string.IsNullOrEmpty(f.HostPath))
            return Fail(ERROR_INVALID_HANDLE);
        string p = @"\\?\" + E.Paths.ToWin(f.HostPath);
        return wide ? OutW(p, buf, size) : OutA(p, buf, size);
    }

    public static uint SearchCore(string? path, string file, string? ext, uint size, uint buf, uint filePart, bool wide)
    {
        var dirs = path != null ? path.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList() : [E.Paths.ToWin(Path.GetDirectoryName(E.MainModule.HostPath)!), E.Paths.ToWin(Directory.GetCurrentDirectory()), @"C:\windows\system32", @"C:\windows"];
        var names = new List<string>
        {
            file
        };
        if (ext != null && !Path.HasExtension(file))
            names.Insert(0, file + ext);
        foreach (var d in dirs)
            foreach (var n in names)
            {
                string win = n.Contains(':') || n.StartsWith('\\') ? n : d.TrimEnd('\\') + "\\" + n;
                if (File.Exists(E.Paths.ToHost(win)))
                {
                    string full = FullWinPath(win);
                    uint r = wide ? OutW(full, buf, size) : OutA(full, buf, size);
                    if (filePart != 0 && r < size)
                        M.Write32(filePart, buf + (uint)(full.LastIndexOf('\\') + 1) * (wide ? 2u : 1u));
                    return r;
                }
            }

        return Fail(ERROR_FILE_NOT_FOUND);
    }

    public static Encoding CpEncoding(uint cp) => cp switch
    {
        0 or 3 => Emulator.Ansi, // CP_ACP, CP_THREAD_ACP
        1 => ConsoleIO.Enc(437), // CP_OEMCP
        2 => Emulator.Ansi, // CP_MACCP
        _ => ConsoleIO.Enc(cp),
    };
    public static ushort CType1(char c)
    {
        ushort f = 0;
        if (char.IsUpper(c))
            f |= 1;
        if (char.IsLower(c))
            f |= 2;
        if (char.IsDigit(c) && c < 128)
            f |= 4;
        if (char.IsWhiteSpace(c))
            f |= 8;
        if (char.IsPunctuation(c) || char.IsSymbol(c))
            f |= 0x10;
        if (char.IsControl(c))
            f |= 0x20;
        if (c == ' ' || c == '\t')
            f |= 0x40;
        if (char.IsAsciiHexDigit(c))
            f |= 0x80;
        if (char.IsLetter(c))
            f |= 0x100;
        if (c != 0 || true)
            f |= 0x200;
        return f;
    }

    public static string MapString(uint flags, string s) => (flags & 0x200) != 0 ? s.ToUpperInvariant() : (flags & 0x100) != 0 ? s.ToLowerInvariant() : s;
    public static int LCMapW(uint flags, uint src, int len, uint dst, int dstLen)
    {
        string s = len < 0 ? M.ReadUtf16(src) + "\0" : M.ReadUtf16(src, len).PadRight(len, '\0');
        if ((flags & 0x400) != 0) // LCMAP_SORTKEY: simple byte sequence
        {
            var key = Encoding.BigEndianUnicode.GetBytes(s.ToUpperInvariant().TrimEnd('\0')).Concat(new byte[] { 0 }).ToArray();
            if (dstLen == 0)
                return key.Length;
            M.Write(dst, key.AsSpan(0, Math.Min(key.Length, dstLen)));
            return key.Length;
        }

        string r = MapString(flags, s);
        if (dstLen == 0)
            return r.Length;
        if (r.Length > dstLen)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        M.WriteUtf16(dst, r, false);
        return r.Length;
    }

    public static int Cmp3(string a, string b, uint flags)
    {
        var opt = (flags & 1) != 0 ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        int r = string.Compare(a, b, opt);
        return r < 0 ? 1 : r > 0 ? 3 : 2;
    }

    public static string ReadW(uint p, int n) => n < 0 ? M.ReadUtf16(p) : M.ReadUtf16(p, n);
    public static string ReadA(uint p, int n) => n < 0 ? A(p) : Emulator.Ansi.GetString(M.ReadBytes(p, n)).Split('\0')[0];
    // ------------------------------------------------------------------ Locale (from --lang / the host, ANSI 1252)

    /// <summary>The default locale (system, user and UI language are the same).</summary>
    public static LocaleData DefaultLocale => E.Options.Locale;
    public static uint DefaultLcid => E.Options.Locale.Lcid;

    /// <summary>Locale and UI language of the (single) thread; SetThreadLocale/SetThreadUILanguage change them.</summary>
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
        0x28 => l.TimeFormat.Contains("tt") ? "AM" : "",
        0x29 => l.TimeFormat.Contains("tt") ? "PM" : "",
        >= 0x2A and <= 0x30 => l.DayNames[(type & 0xFF) - 0x2A],
        >= 0x31 and <= 0x37 => Abbrev(l.DayNames[(type & 0xFF) - 0x31], l),
        >= 0x38 and <= 0x43 => l.MonthNames[(type & 0xFF) - 0x38],
        >= 0x44 and <= 0x4F => Abbrev(l.MonthNames[(type & 0xFF) - 0x44], l),
        0x50 => "",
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

    static string Abbrev(string name, LocaleData l) => l.LanguageCode == "en" || name.Length <= 3 ? name[..Math.Min(3, name.Length)] : name[..3] + (l.LanguageCode == "de" ? "" : ".");

    public static int LocaleInfo(uint type, uint buf, int size, bool wide) => LocaleInfo(DefaultLocale, type, buf, size, wide);

    public static int LocaleInfo(LocaleData locale, uint type, uint buf, int size, bool wide)
    {
        string? v = LocaleValue(locale, type);
        if (v == null)
        {
            E.LastError = 1004;
            return 0;
        } // ERROR_INVALID_FLAGS

        if ((type & 0x20000000) != 0) // LOCALE_RETURN_NUMBER
        {
            uint num = uint.TryParse(v, NumberStyles.HexNumber, null, out var hx) && (type & 0xFF) == 1 ? hx : uint.TryParse(v, out var n) ? n : 0;
            if (size == 0)
                return wide ? 2 : 4;
            M.Write32(buf, num);
            return wide ? 2 : 4;
        }

        if (size == 0)
            return v.Length + 1;
        if (size < v.Length + 1)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        if (wide)
            M.WriteUtf16(buf, v);
        else
            E.WriteAnsiString(buf, v);
        return v.Length + 1;
    }

    public static string DateOrTime(uint st, string fmt, bool date) => DateOrTime(DefaultLocale, st, fmt, date);

    /// <summary>Formats a SYSTEMTIME (0 = now) with a Windows date/time picture and the locale's names.</summary>
    public static string DateOrTime(LocaleData l, uint st, string fmt, bool date)
    {
        var t = st == 0 ? DateTime.Now : ReadSystemTime(st, DateTimeKind.Local);
        var dtf = (DateTimeFormatInfo)CultureInfo.InvariantCulture.DateTimeFormat.Clone();
        var days = l.DayNames;
        dtf.DayNames = [days[6], days[0], days[1], days[2], days[3], days[4], days[5]]; // .NET starts with Sunday
        dtf.AbbreviatedDayNames = dtf.DayNames.Select(d => Abbrev(d, l)).ToArray();
        dtf.MonthNames = [.. l.MonthNames, ""];
        dtf.AbbreviatedMonthNames = [.. l.MonthNames.Select(m => Abbrev(m, l)), ""];
        dtf.MonthGenitiveNames = dtf.MonthNames;
        dtf.AbbreviatedMonthGenitiveNames = dtf.AbbreviatedMonthNames;
        dtf.AMDesignator = "AM";
        dtf.PMDesignator = "PM";
        dtf.DateSeparator = "/"; // separators in a Windows picture are literal characters
        dtf.TimeSeparator = ":";
        string netFmt = fmt.Replace("gg", "g");
        if (netFmt.Length == 1) netFmt = "%" + netFmt; // a single letter is a standard format in .NET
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
            return s.Length + 1;
        if (size < s.Length + 1)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        if (wide)
            M.WriteUtf16(buf, s);
        else
            E.WriteAnsiString(buf, s);
        return s.Length + 1;
    }

    public static readonly Stopwatch Uptime = Stopwatch.StartNew();
    public static readonly long BootTicks = Environment.TickCount64;
    public static uint ModuleHandle(string? name)
    {
        if (name == null)
            return E.MainModule.Base;
        string file = Path.GetFileName(name.Replace('\\', '/'));
        if (!Path.HasExtension(file))
            file += ".dll";
        var m = E.Modules.FirstOrDefault(x => string.Equals(x.Name, file, StringComparison.OrdinalIgnoreCase));
        if (m != null)
            return m.Base;
        if (string.Equals(file, E.MainModule.Name, StringComparison.OrdinalIgnoreCase))
            return E.MainModule.Base;
        // System libraries are always loaded on Windows
        string n = ApiRegistry.NormalizeDll(file);
        if (n is "kernel32.dll" or "ntdll.dll" or "kernelbase.dll")
            return E.LoadModule(file)?.Base ?? 0;
        return Fail(ERROR_MOD_NOT_FOUND);
    }

    public static bool ModuleHandleEx(uint flags, uint name, uint ph, bool wide)
    {
        uint h;
        if ((flags & 4) != 0) // GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS
        {
            var m = E.Modules.FirstOrDefault(x => x.Image != null && name >= x.Base && name < x.Base + x.Image.SizeOfImage);
            h = m?.Base ?? (name >= ApiRegistry.ThunkBase ? E.Modules.FirstOrDefault(x => x.Image == null)?.Base ?? 0 : 0);
        }
        else
            h = ModuleHandle(name == 0 ? null : Utf16OrAnsi(name, wide));
        if (ph != 0)
            M.Write32(ph, h);
        return h != 0 || FailB(ERROR_MOD_NOT_FOUND);
    }

    public static string ModulePath(uint hModule)
    {
        var m = E.ModuleByHandle(hModule);
        if (m == null)
            return "";
        if (m == E.MainModule)
            return E.ExeWinPath;
        return m.Image != null ? E.Paths.ToWin(m.HostPath) : @"C:\windows\system32\" + m.Name.ToLowerInvariant();
    }

    public static uint LoadLib(string name)
    {
        var m = E.LoadModule(name);
        if (m == null)
        {
            if (E.Options.Trace)
                E.Log($"[load] LoadLibrary(\"{name}\") – not found");
            return Fail(ERROR_MOD_NOT_FOUND);
        }

        E.InitializeModules();
        return m.Base;
    }

    public static uint AllocAnsiCp(string s)
    {
        var b = Emulator.Ansi.GetBytes(s);
        uint a = E.ProcessHeap.Alloc((uint)b.Length + 1);
        M.Write(a, b);
        M.Write8(a + (uint)b.Length, 0);
        return a;
    }

    public static IEnumerable<string> EnvLines() => E.Environment.Select(kv => kv.Key + "=" + kv.Value);
    public static string ExpandEnv(string s) => System.Text.RegularExpressions.Regex.Replace(s, "%([^%]+)%", m => E.Environment.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
    public static bool FillVersion(uint p, bool wide)
    {
        uint size = M.Read32(p);
        var ver = E.Options.WindowsVersion;
        M.Write32(p + 4, (uint)ver.Major);
        M.Write32(p + 8, (uint)ver.Minor);
        M.Write32(p + 12, (uint)ver.Build);
        M.Write32(p + 16, 2);
        uint csd = p + 20;
        if (wide)
            M.Fill(csd, 0, 256);
        else
            M.Fill(csd, 0, 128);
        uint ext = csd + (wide ? 256u : 128u);
        if (size >= (wide ? 284u : 156u))
        {
            M.Fill(ext, 0, 8);
            M.Write8(ext + 6, 1);
        }

        return true;
    }

    public static bool NameOut(string s, uint buf, uint pSize, bool wide, bool countIncludesNul = false)
    {
        uint size = M.Read32(pSize);
        if (size < s.Length + 1)
        {
            M.Write32(pSize, (uint)s.Length + 1);
            return FailB(ERROR_INSUFFICIENT_BUFFER);
        }

        if (wide)
            M.WriteUtf16(buf, s);
        else
            E.WriteAnsiString(buf, s);
        M.Write32(pSize, (uint)s.Length + (countIncludesNul ? 1u : 0u));
        return true;
    }

    public static uint FormatMsg(uint flags, uint source, uint msgId, uint buf, uint size, bool wide)
    {
        string text;
        if ((flags & 0x400) != 0)
            text = wide ? U(source) : A(source); // FROM_STRING
        else
            text = SystemMessage(msgId) + "\r\n";
        if ((flags & 0x100) != 0) // ALLOCATE_BUFFER
        {
            uint p = wide ? E.AllocUtf16(text) : AllocAnsiCp(text);
            M.Write32(buf, p);
            return (uint)text.Length;
        }

        if (size < text.Length + 1)
            return Fail(ERROR_INSUFFICIENT_BUFFER);
        if (wide)
            M.WriteUtf16(buf, text);
        else
            E.WriteAnsiString(buf, text);
        return (uint)text.Length;
    }

    public static string SystemMessage(uint code) => code switch
    {
        0 => "The operation completed successfully.",
        2 => "The system cannot find the file specified.",
        3 => "The system cannot find the path specified.",
        5 => "Access is denied.",
        6 => "The handle is invalid.",
        8 => "Not enough memory resources are available.",
        32 => "The process cannot access the file because it is being used by another process.",
        50 => "The request is not supported.",
        80 => "The file exists.",
        87 => "The parameter is incorrect.",
        122 => "The data area passed to a system call is too small.",
        126 => "The specified module could not be found.",
        127 => "The specified procedure could not be found.",
        183 => "Cannot create a file when that file already exists.",
        _ => $"Error {code}",
    };
    public static bool DiskFree(uint avail, uint total, uint free)
    {
        var d = new DriveInfo(E.Paths.CDrive);
        if (avail != 0)
            M.Write64(avail, (ulong)d.AvailableFreeSpace);
        if (total != 0)
            M.Write64(total, (ulong)d.TotalSize);
        if (free != 0)
            M.Write64(free, (ulong)d.TotalFreeSpace);
        return true;
    }

    public const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
    public static uint CreateFileCore(string winPath, uint access, uint disp, uint flags)
    {
        string host = E.Paths.ToHost(winPath);
        if (host is "CON" or "CONOUT$")
            return E.Handles.Add(new FileObject { Console = ConsoleKind.Out });
        if (host == "CONIN$")
            return E.Handles.Add(new FileObject { Console = ConsoleKind.In });
        if (host == "NUL")
            return E.Handles.Add(new FileObject { Stream = Stream.Null, HostPath = "NUL" });
        try
        {
            if (Directory.Exists(host))
            {
                if ((flags & 0x02000000) == 0)
                    return FailHandle(ERROR_ACCESS_DENIED); // FILE_FLAG_BACKUP_SEMANTICS missing
                return E.Handles.Add(new FileObject { HostPath = host, IsDirectory = true });
            }

            bool exists = File.Exists(host);
            FileMode mode = disp switch
            {
                1 => FileMode.CreateNew, // CREATE_NEW
                2 => FileMode.Create, // CREATE_ALWAYS
                3 => FileMode.Open, // OPEN_EXISTING
                4 => FileMode.OpenOrCreate, // OPEN_ALWAYS
                5 => FileMode.Truncate, // TRUNCATE_EXISTING
                _ => FileMode.Open,
            };
            bool write = (access & (GENERIC_WRITE | 0x10000000 | 0x2 | 0x4 | 0x100)) != 0;
            bool read = (access & (GENERIC_READ | 0x10000000 | 0x1)) != 0 || !write;
            FileAccess fa = read && write ? FileAccess.ReadWrite : write ? FileAccess.Write : FileAccess.Read;
            if (fa == FileAccess.Read && mode is FileMode.Create or FileMode.CreateNew or FileMode.OpenOrCreate or FileMode.Truncate)
                fa = FileAccess.ReadWrite;
            var fs = new FileStream(host, mode, fa, FileShare.ReadWrite | FileShare.Delete);
            uint h = E.Handles.Add(new FileObject { Stream = fs, HostPath = host, DeleteOnClose = (flags & 0x04000000) != 0 });
            E.LastError = exists && (disp == 2 || disp == 4) ? ERROR_ALREADY_EXISTS : 0;
            return h;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (E.Options.Trace)
                E.Log($"[file] CreateFile(\"{winPath}\" -> \"{host}\") failed: {ex.Message}");
            return FailHandle(File.Exists(host) && disp == 1 ? ERROR_FILE_EXISTS : ErrorFromException(ex));
        }
    }

    public static uint FailHandle(uint err)
    {
        E.LastError = err;
        return INVALID_HANDLE_VALUE;
    }

    public static uint Attributes(FileSystemInfo i)
    {
        if (i is DirectoryInfo)
            return 0x10;
        uint a = 0x20;
        if (i is FileInfo fi && fi.IsReadOnly)
            a |= 1;
        if (i.Name.StartsWith('.'))
            a |= 2;
        return a;
    }

    public static bool DeleteFileCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (!File.Exists(h))
            return FailB(ERROR_FILE_NOT_FOUND);
        try
        {
            File.Delete(h);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static bool MoveCore(string from, string? to, uint flags)
    {
        try
        {
            string f = E.Paths.ToHost(from);
            if (to == null)
            {
                File.Delete(f);
                return true;
            }

            string t = E.Paths.ToHost(to);
            if (Directory.Exists(f))
                Directory.Move(f, t);
            else
                File.Move(f, t, (flags & 1) != 0);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static bool CopyCore(string a, string b, bool failIfExists)
    {
        try
        {
            File.Copy(E.Paths.ToHost(a), E.Paths.ToHost(b), !failIfExists);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static bool CreateDirCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (Directory.Exists(h) || File.Exists(h))
            return FailB(ERROR_ALREADY_EXISTS);
        if (!Directory.Exists(Path.GetDirectoryName(h.TrimEnd('/')) ?? "/"))
            return FailB(ERROR_PATH_NOT_FOUND);
        try
        {
            Directory.CreateDirectory(h);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static bool RemoveDirCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (!Directory.Exists(h))
            return FailB(ERROR_PATH_NOT_FOUND);
        if (Directory.EnumerateFileSystemEntries(h).Any())
            return FailB(ERROR_DIR_NOT_EMPTY);
        try
        {
            Directory.Delete(h);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static uint AttrCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (Directory.Exists(h))
            return 0x10;
        if (File.Exists(h))
            return Attributes(new FileInfo(h));
        E.LastError = ERROR_FILE_NOT_FOUND;
        return 0xFFFFFFFF;
    }

    public static bool AttrExCore(string w, uint d)
    {
        string h = E.Paths.ToHost(w);
        FileSystemInfo info = Directory.Exists(h) ? new DirectoryInfo(h) : new FileInfo(h);
        if (!info.Exists)
            return FailB(ERROR_FILE_NOT_FOUND);
        M.Write32(d, Attributes(info));
        M.Write64(d + 4, ToFileTime(info.CreationTimeUtc));
        M.Write64(d + 12, ToFileTime(info.LastAccessTimeUtc));
        M.Write64(d + 20, ToFileTime(info.LastWriteTimeUtc));
        long len = info is FileInfo fi ? fi.Length : 0;
        M.Write32(d + 28, (uint)(len >> 32));
        M.Write32(d + 32, (uint)len);
        return true;
    }

    public static bool SetCwd(string w)
    {
        string h = E.Paths.ToHost(w);
        if (!Directory.Exists(h))
            return FailB(ERROR_PATH_NOT_FOUND);
        Directory.SetCurrentDirectory(h);
        return true;
    }

    public static string FullWinPath(string w)
    {
        string host = E.Paths.ToHost(w);
        if (host is "CON" or "NUL" or "CONIN$" or "CONOUT$")
            return @"\\.\" + host;
        return E.Paths.ToWin(Path.GetFullPath(host));
    }

    public static uint TempName(string dir, string prefix, uint unique, uint buf, bool wide)
    {
        uint n = unique != 0 ? unique : (uint)Random.Shared.Next(1, 0xFFFF);
        string name = dir.TrimEnd('\\') + "\\" + (prefix.Length > 3 ? prefix[..3] : prefix) + n.ToString("X4") + ".tmp";
        if (unique == 0)
        {
            try
            {
                File.WriteAllBytes(E.Paths.ToHost(name), []);
            }
            catch
            {
            }
        }

        if (wide)
            M.WriteUtf16(buf, name);
        else
            E.WriteAnsiString(buf, name);
        return n;
    }

    public static uint FindFirst(string winPattern, uint data, bool wide)
    {
        string host = E.Paths.ToHost(winPattern);
        string dir = Path.GetDirectoryName(host)is { Length: > 0 } d ? d : ".";
        string pat = Path.GetFileName(host);
        if (!Directory.Exists(dir))
            return FailHandle(ERROR_PATH_NOT_FOUND);
        var entries = new List<string>();
        if (pat is "*" or "*.*")
        {
            entries.Add(".");
            entries.Add("..");
        }

        var opts = new EnumerationOptions
        {
            MatchCasing = MatchCasing.CaseInsensitive,
            MatchType = MatchType.Win32,
            AttributesToSkip = 0
        };
        try
        {
            entries.AddRange(Directory.EnumerateFileSystemEntries(dir, pat == "*.*" ? "*" : pat, opts).Select(Path.GetFileName)!);
        }
        catch (Exception ex)
        {
            return FailHandle(ErrorFromException(ex));
        }

        var en = entries.GetEnumerator();
        if (!en.MoveNext())
            return FailHandle(ERROR_FILE_NOT_FOUND);
        var fo = new FindObject
        {
            Entries = en,
            Dir = dir
        };
        FillFindData(fo, data, wide);
        return E.Handles.Add(fo);
    }

    public static bool FindNext(uint h, uint data, bool wide)
    {
        var fo = E.Handles.Get<FindObject>(h);
        if (fo == null)
            return FailB(ERROR_INVALID_HANDLE);
        if (!fo.Entries.MoveNext())
            return FailB(ERROR_NO_MORE_FILES);
        FillFindData(fo, data, wide);
        return true;
    }

    public static void FillFindData(FindObject fo, uint d, bool wide)
    {
        string name = fo.Entries.Current;
        string full = Path.Combine(fo.Dir, name);
        FileSystemInfo info = Directory.Exists(full) ? new DirectoryInfo(full) : new FileInfo(full);
        M.Fill(d, 0, wide ? 592u : 320u);
        M.Write32(d, Attributes(info));
        M.Write64(d + 4, ToFileTime(info.CreationTimeUtc));
        M.Write64(d + 12, ToFileTime(info.LastAccessTimeUtc));
        M.Write64(d + 20, ToFileTime(info.LastWriteTimeUtc));
        long len = info is FileInfo fi && fi.Exists ? fi.Length : 0;
        M.Write32(d + 28, (uint)(len >> 32));
        M.Write32(d + 32, (uint)len);
        if (wide)
            M.WriteUtf16(d + 44, name.Length > 259 ? name[..259] : name);
        else
            E.WriteAnsiString(d + 44, name.Length > 259 ? name[..259] : name);
    }

    public // ------------------------------------------------------------------ INI files (GetPrivateProfileString & co.)
    static string IniPath(string? file)
    {
        if (string.IsNullOrEmpty(file)) file = "win.ini";
        if (!file.Contains('\\') && !file.Contains('/'))
            file = @"C:\windows\" + file;
        return E.Paths.ToHost(file);
    }

    public static List<(string section, List<(string key, string value)> entries)> ReadIni(string path)
    {
        var result = new List<(string, List<(string, string)>)>();
        if (!File.Exists(path))
            return result;
        List<(string, string)>? cur = null;
        foreach (var raw in File.ReadAllLines(path, Emulator.Ansi))
        {
            string line = raw.Trim();
            if (line.StartsWith('[') && line.Contains(']'))
            {
                cur = [];
                result.Add((line[1..line.IndexOf(']')].Trim(), cur));
            }
            else if (cur != null && line.Contains('=') && !line.StartsWith(';'))
            {
                int eq = line.IndexOf('=');
                string v = line[(eq + 1)..].Trim();
                if (v.Length >= 2 && v[0] == '"' && v[^1] == '"')
                    v = v[1..^1];
                cur.Add((line[..eq].Trim(), v));
            }
        }

        return result;
    }

    public static string IniGet(string? app, string? key, string def, string? file)
    {
        var ini = ReadIni(IniPath(file));
        if (app == null)
            return string.Join("\0", ini.Select(s => s.section)) + (ini.Count > 0 ? "\0" : "");
        var sec = ini.FirstOrDefault(s => string.Equals(s.section, app, StringComparison.OrdinalIgnoreCase));
        if (sec.entries == null)
            return def;
        if (key == null)
            return string.Join("\0", sec.entries.Select(e => e.key)) + (sec.entries.Count > 0 ? "\0" : "");
        var hit = sec.entries.FirstOrDefault(e => string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase));
        return hit.key != null ? hit.value : def;
    }

    public static uint IniOut(string value, uint buf, uint size, bool wide, bool multi)
    {
        if (size == 0)
            return 0;
        int n = Math.Min(value.Length, (int)size - (multi ? 2 : 1));
        string s = value[..Math.Max(n, 0)];
        if (wide)
            M.WriteUtf16(buf, s);
        else
            E.WriteAnsiString(buf, s);
        if (multi)
        {
            if (wide)
                M.Write16(buf + (uint)(s.Length + 1) * 2, 0);
            else
                M.Write8(buf + (uint)s.Length + 1, 0);
        }

        return (uint)s.Length;
    }

    public static bool IniWrite(string app, string? key, string? value, string file)
    {
        string path = IniPath(file);
        var ini = ReadIni(path);
        var idx = ini.FindIndex(s => string.Equals(s.section, app, StringComparison.OrdinalIgnoreCase));
        if (key == null)
        {
            if (idx >= 0)
                ini.RemoveAt(idx);
        }
        else
        {
            if (idx < 0)
            {
                ini.Add((app, []));
                idx = ini.Count - 1;
            }

            var entries = ini[idx].entries;
            int k = entries.FindIndex(e => string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase));
            if (value == null)
            {
                if (k >= 0)
                    entries.RemoveAt(k);
            }
            else if (k >= 0)
                entries[k] = (key, value);
            else
                entries.Add((key, value));
        }

        var sb = new StringBuilder();
        foreach (var(s, e)in ini)
        {
            sb.Append('[').Append(s).Append("]\r\n");
            foreach (var(k, v)in e)
                sb.Append(k).Append('=').Append(v).Append("\r\n");
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, sb.ToString(), Emulator.Ansi);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static Heap HeapOf(uint h) => E.Heaps.TryGetValue(h, out var heap) ? heap : E.ProcessHeap;
    public static Heap? OwnerHeap(uint p) => E.Heaps.Values.FirstOrDefault(x => x.Owns(p));
    public static readonly Dictionary<string, uint> Named = new(StringComparer.Ordinal);
    public static uint NamedObject(string? name, Func<object> create)
    {
        if (name != null && Named.TryGetValue(name, out var h))
        {
            E.LastError = ERROR_ALREADY_EXISTS;
            return h;
        }

        h = E.Handles.Add(create());
        if (name != null)
            Named[name] = h;
        E.LastError = 0;
        return h;
    }

    public static uint FindNamed(string name) => Named.TryGetValue(name, out var h) ? h : Fail(ERROR_FILE_NOT_FOUND);
    public const uint WAIT_OBJECT_0 = 0, WAIT_TIMEOUT = 0x102, WAIT_FAILED = 0xFFFFFFFF, INFINITE = 0xFFFFFFFF;
    public static bool TryAcquire(uint h)
    {
        switch (E.Handles.Get(h))
        {
            case EventObject e:
                if (!e.Signaled)
                    return false;
                if (!e.ManualReset)
                    e.Signaled = false;
                return true;
            case MutexObject m:
                m.Count++;
                return true; // single-threaded: the owner is always the current thread
            case SemaphoreObject s:
                if (s.Count <= 0)
                    return false;
                s.Count--;
                return true;
            case ThreadObject t:
                if (!t.Finished && t.Id != 0 && E.State.ContainsKey("suspended:" + h))
                    RunSuspendedThread(h);
                return true;
            case ProcessObject:
                return true;
            case FileObject:
                return true;
            default:
                return h == 0xFFFFFFFF || h == 0xFFFFFFFE;
        }
    }

    public // ------------------------------------------------------------------ TLS / FLS
    const uint TlsSlots = 0xE10;
    public static readonly bool[] TlsUsed = new bool[64];
    public static readonly List<uint> Fls = [];
    public // ------------------------------------------------------------------ Threads (sequential)
    sealed class ThreadExit(uint code) : Exception
    {
        public uint Code { get; } = code;
    }

    public static int _threadDepth;
    public static uint _nextThreadId = 0x3000;
    public static uint StartThread(uint start, uint param, uint flags, uint pId, bool stdcall)
    {
        var t = new ThreadObject
        {
            Id = _nextThreadId += 4
        };
        uint h = E.Handles.Add(t);
        if (pId != 0)
            M.Write32(pId, t.Id);
        E.State["thread:" + h] = (start, param);
        if ((flags & 4) != 0)
        {
            E.State["suspended:" + h] = true;
            return h;
        } // CREATE_SUSPENDED

        RunThread(h);
        return h;
    }

    public static void RunSuspendedThread(uint h)
    {
        E.State.Remove("suspended:" + h);
        RunThread(h);
    }

    public static void RunThread(uint h)
    {
        var t = (ThreadObject)E.Handles.Get(h)!;
        var(start, param) = ((uint, uint))E.State["thread:" + h];
        if (E.Options.Trace)
            E.Log($"[thread] thread 0x{t.Id:X} is executed sequentially (start 0x{start:X8})");
        uint stack = E.Space.Allocate(0, 0x40000, true, 0x04, AddressSpace.MEM_PRIVATE, "thread-stack");
        var saved = (uint[])CPU.R.Clone();
        uint savedEip = CPU.Eip;
        _threadDepth++;
        try
        {
            t.ExitCode = E.CallGuestOnStack(start, stack + 0x40000 - 16, param);
        }
        catch (ThreadExit te)
        {
            t.ExitCode = te.Code;
        }
        finally
        {
            _threadDepth--;
            Array.Copy(saved, CPU.R, 8);
            CPU.Eip = savedEip;
            t.Finished = true;
            E.Space.Release(stack);
        }
    }

    public static void EndThreadFromCrt(uint code) => ExitThread.Call(code);
}
