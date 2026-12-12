using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Reads the text of a dialog control as a number.</summary>
[Dll("user32.dll")]
public static class GetDlgItemInt
{
    public static uint Call(uint hDlg, int id, uint pTranslated, bool signed)
    {
        var c = Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id);
        bool ok = false;
        uint v = 0;
        if (c != null)
        {
            string t = c.Text.Trim();
            if (signed && int.TryParse(t, out int i)) { v = (uint)i; ok = true; }
            else if (!signed && uint.TryParse(t, out uint u)) { v = u; ok = true; }
        }
        if (pTranslated != 0) M.Write32(pTranslated, ok ? 1u : 0u);
        return v;
    }
}
