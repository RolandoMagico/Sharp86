using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using System.Globalization;
using System.Text;

namespace Sharp86.Msvcrt;

/// <summary>Shared state and helpers of the Msvcrt implementation (no exports).</summary>
public static partial class MsvcrtShared
{
    public static int ExecUnsupported(string what)
    {
        E.Log($"sharp86: {what} – starting other programs is not supported.");
        SetErrno(2);
        return -1;
    }

    public const uint CxxExceptionCode = 0xE06D7363;
    public static readonly Stack<(uint obj, uint throwInfo)> CurrentExceptions = new();
    public static readonly Dictionary<uint, uint> ParentEsp = new();
    public static bool TypeMatches(uint handler, uint catchable)
    {
        uint adjectives = M.Read32(handler);
        uint hType = M.Read32(handler + 4);
        if (hType == 0 || M.Read8(hType + 8) == 0)
            return true; // catch(...)
        uint cType = M.Read32(catchable + 4);
        if (hType != cType && M.ReadAnsi(hType + 8) != M.ReadAnsi(cType + 8))
            return false;
        uint props = M.Read32(catchable);
        if ((props & 2) != 0 && (adjectives & 8) == 0)
            return false; // catchable by reference only
        return true;
    }

    public static uint AdjustPointer(uint obj, uint ct)
    {
        int mdisp = (int)M.Read32(ct + 8), pdisp = (int)M.Read32(ct + 12), vdisp = (int)M.Read32(ct + 16);
        uint p = (uint)(obj + mdisp);
        if (pdisp >= 0)
        {
            uint vbtable = M.Read32((uint)(obj + pdisp));
            p += (uint)((int)M.Read32((uint)(vbtable + vdisp)) + pdisp);
        }

        return p;
    }

    public static void CatchIt(ApiCall c, uint rec, uint rn, uint unwindMap, uint tryEntry, uint handler, uint ct, uint obj, uint throwInfo)
    {
        uint framePtr = rn + 12;
        uint adjectives = M.Read32(handler);
        uint hType = M.Read32(handler + 4);
        int disp = (int)M.Read32(handler + 8);
        // 1. Copy the exception object into the catch variable
        if (hType != 0 && M.Read8(hType + 8) != 0 && disp != 0)
        {
            uint dst = (uint)(framePtr + disp);
            uint src = AdjustPointer(obj, ct);
            uint props = M.Read32(ct);
            uint size = M.Read32(ct + 20), copy = M.Read32(ct + 24);
            if ((adjectives & 8) != 0)
                M.Write32(dst, src); // reference
            else if ((props & 1) != 0 || copy == 0)
                M.Copy(dst, src, size); // simple type / trivially copyable
            else
            {
                CPU.R[X86Cpu.ECX] = dst; // thiscall copy constructor
                if ((props & 4) != 0)
                    E.CallGuest(copy, src, 1);
                else
                    E.CallGuest(copy, src);
            }
        }

        // 2. Unwind inner frames, 3. run local destructors down to the try block
        E.Unwind(rn, rec);
        FrameUnwindToState(rn, unwindMap, (int)M.Read32(tryEntry));
        M.Write32(rn + 8, M.Read32(tryEntry + 4) + 1);
        // 4. Call the catch funclet (returns the continuation address in EAX).
        //    Funclets (e.g. from Clang) overwrite the saved ESP [rn-4]; remember the original value.
        uint parentEsp = ParentEsp.TryGetValue(rn, out var saved) ? saved : M.Read32(rn - 4);
        ParentEsp[rn] = parentEsp;
        CurrentExceptions.Push((obj, throwInfo));
        uint continuation;
        try
        {
            continuation = CallWithFrame(M.Read32(handler + 12), framePtr);
        }
        finally
        {
            CurrentExceptions.Pop();
        }

        // 5. Destroy the exception object
        uint dtor = M.Read32(throwInfo + 4);
        if (dtor != 0 && obj != 0)
        {
            CPU.R[X86Cpu.ECX] = obj;
            E.CallGuest(dtor);
        }

        // 6. Continue after the try/catch
        ParentEsp.Remove(rn);
        M.Write32(rn - 4, parentEsp);
        M.Write32(E.TebAddr, rn);
        CPU.R[X86Cpu.EBP] = framePtr;
        CPU.R[X86Cpu.ESP] = parentEsp;
        CPU.Eip = continuation;
        c.ControlTransferred = true;
    }

    public static void FrameUnwindToState(uint rn, uint unwindMap, int target)
    {
        int state = (int)M.Read32(rn + 8);
        int guard = 0;
        while (state > target && state >= 0 && guard++ < 10000)
        {
            uint entry = unwindMap + (uint)state * 8;
            int next = (int)M.Read32(entry);
            uint action = M.Read32(entry + 4);
            M.Write32(rn + 8, (uint)next);
            if (action != 0)
                CallWithFrame(action, rn + 12);
            state = next;
        }

        M.Write32(rn + 8, (uint)target);
    }

    public static uint StaticBuf(string key, uint size)
    {
        if (!E.State.TryGetValue("crtbuf:" + key, out var p))
            E.State["crtbuf:" + key] = p = E.ProcessHeap.Alloc(size, true);
        return (uint)p;
    }

