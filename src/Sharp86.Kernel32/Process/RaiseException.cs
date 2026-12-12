using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class RaiseException
{
    /// <summary>
    /// Describes a failed delay load (VcppException 0xC06D007E module / 0xC06D007F procedure not found) from the
    /// DelayLoadInfo the helper passes: cb, pidd, ppfn, szDll, dlp { fImportByName, szProcName | dwOrdinal }, hmodCur, pfnCur, dwLastError.
    /// </summary>
    static string DelayLoadMessage(uint code, uint dli)
    {
        try
        {
            string dll = E.ReadAnsiString(M.Read32(dli + 12));
            if (code == 0xC06D007E) return $"delay-loaded DLL \"{dll}\" not found (place it next to the EXE or implement it as Sharp86.<Dll>)";
            string fn = M.Read32(dli + 16) != 0 ? E.ReadAnsiString(M.Read32(dli + 20)) : "#" + M.Read32(dli + 20);
            return $"delay-loaded function {dll}!{fn} not found – it still has to be implemented in .NET (see src/Sharp86.<Dll>/)";
        }
        catch (Exception) { return $"RaiseException(0x{code:X8}) (failed delay load)"; }
    }

    public static void Call(ApiCall c, uint code, uint flags, uint nArgs, uint args)
    {
        var info = new uint[Math.Min(nArgs, 15)];
        for (int i = 0; i < info.Length; i++)
            info[i] = M.Read32(args + (uint)i * 4);
        // Prepare the return after the call so that EXCEPTION_CONTINUE_EXECUTION resumes there
        CPU.R[X86Cpu.ESP] = c.ArgBase + 16;
        CPU.Eip = c.ReturnAddress;
        E.RaiseException(code, flags & 1, c.ReturnAddress, info, code == 0xE06D7363 ? "C++ exception (throw) without a matching catch block" : code is 0xC06D007E or 0xC06D007F && info.Length > 0 ? DelayLoadMessage(code, info[0]) : $"RaiseException(0x{code:X8})");
        c.ControlTransferred = true;
    }
}
