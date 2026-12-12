using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oledlg;

/// <summary>Updates OLE links (none).</summary>
[Dll("oledlg.dll"), Ordinal(9)]
public static class OleUIUpdateLinksA
{
    public static bool Call(uint container, uint hwnd, uint caption, int links) => true;
}
