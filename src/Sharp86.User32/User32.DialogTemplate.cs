using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: parsing of dialog templates (DLGTEMPLATE/DLGTEMPLATEEX).</content>
public static partial class User32
{
    public const uint DS_SETFONT = 0x40;
    public const uint DS_MODALFRAME = 0x80;
    public const uint DS_CENTER = 0x800;
    public const uint DS_CENTERMOUSE = 0x1000;
    public const uint DS_CONTROL = 0x400;

    /// <summary>Dialog base units of "MS Shell Dlg" 8 pt at 96 DPI.</summary>
    public const int DlgBaseX = 6;
    public const int DlgBaseY = 13;

    public static uint DialogTemplate(uint hInst, uint name, bool wide)
    {
        var (data, _) = Res.LoadAny(hInst, ResId.FromId(PeResources.RT_DIALOG), Res.Id(name, wide));
        if (data == 0)
        {
            E.LastError = ERROR_RESOURCE_NAME_NOT_FOUND;
        }

        return data;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Returns the dialog base units of the system font.</summary>
    [Export]
    public static int GetDialogBaseUnits() => (16 << 16) | 8;

    /// <summary>Converts dialog units into pixels.</summary>
    [Export]
    public static bool MapDialogRect(uint hDlg, uint rect)
    {
        var r = Gdi32.ReadRect(rect);
        Gdi32.WriteRect(rect, new(r.Left * DlgBaseX / 4, r.Top * DlgBaseY / 8, r.Right * DlgBaseX / 4, r.Bottom * DlgBaseY / 8));
        return true;
    }

    // ------------------------------------------------------------------ private helpers

    private static (ResId? Id, uint Next) ReadSzOrOrd(uint p)
    {
        ushort first = M.Read16(p);
        if (first == 0)
        {
            return (null, p + 2);
        }

        if (first == 0xFFFF)
        {
            return (ResId.FromId(M.Read16(p + 2)), p + 4);
        }

        string s = M.ReadUtf16(p);
        return (new ResId(0, s), p + ((uint)(s.Length + 1) * 2));
    }

    private static string ControlClass(ResId? id) => id switch
    {
        { IsId: true, Id: 0x80 } => "BUTTON",
        { IsId: true, Id: 0x81 } => "EDIT",
        { IsId: true, Id: 0x82 } => "STATIC",
        { IsId: true, Id: 0x83 } => "LISTBOX",
        { IsId: true, Id: 0x84 } => "SCROLLBAR",
        { IsId: true, Id: 0x85 } => "COMBOBOX",
        { IsId: false } r => r.Name!,
        _ => "STATIC",
    };

    private static DlgTemplate ParseTemplate(uint p)
    {
        var t = new DlgTemplate();
        bool ex = M.Read16(p) == 1 && M.Read16(p + 2) == 0xFFFF;
        int count;
        if (ex)
        {
            t.ExStyle = M.Read32(p + 8);
            t.Style = M.Read32(p + 12);
            count = M.Read16(p + 16);
            t.X = (short)M.Read16(p + 18);
            t.Y = (short)M.Read16(p + 20);
            t.Cx = (short)M.Read16(p + 22);
            t.Cy = (short)M.Read16(p + 24);
            p += 26;
        }
        else
        {
            t.Style = M.Read32(p);
            t.ExStyle = M.Read32(p + 4);
            count = M.Read16(p + 8);
            t.X = (short)M.Read16(p + 10);
            t.Y = (short)M.Read16(p + 12);
            t.Cx = (short)M.Read16(p + 14);
            t.Cy = (short)M.Read16(p + 16);
            p += 18;
        }

        (t.Menu, p) = ReadSzOrOrd(p);
        ResId? cls;
        (cls, p) = ReadSzOrOrd(p);
        t.Class = cls is { IsId: false } c ? c.Name : cls is { IsId: true } a ? "#" + a.Id : null;
        t.Title = M.ReadUtf16(p);
        p += (uint)(t.Title.Length + 1) * 2;
        if ((t.Style & DS_SETFONT) != 0)
        {
            p += ex ? 6u : 2u; // point size (+ weight, italic, charset)
            string face = M.ReadUtf16(p);
            p += (uint)(face.Length + 1) * 2;
        }

        for (int i = 0; i < count; i++)
        {
            p = (p + 3) & ~3u;
            var it = new DlgItem();
            if (ex)
            {
                it.ExStyle = M.Read32(p + 4);
                it.Style = M.Read32(p + 8);
                it.X = (short)M.Read16(p + 12);
                it.Y = (short)M.Read16(p + 14);
                it.Cx = (short)M.Read16(p + 16);
                it.Cy = (short)M.Read16(p + 18);
                it.Id = M.Read32(p + 20);
                p += 24;
            }
            else
            {
                it.Style = M.Read32(p);
                it.ExStyle = M.Read32(p + 4);
                it.X = (short)M.Read16(p + 8);
                it.Y = (short)M.Read16(p + 10);
                it.Cx = (short)M.Read16(p + 12);
                it.Cy = (short)M.Read16(p + 14);
                it.Id = M.Read16(p + 16);
                p += 18;
            }

            ResId? icls, ititle;
            (icls, p) = ReadSzOrOrd(p);
            (ititle, p) = ReadSzOrOrd(p);
            it.Class = ControlClass(icls);
            it.Title = ititle is { IsId: false } tt ? tt.Name! : string.Empty;
            ushort extra = M.Read16(p);
            if (extra > 0)
            {
                it.CreationData = p;
            }

            p += 2u + extra;
            t.Items.Add(it);
        }

        return t;
    }

    private static int DluX(int v) => v * DlgBaseX / 4;

    private static int DluY(int v) => v * DlgBaseY / 8;

    private sealed class DlgItem
    {
        public uint Style;
        public uint ExStyle;
        public uint Id;
        public uint CreationData;
        public int X;
        public int Y;
        public int Cx;
        public int Cy;
        public string Class = string.Empty;
        public string Title = string.Empty;
    }

    private sealed class DlgTemplate
    {
        public readonly List<DlgItem> Items = [];

        public uint Style;
        public uint ExStyle;
        public int X;
        public int Y;
        public int Cx;
        public int Cy;
        public ResId? Menu;
        public string? Class;
        public string Title = string.Empty;
    }
}