    public static int ToLowerC(int c) => c >= 'A' && c <= 'Z' ? c + 32 : c;
    public static int ToUpperC(int c) => c >= 'a' && c <= 'z' ? c - 32 : c;
    public static uint _strtokState;
    public static uint StrTok(uint s, uint delim, ref uint state)
    {
        if (s == 0)
            s = state;
        if (s == 0)
            return 0;
        s += strspn.Call(s, delim);
        if (M.Read8(s) == 0)
        {
            state = 0;
            return 0;
        }

        uint end = s + strcspn.Call(s, delim);
        if (M.Read8(end) == 0)
            state = 0;
        else
        {
            M.Write8(end, 0);
            state = end + 1;
        }

        return s;
    }

    public static readonly string[] ErrStrings = ["No error", "Operation not permitted", "No such file or directory", "No such process", "Interrupted function call", "Input/output error", "No such device or address", "Arg list too long", "Exec format error", "Bad file descriptor", "No child processes", "Resource temporarily unavailable", "Not enough space", "Permission denied", "Bad address", "Unknown error", "Resource device", "File exists", "Improper link", "No such device", "Not a directory", "Is a directory", "Invalid argument", "Too many open files in system", "Too many open files", "Inappropriate I/O control operation", "Unknown error", "File too large", "No space left on device", "Invalid seek", "Read-only file system", "Too many links", "Broken pipe", "Domain error", "Result too large", "Unknown error", "Resource deadlock avoided", "Unknown error", "Filename too long", "No locks available", "Function not implemented", "Directory not empty", "Illegal byte sequence"];
    public static string ErrStr(int e) => e >= 0 && e < ErrStrings.Length ? ErrStrings[e] : "Unknown error";
    public static uint _wcstokState;
    public // ------------------------------------------------------------------ ctype (char)
    static int CT(int c) => c is >= -1 and <= 255 ? (c < 0 ? 0 : CType(c)) : 0;
    public // ------------------------------------------------------------------ Number conversion
    static long ParseInteger(string s, int radix, out int consumed, bool unsignedResult, out bool overflow)
    {
        int i = 0;
        overflow = false;
        while (i < s.Length && char.IsWhiteSpace(s[i]))
            i++;
        bool neg = false;
        if (i < s.Length && (s[i] == '+' || s[i] == '-'))
        {
            neg = s[i] == '-';
            i++;
        }

        if ((radix == 0 || radix == 16) && i + 1 < s.Length && s[i] == '0' && (s[i + 1] == 'x' || s[i + 1] == 'X') && i + 2 < s.Length && char.IsAsciiHexDigit(s[i + 2]))
        {
            radix = 16;
            i += 2;
        }
        else if (radix == 0)
            radix = i < s.Length && s[i] == '0' ? 8 : 10;
        int start = i;
        ulong v = 0;
        while (i < s.Length)
        {
            int d = char.IsAsciiDigit(s[i]) ? s[i] - '0' : char.IsAsciiLetter(s[i]) ? char.ToLowerInvariant(s[i]) - 'a' + 10 : 99;
            if (d >= radix)
                break;
            ulong nv = unchecked(v * (ulong)radix + (ulong)d);
            if (nv / (ulong)radix != v && !overflow)
                overflow = true;
            v = nv;
            i++;
        }

        consumed = i == start ? 0 : i;
        return neg ? unchecked(-(long)v) : (long)v;
    }

    public static string AnsiAt(uint p, int max = 512) => M.ReadAnsi(p, max);
    public static void EndPtr(uint pEnd, uint s, int consumed, int charSize)
    {
        if (pEnd != 0)
            M.Write32(pEnd, s + (uint)(consumed * charSize));
    }

    public static string ToRadix(ulong v, int radix)
    {
        if (v == 0)
            return "0";
        var sb = new StringBuilder();
        while (v > 0)
        {
            int d = (int)(v % (ulong)radix);
            sb.Insert(0, (char)(d < 10 ? '0' + d : 'a' + d - 10));
            v /= (ulong)radix;
        }

        return sb.ToString();
    }

    public static uint ItoaOut(string s, uint buf)
    {
        E.WriteAnsiString(buf, s);
        return buf;
    }

    public static uint CvtCore(double v, int digits, uint pDec, uint pSign, bool fixedMode)
    {
        M.Write32(pSign, v < 0 ? 1u : 0u);
        v = Math.Abs(v);
        string s;
        int dec;
        if (v == 0)
        {
            s = new string ('0', Math.Max(digits, 1));
            dec = fixedMode ? 1 : 0;
        }
        else
        {
            int exp = (int)Math.Floor(Math.Log10(v)) + 1;
            int nd = fixedMode ? Math.Max(exp + digits, 0) : Math.Max(digits, 1);
            string e = v.ToString("E" + Math.Max(nd - 1, 0), System.Globalization.CultureInfo.InvariantCulture);
            int ePos = e.IndexOf('E');
            s = e[..ePos].Replace(".", "");
            dec = int.Parse(e[(ePos + 1)..]) + 1;
            if (nd == 0)
                s = "";
        }

        M.Write32(pDec, (uint)dec);
        uint buf = StaticBuf("cvt", 400);
        E.WriteAnsiString(buf, s.Length > 349 ? s[..349] : s);
        return buf;
    }

