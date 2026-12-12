using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oledlg;

/// <summary>Adds the verb menu of an OLE object (no OLE objects headless).</summary>
[Dll("oledlg.dll"), Ordinal(1)]
public static class OleUIAddVerbMenuA
{
    public static bool Call(uint obj, uint shortType, uint menu, uint pos, uint verbMin, uint verbMax, bool addConvert, uint idConvert, uint pMenu)
    {
        if (pMenu != 0) M.Write32(pMenu, 0);
        return false;
    }
}
