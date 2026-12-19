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

    /// <summary>Returns or changes printer settings (there are no printers).</summary>
    [Export]
    public static int DocumentPropertiesA(uint hwnd, uint printer, uint device, uint devOut, uint devIn, uint mode) => -1;

    /// <summary>Returns or changes printer settings (there are no printers).</summary>
    [Export]
    public static int DocumentPropertiesW(uint hwnd, uint printer, uint device, uint devOut, uint devIn, uint mode) => -1;

    /// <summary>Lists the installed printers (none).</summary>
    [Export]
    public static bool EnumPrintersA(uint flags, uint name, uint level, uint buf, uint size, uint pNeeded, uint pReturned)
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

    /// <summary>Lists the installed printers (none).</summary>
    [Export]
    public static bool EnumPrintersW(uint flags, uint name, uint level, uint buf, uint size, uint pNeeded, uint pReturned)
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

    /// <summary>Returns the default printer (there is none).</summary>
    [Export]
    public static bool GetDefaultPrinterA(uint buf, uint pSize) => FailB(1801);

    /// <summary>Returns the default printer (there is none).</summary>
    [Export]
    public static bool GetDefaultPrinterW(uint buf, uint pSize) => FailB(1801);

    /// <summary>Opens a printer (there are no printers).</summary>
    [Export]
    public static bool OpenPrinterA(uint name, uint phPrinter, uint defaults)
    {
        if (phPrinter != 0)
        {
            M.Write32(phPrinter, 0);
        }

        return FailB(1801); // ERROR_INVALID_PRINTER_NAME
    }

    /// <summary>Opens a printer (there are no printers).</summary>
    [Export]
    public static bool OpenPrinterW(uint name, uint phPrinter, uint defaults)
    {
        if (phPrinter != 0)
        {
            M.Write32(phPrinter, 0);
        }

        return FailB(1801); // ERROR_INVALID_PRINTER_NAME
    }
}
