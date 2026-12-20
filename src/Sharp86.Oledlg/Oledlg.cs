using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>oledlg.dll (OLE dialogs: cancelled headless).</summary>
[Dll("oledlg.dll")]
public static partial class Oledlg
{
    /// <summary>Adds the verb menu of an OLE object (no OLE objects headless).</summary>
    [Export]
    [Ordinal(1)]
    public static bool OleUIAddVerbMenuA(uint obj, uint shortType, uint menu, uint pos, uint verbMin, uint verbMax, bool addConvert, uint idConvert, uint pMenu)
    {
        if (pMenu != 0)
        {
            M.Write32(pMenu, 0);
        }

        return false;
    }

    /// <summary>Shows the OLE dialog Busy (OLEUI_CANCEL: there is no user headless).</summary>
    [Export]
    [Ordinal(8)]
    public static uint OleUIBusyA(uint p) => 2;

    /// <summary>Checks whether an OLE object can be converted (no).</summary>
    [Export]
    [Ordinal(2)]
    public static bool OleUICanConvertOrActivateAs(uint clsid, bool isLinked, uint format) => false;

    /// <summary>Shows the OLE dialog ChangeIcon (OLEUI_CANCEL: there is no user headless).</summary>
    [Export]
    [Ordinal(6)]
    public static uint OleUIChangeIconA(uint p) => 2;

    /// <summary>Shows the OLE dialog ChangeSource (OLEUI_CANCEL: there is no user headless).</summary>
    [Export]
    [Ordinal(12)]
    public static uint OleUIChangeSourceA(uint p) => 2;

    /// <summary>Shows the OLE dialog Convert (OLEUI_CANCEL: there is no user headless).</summary>
    [Export]
    [Ordinal(7)]
    public static uint OleUIConvertA(uint p) => 2;

    /// <summary>Shows the OLE dialog EditLinks (OLEUI_CANCEL: there is no user headless).</summary>
    [Export]
    [Ordinal(5)]
    public static uint OleUIEditLinksA(uint p) => 2;

    /// <summary>Shows the OLE dialog InsertObject (OLEUI_CANCEL: there is no user headless).</summary>
    [Export]
    [Ordinal(3)]
    public static uint OleUIInsertObjectA(uint p) => 2;

    /// <summary>Shows the OLE dialog ObjectProperties (OLEUI_CANCEL: there is no user headless).</summary>
    [Export]
    [Ordinal(11)]
    public static uint OleUIObjectPropertiesA(uint p) => 2;

    /// <summary>Shows the OLE dialog PasteSpecial (OLEUI_CANCEL: there is no user headless).</summary>
    [Export]
    [Ordinal(4)]
    public static uint OleUIPasteSpecialA(uint p) => 2;

    /// <summary>Shows an OLE prompt (OLEUI_CANCEL headless).</summary>
    [Export]
    [Ordinal(10)]
    public static uint OleUIPromptUserA(uint c, int template, uint hwnd) => 2;

    /// <summary>Updates OLE links (none).</summary>
    [Export]
    [Ordinal(9)]
    public static bool OleUIUpdateLinksA(uint container, uint hwnd, uint caption, int links) => true;
}