    public const uint EXCEPTION_UNWINDING = 2 | 4;
    public const int ContinueExecution = 0, ContinueSearch = 1;
    public sealed record ScopeInfo(uint Records, uint Topmost);
    public static int ExceptHandlerCore(uint rec, uint frame, uint ctx, ScopeInfo scope, ApiCall c)
    {
        uint framePtr = frame + 16;
        if ((M.Read32(rec + 4) & EXCEPTION_UNWINDING) == 0)
        {
            // Search for a filter
            uint ptrs = E.ProcessHeap.Alloc(8);
            M.Write32(ptrs, rec);
            M.Write32(ptrs + 4, ctx);
            M.Write32(frame - 4, ptrs);
            uint level = M.Read32(frame + 12);
            while (level != scope.Topmost)
            {
                uint entry = scope.Records + level * 12;
                uint enclosing = M.Read32(entry), filter = M.Read32(entry + 4), handler = M.Read32(entry + 8);
                if (filter != 0)
                {
                    int result = (int)CallWithFrame(filter, framePtr);
                    if (result < 0)
                        return ContinueExecution; // EXCEPTION_CONTINUE_EXECUTION
                    if (result > 0) // EXCEPTION_EXECUTE_HANDLER
                    {
                        E.Unwind(frame, rec);
                        LocalUnwind(frame, level, scope.Records, framePtr);
                        M.Write32(frame + 12, enclosing);
                        // Jump into the __except block; it reloads ESP itself from [ebp-18h]
                        CPU.R[X86Cpu.EBP] = framePtr;
                        CPU.R[X86Cpu.ESP] = M.Read32(frame - 8);
                        CPU.Eip = handler;
                        c.ControlTransferred = true;
                        return 0;
                    }
                }

                level = enclosing;
            }

            return ContinueSearch;
        }

        LocalUnwind(frame, scope.Topmost, scope.Records, framePtr);
        return ContinueSearch;
    }

    public static uint CallWithFrame(uint fn, uint ebp)
    {
        uint saved = CPU.R[X86Cpu.EBP];
        CPU.R[X86Cpu.EBP] = ebp;
        try
        {
            return E.CallGuest(fn);
        }
        finally
        {
            CPU.R[X86Cpu.EBP] = saved;
        }
    }

    public 
    /// <summary>Runs the __finally blocks down to the target level.</summary>
    static void LocalUnwind(uint frame, uint targetLevel, uint records, uint framePtr)
    {
        int guard = 0;
        while (guard++ < 1000)
        {
            uint level = M.Read32(frame + 12);
            if (level == targetLevel || level == 0xFFFFFFFF || level == 0xFFFFFFFE)
                break;
            uint entry = records + level * 12;
            M.Write32(frame + 12, M.Read32(entry));
            if (M.Read32(entry + 4) == 0)
                CallWithFrame(M.Read32(entry + 8), framePtr); // __finally
        }
    }

    public static uint _data; // block holding the global CRT variables
    public static bool _inited;
    public static readonly List<string> _argv = [];
    public // Offsets inside the data block
    const uint O_errno = 0x00, O_doserrno = 0x04, O_argc = 0x08, O_argv = 0x0C, O_wargv = 0x10, O_environ = 0x14, O_wenviron = 0x18, O_initenv = 0x1C, O_winitenv = 0x20, O_fmode = 0x24, O_commode = 0x28, O_acmdln = 0x2C, O_wcmdln = 0x30, O_pgmptr = 0x34, O_wpgmptr = 0x38, O_mbcurmax = 0x3C, O_pctype = 0x40, O_pwctype = 0x44, O_timezone = 0x48, O_daylight = 0x4C, O_dstbias = 0x50, O_tzname = 0x54, O_huge = 0x60, O_osver = 0x68, O_winver = 0x6C, O_winmajor = 0x70, O_winminor = 0x74, O_lccodepage = 0x78, O_apptype = 0x7C, O_tm = 0x100, O_asctime = 0x140, O_lconv = 0x180, O_ctype = 0x200, O_wctype = 0x410, O_strings = 0x620, O_curexc = 0x700, O_curctx = 0x704, O_pctype_ptr = 0x708;
    public static void EnsureInit()
    {
        if (_inited)
            return;
        _inited = true;
        _data = E.ProcessHeap.Alloc(0x1000, true);
        InitStdio();
        // argv / environ
        _argv.Add(E.ExeWinPath);
        _argv.AddRange(E.Options.Args);
        M.Write32(_data + O_argc, (uint)_argv.Count);
        M.Write32(_data + O_argv, StringArray(_argv, false));
        M.Write32(_data + O_wargv, StringArray(_argv, true));
        RebuildEnviron();
        M.Write32(_data + O_acmdln, Kernel32.GetCommandLineA.Call());
        M.Write32(_data + O_wcmdln, Kernel32.GetCommandLineW.Call());
        M.Write32(_data + O_pgmptr, Kernel32.Kernel32Shared.AllocAnsiCp(E.ExeWinPath));
        M.Write32(_data + O_wpgmptr, E.AllocUtf16(E.ExeWinPath));
        M.Write32(_data + O_mbcurmax, 1);
        M.Write32(_data + O_lccodepage, 1252);
        M.Write64(_data + O_huge, BitConverter.DoubleToUInt64Bits(double.PositiveInfinity));
        M.Write32(_data + O_osver, 19045);
        M.Write32(_data + O_winver, 0x0A00);
        M.Write32(_data + O_winmajor, 10);
        M.Write32(_data + O_winminor, 0);
        // ctype tables ("C" locale); _ctype[0] is EOF, _pctype points to _ctype+1
        uint ct = _data + O_ctype;
        for (int c = 0; c < 256; c++)
            M.Write16(ct + 2 + (uint)c * 2, CType(c));
        M.Write32(_data + O_pctype, ct + 2);
        M.Write32(_data + O_pctype_ptr, ct + 2);
        uint wct = _data + O_wctype;
        for (int c = 0; c < 256; c++)
            M.Write16(wct + (uint)c * 2, CType(c));
        M.Write32(_data + O_pwctype, wct);
        // Time zone
        var tz = TimeZoneInfo.Local;
        M.Write32(_data + O_timezone, (uint)(int)-tz.BaseUtcOffset.TotalSeconds);
        M.Write32(_data + O_daylight, tz.SupportsDaylightSavingTime ? 1u : 0u);
        M.Write32(_data + O_dstbias, unchecked((uint)-3600));
        uint s = _data + O_strings;
        E.WriteAnsiString(s, Abbrev(tz.StandardName));
        E.WriteAnsiString(s + 0x20, Abbrev(tz.DaylightName));
        M.Write32(_data + O_tzname, s);
        M.Write32(_data + O_tzname + 4, s + 0x20);
        // lconv: decimal_point ".", everything else empty
        uint dot = s + 0x40, empty = s + 0x44, chmax = s + 0x48;
        E.WriteAnsiString(dot, ".");
        M.Write8(empty, 0);
        M.Write8(chmax, 127);
        for (uint i = 0; i < 10; i++)
            M.Write32(_data + O_lconv + i * 4, empty);
        M.Write32(_data + O_lconv, dot);
        for (uint i = 0; i < 8; i++)
            M.Write8(_data + O_lconv + 40 + i, 127);
    }

