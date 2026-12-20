using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>winspool.drv (printing: no printers).</summary>
[Dll("winspool.drv")]
public static partial class Winspool
{
    /// <summary>Closes a printer handle.</summary>
    [Export]
    public static bool ClosePrinter(uint printer) => true;

    /// <summary>DocumentPropertiesA, DocumentPropertiesW: returns or changes printer settings (there are no printers).</summary>
    [ExportAnsiAndWide]
    public static int DocumentProperties(uint hwnd, uint printer, uint device, uint devOut, uint devIn, uint mode) => -1;

    /// <summary>EnumPrintersA, EnumPrintersW: lists the installed printers (none).</summary>
    [ExportAnsiAndWide]
    public static bool EnumPrinters(uint flags, uint name, uint level, uint buf, uint size, uint pNeeded, uint pReturned)
    {
        if (pNeeded != 0)
        {
            M.Write32(pNeeded, 0);
        }

        if (pReturned != 0)
        {
            M.Write32(pReturned, 0);
        }

        return true;
    }

    /// <summary>GetDefaultPrinterA, GetDefaultPrinterW: returns the default printer (there is none).</summary>
    [ExportAnsiAndWide]
    public static bool GetDefaultPrinter(uint buf, uint pSize) => FailB(1801);

    /// <summary>OpenPrinterA, OpenPrinterW: opens a printer (there are no printers).</summary>
    [ExportAnsiAndWide]
    public static bool OpenPrinter(uint name, uint phPrinter, uint defaults)
    {
        if (phPrinter != 0)
        {
            M.Write32(phPrinter, 0);
        }

        return FailB(1801); // ERROR_INVALID_PRINTER_NAME
    }
}
