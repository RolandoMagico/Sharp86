using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetProcAddress
{
    public static uint Call(uint hModule, uint name)
    {
        var m = E.ModuleByHandle(hModule);
        if (m == null)
            return Fail(ERROR_INVALID_HANDLE);
        uint addr;
        string what;
        if (name < 0x10000)
        {
            what = "#" + name;
            addr = E.GetExportByOrdinal(m, (ushort)name);
        }
        else
        {
            what = A(name);
            addr = E.GetExport(m, what);
        }

        if (addr == 0)
        {
            if (E.Options.Trace)
                E.Log($"[api] GetProcAddress({m.Name}, {what}) -> not implemented, returning NULL");
            return Fail(ERROR_PROC_NOT_FOUND);
        }

        return addr;
    }
}
