using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Winspool;

/// <summary>Returns or changes printer settings (there are no printers).</summary>
[Dll("winspool.drv")]
public static class DocumentPropertiesW
{
    public static int Call(uint hwnd, uint printer, uint device, uint devOut, uint devIn, uint mode) => -1;
}