    public static string Abbrev(string name) => name.Length <= 15 ? name : string.Concat(name.Split(' ').Where(w => w.Length > 0).Select(w => w[0]));
    public static ushort CType(int c)
    {
        ushort f = 0;
        if (c >= 'A' && c <= 'Z')
            f |= 0x1 | 0x100;
        if (c >= 'a' && c <= 'z')
            f |= 0x2 | 0x100;
        if (c >= '0' && c <= '9')
            f |= 0x4;
        if (c is ' ' or (>= 9 and <= 13))
            f |= 0x8;
        if (c is ' ' or '\t')
            f |= 0x40;
        if (c is> 32 and < 127 && !char.IsAsciiLetterOrDigit((char)c))
            f |= 0x10;
        if (c < 32 || c == 127)
            f |= 0x20;
        if (char.IsAsciiHexDigit((char)c) && c < 128)
            f |= 0x80;
        return f;
    }

    public static uint StringArray(IList<string> items, bool wide)
    {
        uint arr = E.ProcessHeap.Alloc((uint)(items.Count + 1) * 4, true);
        for (int i = 0; i < items.Count; i++)
            M.Write32(arr + (uint)i * 4, wide ? E.AllocUtf16(items[i]) : Kernel32.Kernel32Shared.AllocAnsiCp(items[i]));
        return arr;
    }

    public static void RebuildEnviron()
    {
        var lines = E.Environment.Select(kv => kv.Key + "=" + kv.Value).ToList();
        uint a = StringArray(lines, false), w = StringArray(lines, true);
        M.Write32(_data + O_environ, a);
        M.Write32(_data + O_initenv, a);
        M.Write32(_data + O_wenviron, w);
        M.Write32(_data + O_winitenv, w);
    }

    public static uint D(uint off)
    {
        EnsureInit();
        return _data + off;
    }

    public static void SetErrno(int v) => M.Write32(D(O_errno), (uint)v);
    public static int GetErrno() => (int)M.Read32(D(O_errno));
    public static readonly Dictionary<uint, List<uint>> OnExitTables = new();
    public static readonly Dictionary<int, uint> Signals = new();
    public // ------------------------------------------------------------------ Environment
    static readonly Dictionary<string, uint> EnvCache = new();
    public static int PutEnv(string s)
    {
        int eq = s.IndexOf('=');
        if (eq <= 0)
            return -1;
        string k = s[..eq], v = s[(eq + 1)..];
        if (v.Length == 0)
            E.Environment.Remove(k);
        else
            E.Environment[k] = v;
        RebuildEnviron();
        return 0;
    }

    public // ------------------------------------------------------------------ Floating-point control
    static uint _fpcw = 0x9001F;
    public // MSVC intrinsics: arguments on the FPU stack instead of the memory stack
    static double Pop() => CPU.FpuPop();
    public static ulong EdxEax => ((ulong)CPU.R[X86Cpu.EDX] << 32) | CPU.R[X86Cpu.EAX];
    public static int Cl => (int)(CPU.R[X86Cpu.ECX] & 0xFF);

    public static uint _randState = 1;
    public static byte[][] MergeSort(byte[][] a, Func<byte[], byte[], int> cmp)
    {
        if (a.Length <= 1)
            return a;
        var l = MergeSort(a[..(a.Length / 2)], cmp);
        var r = MergeSort(a[(a.Length / 2)..], cmp);
        var res = new byte[a.Length][];
        int i = 0, j = 0, k = 0;
        while (i < l.Length && j < r.Length)
            res[k++] = cmp(l[i], r[j]) <= 0 ? l[i++] : r[j++];
        while (i < l.Length)
            res[k++] = l[i++];
        while (j < r.Length)
            res[k++] = r[j++];
        return res;
    }

