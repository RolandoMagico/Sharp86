using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Winspool;

/// <summary>Closes a printer handle.</summary>
[Dll("winspool.drv")]
public static class ClosePrinter
{
    public static bool Call(uint printer) => true;
}
