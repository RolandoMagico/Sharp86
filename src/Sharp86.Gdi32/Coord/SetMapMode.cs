using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetMapMode
{
    public static int Call(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || mode < MM_TEXT || mode > MM_ANISOTROPIC) return 0;
        int prev = dc.S.MapMode;
        dc.S.MapMode = mode;
        switch (mode)
        {
            case MM_TEXT: dc.S.WinExtX = 1; dc.S.WinExtY = 1; dc.S.VpExtX = 1; dc.S.VpExtY = 1; break;
            case MM_LOMETRIC: dc.S.WinExtX = 254; dc.S.WinExtY = -254; dc.S.VpExtX = 96; dc.S.VpExtY = 96; break;
            case MM_HIMETRIC: dc.S.WinExtX = 2540; dc.S.WinExtY = -2540; dc.S.VpExtX = 96; dc.S.VpExtY = 96; break;
            case MM_LOENGLISH: dc.S.WinExtX = 100; dc.S.WinExtY = -100; dc.S.VpExtX = 96; dc.S.VpExtY = 96; break;
            case MM_HIENGLISH: dc.S.WinExtX = 1000; dc.S.WinExtY = -1000; dc.S.VpExtX = 96; dc.S.VpExtY = 96; break;
            case MM_TWIPS: dc.S.WinExtX = 1440; dc.S.WinExtY = -1440; dc.S.VpExtX = 96; dc.S.VpExtY = 96; break;
        }
        return prev;
    }
}