    public // ------------------------------------------------------------------ Time (time_t: msvcrt = 32 bit, _time64 = 64 bit)
    static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public static readonly long _clockStart = Environment.TickCount64;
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
            return 0;
        var local = DateTimeOffset.FromUnixTimeSeconds(t).ToLocalTime();
        if (dst == 0)
            dst = D(O_tm);
        WriteTm(dst, local.DateTime, TimeZoneInfo.Local.IsDaylightSavingTime(local));
        return dst;
    }

    public static uint GmTimeCore(long t, uint dst)
    {
        if (t < 0)
            return 0;
        if (dst == 0)
            dst = D(O_tm);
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
                c = fmt[++i];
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
                'z' => TimeZoneInfo.Local.GetUtcOffset(t)is var o ? (o < TimeSpan.Zero ? "-" : "+") + o.ToString("hhmm") : "",
                'Z' => TimeZoneInfo.Local.StandardName,
                '%' => "%",
                'U' => ((t.DayOfYear + 6 - (int)t.DayOfWeek) / 7).ToString("00"),
                'W' => ((t.DayOfYear + 6 - ((int)t.DayOfWeek + 6) % 7) / 7).ToString("00"),
                'V' => ISOWeek.GetWeekOfYear(t).ToString("00"),
                'G' => ISOWeek.GetYear(t).ToString(),
                'g' => (ISOWeek.GetYear(t) % 100).ToString("00"),
                _ => "%" + c,
            });
        }

        string s = sb.ToString();
        if (s.Length + 1 > max)
            return 0;
        if (wide)
            M.WriteUtf16(buf, s);
        else
            E.WriteAnsiString(buf, s);
        return (uint)s.Length;
    }

    public const int EOF = -1;
    public const uint IOREAD = 1, IOWRT = 2, IOEOF = 0x10, IOERR = 0x20, IORW = 0x80;
    public const int FileSize = 32;
    public static readonly Dictionary<int, CrtFd> Fds = new();
    public static readonly Dictionary<uint, (int fd, int unget)> Files = new();
    public static uint _iobBase;
    public static uint Iob
    {
        get
        {
            EnsureInit();
            return _iobBase;
        }
    }

    public static void InitStdio()
    {
        _iobBase = E.ProcessHeap.Alloc(FileSize * 20, true);
        Fds[0] = new CrtFd
        {
            Console = ConsoleKind.In
        };
        Fds[1] = new CrtFd
        {
            Console = ConsoleKind.Out
        };
        Fds[2] = new CrtFd
        {
            Console = ConsoleKind.Err
        };
        for (int i = 0; i < 3; i++)
        {
            uint f = _iobBase + (uint)(i * FileSize);
            M.Write32(f + 12, i == 0 ? IOREAD : IOWRT);
            M.Write32(f + 16, (uint)i);
            Files[f] = (i, -1);
        }

        E.State["crt.flushall"] = (Action)(() =>
        {
            E.Console.Flush();
            foreach (var fd in Fds.Values)
                try
                {
                    fd.Stream?.Flush();
                }
                catch
                {
                }
        });
    }

    public static int NewFd(CrtFd fd)
    {
        int n = 3;
        while (Fds.ContainsKey(n))
            n++;
        Fds[n] = fd;
        return n;
    }

    public static uint NewFile(int fd, uint flags)
    {
        uint f = E.ProcessHeap.Alloc(FileSize, true);
        M.Write32(f + 12, flags);
        M.Write32(f + 16, (uint)fd);
        Files[f] = (fd, -1);
        return f;
    }

    public static CrtFd? FdOf(uint file)
    {
        EnsureInit();
        if (file == 0)
            return null;
        if (Files.TryGetValue(file, out var e))
            return Fds.GetValueOrDefault(e.fd);
        // unknown FILE*: read the descriptor from the struct
        return M.IsMapped(file + 16) ? Fds.GetValueOrDefault((int)M.Read32(file + 16)) : null;
    }

    public static void SetFlag(uint f, uint bit, bool on)
    {
        uint fl = M.Read32(f + 12);
        M.Write32(f + 12, on ? fl | bit : fl & ~bit);
    }

    public static int ReadByteRaw(CrtFd fd)
    {
        if (fd.Console != null)
        {
            Span<byte> b = stackalloc byte[1];
            return E.Console.Read(b, crlf: false) == 1 ? b[0] : EOF;
        }

        if (fd.Stream == null)
            return EOF;
        int c = fd.Stream.ReadByte();
        if (fd.Text && c == '\r' && fd.Stream.CanSeek)
        {
            int n = fd.Stream.ReadByte();
            if (n == '\n')
                return '\n';
            if (n >= 0)
                fd.Stream.Seek(-1, SeekOrigin.Current);
        }

        return c;
    }

    public static int FileGetc(uint f)
    {
        var fd = FdOf(f);
        if (fd == null)
            return EOF;
        if (Files.TryGetValue(f, out var e) && e.unget >= 0)
        {
            Files[f] = (e.fd, -1);
            return e.unget;
        }

        int c = ReadByteRaw(fd);
        if (c < 0)
            SetFlag(f, IOEOF, true);
        return c;
    }

    public static bool FileWrite(uint f, ReadOnlySpan<byte> data)
    {
        var fd = FdOf(f);
        if (fd == null)
            return false;
        return FdWrite(fd, data);
    }

    public static bool FdWrite(CrtFd fd, ReadOnlySpan<byte> data)
    {
        if (fd.Console is ConsoleKind k)
        {
            E.Console.Write(k == ConsoleKind.Err, data);
            return true;
        }

        if (fd.Stream == null || !fd.Stream.CanWrite)
            return false;
        if (fd.Append)
            fd.Stream.Seek(0, SeekOrigin.End);
        fd.Stream.Write(data);
        return true;
    }

    public static int WriteString(uint f, string s, bool wide)
    {
        var fd = FdOf(f);
        if (fd == null)
            return -1;
        if (wide && fd.Console is ConsoleKind k)
        {
            E.Console.WriteText(k == ConsoleKind.Err, s);
            return s.Length;
        }

        var bytes = wide ? Emulator.Ansi.GetBytes(s) : Latin1.GetBytes(s);
        if (!FdWrite(fd, bytes))
        {
            SetFlag(f, IOERR, true);
            return -1;
        }

        return wide ? s.Length : bytes.Length;
    }

    public static string Fmt(uint fmt, VaList va, bool wide) => CFormat.Printf(M, wide ? U(fmt) : M.ReadAnsi(fmt), va, wide);
    public static uint StdoutFile => Iob + FileSize;

    public static uint OpenFile(string winPath, string mode)
    {
        EnsureInit();
        var fd = OpenFd(winPath, mode);
        if (fd == null)
            return 0;
        bool read = mode.Contains('r') || mode.Contains('+'), write = !mode.StartsWith('r') || mode.Contains('+');
        return NewFile(NewFd(fd), (read ? IOREAD : 0) | (write ? IOWRT : 0) | (mode.Contains('+') ? IORW : 0));
    }

    public static CrtFd? OpenFd(string winPath, string mode)
    {
        string host = E.Paths.ToHost(winPath);
        if (host == "NUL")
            return new CrtFd
            {
                Stream = Stream.Null
            };
        if (host is "CON" or "CONOUT$")
            return new CrtFd
            {
                Console = mode.StartsWith('r') ? ConsoleKind.In : ConsoleKind.Out
            };
        bool plus = mode.Contains('+');
        try
        {
            FileStream fs = mode[0] switch
            {
                'r' => new FileStream(host, FileMode.Open, plus ? FileAccess.ReadWrite : FileAccess.Read, FileShare.ReadWrite | FileShare.Delete),
                'w' => new FileStream(host, mode.Contains('x') ? FileMode.CreateNew : FileMode.Create, plus ? FileAccess.ReadWrite : FileAccess.Write, FileShare.ReadWrite | FileShare.Delete),
                'a' => new FileStream(host, FileMode.OpenOrCreate, plus ? FileAccess.ReadWrite : FileAccess.Write, FileShare.ReadWrite | FileShare.Delete),
                _ => throw new ArgumentException(),
            };
            if (mode[0] == 'a')
                fs.Seek(0, SeekOrigin.End);
            return new CrtFd
            {
                Stream = fs,
                HostPath = host,
                Text = !mode.Contains('b'),
                Append = mode[0] == 'a'
            };
        }
        catch (Exception ex)
        {
            SetErrno(ex is FileNotFoundException or DirectoryNotFoundException ? 2 : ex is UnauthorizedAccessException ? 13 : ex is IOException && File.Exists(host) ? 17 : 22);
            if (E.Options.Trace)
                E.Log($"[crt] fopen(\"{winPath}\" -> \"{host}\", \"{mode}\"): {ex.Message}");
            return null;
        }
    }

    public static int SeekCore(uint f, long off, int origin)
    {
        var fd = FdOf(f);
        if (fd?.Stream == null || !fd.Stream.CanSeek)
            return -1;
        fd.Stream.Flush();
        fd.Stream.Seek(off, (SeekOrigin)origin);
        if (Files.TryGetValue(f, out var e))
            Files[f] = (e.fd, -1);
        SetFlag(f, IOEOF, false);
        return 0;
    }

    public static long TellCore(uint f)
    {
        var fd = FdOf(f);
        if (fd?.Stream == null || !fd.Stream.CanSeek)
            return -1;
        long p = fd.Stream.Position;
        if (Files.TryGetValue(f, out var e) && e.unget >= 0)
            p--;
        return p;
    }

    public static int OpenLow(string winPath, int flags)
    {
        EnsureInit();
        string host = E.Paths.ToHost(winPath);
        int acc = flags & 3;
        bool create = (flags & 0x100) != 0, trunc = (flags & 0x200) != 0, excl = (flags & 0x400) != 0, append = (flags & 8) != 0;
        FileMode mode = create ? (excl ? FileMode.CreateNew : trunc ? FileMode.Create : FileMode.OpenOrCreate) : trunc ? FileMode.Truncate : FileMode.Open;
        FileAccess fa = acc == 0 ? FileAccess.Read : acc == 1 ? FileAccess.Write : FileAccess.ReadWrite;
        if (fa == FileAccess.Read && mode != FileMode.Open)
            fa = FileAccess.ReadWrite;
        try
        {
            var fs = new FileStream(host, mode, fa, FileShare.ReadWrite | FileShare.Delete);
            return NewFd(new CrtFd { Stream = fs, HostPath = host, Text = (flags & 0x8000) == 0 && (flags & 0x4000) != 0, Append = append });
        }
        catch (Exception ex)
        {
            SetErrno(ex is FileNotFoundException or DirectoryNotFoundException ? 2 : ex is UnauthorizedAccessException ? 13 : 17);
            return -1;
        }
    }

    public static long LSeek(int fd, long off, int origin)
    {
        EnsureInit();
        if (!Fds.TryGetValue(fd, out var d) || d.Stream == null || !d.Stream.CanSeek)
        {
            SetErrno(9);
            return -1;
        }

        return d.Stream.Seek(off, (SeekOrigin)origin);
    }

    public static int SPrintf(uint buf, uint count, string s, bool standardSnprintf)
    {
        var b = Latin1.GetBytes(s);
        if (count == uint.MaxValue)
        {
            M.Write(buf, b);
            M.Write8(buf + (uint)b.Length, 0);
            return b.Length;
        }

        if (buf == 0 || count == 0)
            return standardSnprintf ? b.Length : (count == 0 && buf == 0 ? b.Length : -1);
        if (b.Length < count)
        {
            M.Write(buf, b);
            M.Write8(buf + (uint)b.Length, 0);
            return b.Length;
        }

        // truncate
        M.Write(buf, b.AsSpan(0, (int)count - (standardSnprintf ? 1 : 0)));
        if (standardSnprintf)
        {
            M.Write8(buf + count - 1, 0);
            return b.Length;
        }

        return b.Length == count ? b.Length : -1;
    }

    public static int SWPrintf(uint buf, uint count, string s, bool standard)
    {
        if (count == uint.MaxValue)
        {
            M.WriteUtf16(buf, s);
            return s.Length;
        }

        if (buf == 0 || count == 0)
            return standard ? s.Length : -1;
        if (s.Length < count)
        {
            M.WriteUtf16(buf, s);
            return s.Length;
        }

        M.WriteUtf16(buf, s[..((int)count - (standard ? 1 : 0))], standard);
        return standard ? s.Length : (s.Length == count ? s.Length : -1);
    }

    public // ------------------------------------------------------------------ scanf family
    static CFormat.ScanInput FileInput(uint f) => new(() => FileGetc(f), c => ungetc.Call(c, f));
    public static CFormat.ScanInput StringInput(uint s, bool wide, int max = int.MaxValue)
    {
        string str = wide ? U(s) : M.ReadAnsi(s);
        if (str.Length > max)
            str = str[..max];
        return CFormat.FromString(str);
    }

    public static string FmtStr(uint fmt, bool wide) => wide ? U(fmt) : M.ReadAnsi(fmt);
    public static int RemoveCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (!File.Exists(h))
        {
            SetErrno(2);
            return -1;
        }

        try
        {
            File.Delete(h);
            return 0;
        }
        catch
        {
            SetErrno(13);
            return -1;
        }
    }

    public static int RenameCore(string a, string b)
    {
        try
        {
            string ha = E.Paths.ToHost(a), hb = E.Paths.ToHost(b);
            if (Directory.Exists(ha))
                Directory.Move(ha, hb);
            else
                File.Move(ha, hb, false);
            return 0;
        }
        catch (FileNotFoundException)
        {
            SetErrno(2);
            return -1;
        }
        catch
        {
            SetErrno(13);
            return -1;
        }
    }

    public static int AccessCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (File.Exists(h) || Directory.Exists(h))
            return 0;
        SetErrno(2);
        return -1;
    }

    public static int DirCore(string w, bool create)
    {
        string h = E.Paths.ToHost(w);
        try
        {
            if (create)
            {
                if (Directory.Exists(h) || File.Exists(h))
                {
                    SetErrno(17);
                    return -1;
                }

                Directory.CreateDirectory(h);
            }
            else
                Directory.Delete(h);
            return 0;
        }
        catch
        {
            SetErrno(create ? 2 : 41);
            return -1;
        }
    }

    public // stat variants: 0=_stat32 (36 B) 1=_stat32i64 (48) 2=_stat64i32 (48) 3=_stat64 (56)
    static int StatCore(string? winPath, CrtFd? fd, uint buf, int kind)
    {
        FileSystemInfo? info = null;
        bool isChar = false;
        if (winPath != null)
        {
            string h = E.Paths.ToHost(winPath.TrimEnd('\\', '/')is { Length: > 0 } t && !t.EndsWith(':') ? t : winPath);
            info = Directory.Exists(h) ? new DirectoryInfo(h) : new FileInfo(h);
            if (!info.Exists)
            {
                SetErrno(2);
                return -1;
            }
        }
        else if (fd != null)
        {
            if (fd.Console != null)
                isChar = true;
            else if (!string.IsNullOrEmpty(fd.HostPath))
                info = new FileInfo(fd.HostPath);
        }
        else
        {
            SetErrno(9);
            return -1;
        }

        ushort mode = isChar ? (ushort)0x2000 : info is DirectoryInfo ? (ushort)(0x4000 | 0x1ED) : (ushort)(0x8000 | 0x1A4);
        if (info is FileInfo fi0 && (fi0.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) || fi0.Extension.Equals(".bat", StringComparison.OrdinalIgnoreCase)))
            mode |= 0x49;
        long size = info is FileInfo fi ? (fi.Exists ? fi.Length : fd?.Stream?.Length ?? 0) : 0;
        long at = info != null ? new DateTimeOffset(info.LastAccessTimeUtc).ToUnixTimeSeconds() : 0;
        long mt = info != null ? new DateTimeOffset(info.LastWriteTimeUtc).ToUnixTimeSeconds() : 0;
        long ct = info != null ? new DateTimeOffset(info.CreationTimeUtc).ToUnixTimeSeconds() : 0;
        int total = kind switch
        {
            0 => 36,
            3 => 56,
            _ => 48
        };
        M.Fill(buf, 0, (uint)total);
        M.Write32(buf, 2); // st_dev (C:)
        M.Write16(buf + 6, mode); // st_mode
        M.Write16(buf + 8, 1); // st_nlink
        M.Write32(buf + 16, 2); // st_rdev
        switch (kind)
        {
            case 0:
                M.Write32(buf + 20, (uint)size);
                M.Write32(buf + 24, (uint)at);
                M.Write32(buf + 28, (uint)mt);
                M.Write32(buf + 32, (uint)ct);
                break;
            case 1:
                M.Write64(buf + 24, (ulong)size);
                M.Write32(buf + 32, (uint)at);
                M.Write32(buf + 36, (uint)mt);
                M.Write32(buf + 40, (uint)ct);
                break;
            case 2:
                M.Write32(buf + 20, (uint)size);
                M.Write64(buf + 24, (ulong)at);
                M.Write64(buf + 32, (ulong)mt);
                M.Write64(buf + 40, (ulong)ct);
                break;
            default:
                M.Write64(buf + 24, (ulong)size);
                M.Write64(buf + 32, (ulong)at);
                M.Write64(buf + 40, (ulong)mt);
                M.Write64(buf + 48, (ulong)ct);
                break;
        }

        return 0;
    }

    public // _findfirst/_findnext (io.h): _finddata32_t = attrib, time_create, time_access, time_write, size, name[260]
    sealed class CrtFind
    {
        public required List<string> Entries;
        public int Pos;
        public required string Dir;
    }

    public static readonly Dictionary<int, CrtFind> Finds = new();
    public static int FindFirstCore(string spec, uint data, int kind)
    {
        string host = E.Paths.ToHost(spec);
        string dir = Path.GetDirectoryName(host)is { Length: > 0 } d ? d : ".";
        string pat = Path.GetFileName(host);
        if (!Directory.Exists(dir))
        {
            SetErrno(2);
            return -1;
        }

        var list = new List<string>();
        if (pat is "*" or "*.*")
        {
            list.Add(".");
            list.Add("..");
        }

        var opts = new EnumerationOptions
        {
            MatchCasing = MatchCasing.CaseInsensitive,
            MatchType = MatchType.Win32,
            AttributesToSkip = 0
        };
        list.AddRange(Directory.EnumerateFileSystemEntries(dir, pat == "*.*" ? "*" : pat, opts).Select(x => Path.GetFileName(x)));
        if (list.Count == 0)
        {
            SetErrno(2);
            return -1;
        }

        int h = Finds.Count == 0 ? 1 : Finds.Keys.Max() + 1;
        Finds[h] = new CrtFind
        {
            Entries = list,
            Dir = dir
        };
        FillCrtFind(Finds[h], data, kind);
        return h;
    }

    public static int FindNextCore(int h, uint data, int kind)
    {
        if (!Finds.TryGetValue(h, out var f) || f.Pos >= f.Entries.Count)
        {
            SetErrno(2);
            return -1;
        }

        FillCrtFind(f, data, kind);
        return 0;
    }

    public static void FillCrtFind(CrtFind f, uint d, int kind)
    {
        string name = f.Entries[f.Pos++];
        string full = Path.Combine(f.Dir, name);
        FileSystemInfo info = Directory.Exists(full) ? new DirectoryInfo(full) : new FileInfo(full);
        uint attr = info is DirectoryInfo ? 0x10u : 0x20u;
        long size = info is FileInfo fi && fi.Exists ? fi.Length : 0;
        long c = new DateTimeOffset(info.CreationTimeUtc).ToUnixTimeSeconds(), a = new DateTimeOffset(info.LastAccessTimeUtc).ToUnixTimeSeconds(), w = new DateTimeOffset(info.LastWriteTimeUtc).ToUnixTimeSeconds();
        M.Write32(d, attr);
        uint nameOff;
        if (kind == 0)
        {
            M.Write32(d + 4, (uint)c);
            M.Write32(d + 8, (uint)a);
            M.Write32(d + 12, (uint)w);
            M.Write32(d + 16, (uint)size);
            nameOff = 20;
        }
        else
        {
            M.Write64(d + 8, (ulong)c);
            M.Write64(d + 16, (ulong)a);
            M.Write64(d + 24, (ulong)w);
            if (kind == 1)
            {
                M.Write32(d + 32, (uint)size);
                nameOff = 36;
            }
            else
            {
                M.Write64(d + 32, (ulong)size);
                nameOff = 40;
            }
        }

        E.WriteAnsiString(d + nameOff, name.Length > 259 ? name[..259] : name);
    }
}

public sealed class CrtFd
{
    public Stream? Stream;
    public ConsoleKind? Console;
    public bool Text = true;
    public bool Append;
    public string HostPath = "";
}
