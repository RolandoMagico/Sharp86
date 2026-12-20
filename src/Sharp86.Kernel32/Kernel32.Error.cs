using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: error codes, exceptions and debugging.</content>
public static partial class Kernel32
{
    public static uint FormatMsg(uint flags, uint source, uint msgId, uint buf, uint size, bool wide)
    {
        string text;
        if ((flags & 0x400) != 0)
        {
            text = wide ? U(source) : A(source); // FROM_STRING
        }
        else
        {
            text = SystemMessage(msgId) + "\r\n";
        }

        if ((flags & 0x100) != 0)
        {
            // ALLOCATE_BUFFER
            uint p = wide ? E.AllocUtf16(text) : AllocAnsiCp(text);
            M.Write32(buf, p);
            return (uint)text.Length;
        }

        if (size < text.Length + 1)
        {
            return Fail(ERROR_INSUFFICIENT_BUFFER);
        }

        if (wide)
        {
            M.WriteUtf16(buf, text);
        }
        else
        {
            E.WriteAnsiString(buf, text);
        }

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

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool Beep(uint freq, uint duration)
    {
        E.Console.WriteText(false, "\a");
        return true;
    }

    [Export]
    public static bool CheckRemoteDebuggerPresent(uint h, uint pb)
    {
        M.Write32(pb, 0);
        return true;
    }

    [Export]
    public static void DebugBreak(ApiCall c) => throw new GuestException(GuestException.Breakpoint, "DebugBreak()");

    [Export]
    public static uint FormatMessageA(uint flags, uint source, uint msgId, uint lang, uint buf, uint size, uint args) => FormatMsg(flags, source, msgId, buf, size, false);

    [Export]
    public static uint FormatMessageW(uint flags, uint source, uint msgId, uint lang, uint buf, uint size, uint args) => FormatMsg(flags, source, msgId, buf, size, true);

    [Export]
    public static uint GetErrorMode() => E.State.TryGetValue("errmode", out var o) ? (uint)o : 0;

    [Export]
    public static uint GetLastError() => E.LastError;

    [Export]
    public static bool IsDebuggerPresent() => false;

    [Export]
    public static void OutputDebugStringA(uint s)
    {
        if (E.Options.Trace)
        {
            E.Log("[debug] " + A(s).TrimEnd());
        }
    }

    [Export]
    public static void OutputDebugStringW(uint s)
    {
        if (E.Options.Trace)
        {
            E.Log("[debug] " + U(s).TrimEnd());
        }
    }

    [Export]
    public static void RaiseException(ApiCall c, uint code, uint flags, uint nArgs, uint args)
    {
        var info = new uint[Math.Min(nArgs, 15)];
        for (int i = 0; i < info.Length; i++)
        {
            info[i] = M.Read32(args + ((uint)i * 4));
        }

        // Prepare the return after the call so that EXCEPTION_CONTINUE_EXECUTION resumes there
        CPU.R[X86Cpu.ESP] = c.ArgBase + 16;
        CPU.Eip = c.ReturnAddress;
        E.RaiseException(code, flags & 1, c.ReturnAddress, info, code == 0xE06D7363 ? "C++ exception (throw) without a matching catch block" : code is 0xC06D007E or 0xC06D007F && info.Length > 0 ? DelayLoadMessage(code, info[0]) : $"RaiseException(0x{code:X8})");
        c.ControlTransferred = true;
    }

    [Export]
    public static void RtlCaptureContext(ApiCall c, uint ctx)
    {
        E.SaveContext(ctx);
        M.Write32(ctx + 0xB8, c.ReturnAddress);
        M.Write32(ctx + 0xC4, c.ArgBase + 4);
    }

    [Export]
    public static void RtlUnwind(ApiCall c, uint targetFrame, uint targetIp, uint excRecord, uint returnValue)
    {
        E.Unwind(targetFrame, excRecord);
        CPU.R[X86Cpu.EAX] = returnValue;
    }

    [Export]
    public static uint SetErrorMode(uint mode)
    {
        uint old = E.State.TryGetValue("errmode", out var o) ? (uint)o : 0;
        E.State["errmode"] = mode;
        return old;
    }

    [Export]
    public static void SetLastError(uint e) => E.LastError = e;

    [Export]
    public static void SetLastErrorEx(uint e, uint type) => E.LastError = e;

    [Export]
    public static uint SetUnhandledExceptionFilter(uint filter)
    {
        uint old = E.TopLevelFilter;
        E.TopLevelFilter = filter;
        return old;
    }

    [Export]
    public static int UnhandledExceptionFilter(uint pointers)
    {
        uint rec = M.Read32(pointers);
        E.Log($"sharp86: UnhandledExceptionFilter – exception 0x{M.Read32(rec):X8} at 0x{M.Read32(rec + 12):X8}");
        return 1; // EXCEPTION_EXECUTE_HANDLER
    }

    // ------------------------------------------------------------------ private helpers

    /// <summary>
    /// Describes a failed delay load (VcppException 0xC06D007E module / 0xC06D007F procedure not found) from the
    /// DelayLoadInfo the helper passes: cb, pidd, ppfn, szDll, dlp { fImportByName, szProcName | dwOrdinal }, hmodCur, pfnCur, dwLastError.
    /// </summary>
    private static string DelayLoadMessage(uint code, uint dli)
    {
        try
        {
            string dll = E.ReadAnsiString(M.Read32(dli + 12));
            if (code == 0xC06D007E)
            {
                return $"delay-loaded DLL \"{dll}\" not found (place it next to the EXE or implement it as Sharp86.<Dll>)";
            }

            string fn = M.Read32(dli + 16) != 0 ? E.ReadAnsiString(M.Read32(dli + 20)) : "#" + M.Read32(dli + 20);
            return $"delay-loaded function {dll}!{fn} not found – it still has to be implemented in .NET (see src/Sharp86.<Dll>/)";
        }
        catch (Exception)
        {
            return $"RaiseException(0x{code:X8}) (failed delay load)";
        }
    }
}
