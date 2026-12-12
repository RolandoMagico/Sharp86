using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Winspool;

/// <summary>Returns the default printer (there is none).</summary>
[Dll("winspool.drv")]
public static class GetDefaultPrinterA
{
    public static bool Call(uint buf, uint pSize) => FailB(1801);
}
