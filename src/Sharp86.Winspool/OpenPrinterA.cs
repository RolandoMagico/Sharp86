using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Winspool;

/// <summary>Opens a printer (there are no printers).</summary>
[Dll("winspool.drv")]
public static class OpenPrinterA
{
    public static bool Call(uint name, uint phPrinter, uint defaults)
    {
        if (phPrinter != 0) M.Write32(phPrinter, 0);
        return FailB(1801); // ERROR_INVALID_PRINTER_NAME
    }
}
