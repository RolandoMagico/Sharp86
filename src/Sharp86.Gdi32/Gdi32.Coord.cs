using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: mapping modes and coordinate transforms.</content>
public static partial class Gdi32
{
    [Export]
    public static bool CombineTransform(uint pOut, uint p1, uint p2)
    {
        if (pOut == 0 || p1 == 0 || p2 == 0)
        {
            return false;
        }

        float F(uint b, uint off) => BitConverter.UInt32BitsToSingle(M.Read32(b + off));
        float a11 = F(p1, 0), a12 = F(p1, 4), a21 = F(p1, 8), a22 = F(p1, 12), adx = F(p1, 16), ady = F(p1, 20);
        float b11 = F(p2, 0), b12 = F(p2, 4), b21 = F(p2, 8), b22 = F(p2, 12), bdx = F(p2, 16), bdy = F(p2, 20);
        void Wf(uint off, float v) => M.Write32(pOut + off, BitConverter.SingleToUInt32Bits(v));
        Wf(0, (a11 * b11) + (a12 * b21));
        Wf(4, (a11 * b12) + (a12 * b22));
        Wf(8, (a21 * b11) + (a22 * b21));
        Wf(12, (a21 * b12) + (a22 * b22));
        Wf(16, (adx * b11) + (ady * b21) + bdx);
        Wf(20, (adx * b12) + (ady * b22) + bdy);
        return true;
    }

    [Export]
    public static bool DPtoLP(uint hdc, uint pPts, int count)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || count < 0)
        {
            return false;
        }

        for (int i = 0; i < count; i++)
        {
            uint addr = pPts + ((uint)i * 8);
            var p = ReadPoint(addr);
            var lp = dc.DpToLp(p.X, p.Y);
            WritePoint(addr, lp.X, lp.Y);
        }

        return true;
    }

    [Export]
    public static int GetGraphicsMode(uint hdc) => GetDc(hdc)?.S.GraphicsMode ?? 0;

    [Export]
    public static int GetMapMode(uint hdc) => GetDc(hdc)?.S.MapMode ?? 0;

    [Export]
    public static bool GetViewportExtEx(uint hdc, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null || psz == 0)
        {
            return false;
        }

        WriteSize(psz, dc.S.VpExtX, dc.S.VpExtY);
        return true;
    }

    [Export]
    public static bool GetViewportOrgEx(uint hdc, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null || ppt == 0)
        {
            return false;
        }

        WritePoint(ppt, dc.S.VpOrgX, dc.S.VpOrgY);
        return true;
    }

    [Export]
    public static bool GetWindowExtEx(uint hdc, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null || psz == 0)
        {
            return false;
        }

        WriteSize(psz, dc.S.WinExtX, dc.S.WinExtY);
        return true;
    }

    [Export]
    public static bool GetWindowOrgEx(uint hdc, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null || ppt == 0)
        {
            return false;
        }

        WritePoint(ppt, dc.S.WinOrgX, dc.S.WinOrgY);
        return true;
    }

    [Export]
    public static bool GetWorldTransform(uint hdc, uint pXform)
    {
        var dc = GetDc(hdc);
        if (dc == null || pXform == 0)
        {
            return false;
        }

        void Wf(uint off, float v) => M.Write32(pXform + off, BitConverter.SingleToUInt32Bits(v));
        Wf(0, dc.S.M11);
        Wf(4, dc.S.M12);
        Wf(8, dc.S.M21);
        Wf(12, dc.S.M22);
        Wf(16, dc.S.Dx);
        Wf(20, dc.S.Dy);
        return true;
    }

    [Export]
    public static bool LPtoDP(uint hdc, uint pPts, int count)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || count < 0)
        {
            return false;
        }

        for (int i = 0; i < count; i++)
        {
            uint addr = pPts + ((uint)i * 8);
            var p = ReadPoint(addr);
            var dp = dc.LpToDp(p.X, p.Y);
            WritePoint(addr, dp.X, dp.Y);
        }

        return true;
    }

    [Export]
    public static bool ModifyWorldTransform(uint hdc, uint pXform, uint mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || dc.S.GraphicsMode != GM_ADVANCED)
        {
            return false;
        }

        if (mode == MWT_IDENTITY)
        {
            dc.S.M11 = 1f;
            dc.S.M12 = 0f;
            dc.S.M21 = 0f;
            dc.S.M22 = 1f;
            dc.S.Dx = 0f;
            dc.S.Dy = 0f;
            return true;
        }

        if (pXform == 0)
        {
            return false;
        }

        float F(uint off) => BitConverter.UInt32BitsToSingle(M.Read32(pXform + off));
        float a11 = F(0), a12 = F(4), a21 = F(8), a22 = F(12), adx = F(16), ady = F(20);
        if (mode == MWT_LEFTMULTIPLY)
        {
            float n11 = (a11 * dc.S.M11) + (a12 * dc.S.M21);
            float n12 = (a11 * dc.S.M12) + (a12 * dc.S.M22);
            float n21 = (a21 * dc.S.M11) + (a22 * dc.S.M21);
            float n22 = (a21 * dc.S.M12) + (a22 * dc.S.M22);
            float ndx = (adx * dc.S.M11) + (ady * dc.S.M21) + dc.S.Dx;
            float ndy = (adx * dc.S.M12) + (ady * dc.S.M22) + dc.S.Dy;
            dc.S.M11 = n11;
            dc.S.M12 = n12;
            dc.S.M21 = n21;
            dc.S.M22 = n22;
            dc.S.Dx = ndx;
            dc.S.Dy = ndy;
            return true;
        }

        if (mode == MWT_RIGHTMULTIPLY)
        {
            float n11 = (dc.S.M11 * a11) + (dc.S.M12 * a21);
            float n12 = (dc.S.M11 * a12) + (dc.S.M12 * a22);
            float n21 = (dc.S.M21 * a11) + (dc.S.M22 * a21);
            float n22 = (dc.S.M21 * a12) + (dc.S.M22 * a22);
            float ndx = (dc.S.Dx * a11) + (dc.S.Dy * a21) + adx;
            float ndy = (dc.S.Dx * a12) + (dc.S.Dy * a22) + ady;
            dc.S.M11 = n11;
            dc.S.M12 = n12;
            dc.S.M21 = n21;
            dc.S.M22 = n22;
            dc.S.Dx = ndx;
            dc.S.Dy = ndy;
            return true;
        }

        return false;
    }

    [Export]
    public static bool OffsetViewportOrgEx(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (ppt != 0)
        {
            WritePoint(ppt, dc.S.VpOrgX, dc.S.VpOrgY);
        }

        dc.S.VpOrgX += x;
        dc.S.VpOrgY += y;
        return true;
    }

    [Export]
    public static bool OffsetWindowOrgEx(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (ppt != 0)
        {
            WritePoint(ppt, dc.S.WinOrgX, dc.S.WinOrgY);
        }

        dc.S.WinOrgX += x;
        dc.S.WinOrgY += y;
        return true;
    }

    [Export]
    public static bool ScaleViewportExtEx(uint hdc, int xn, int xd, int yn, int yd, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null || xd == 0 || yd == 0)
        {
            return false;
        }

        if (psz != 0)
        {
            WriteSize(psz, dc.S.VpExtX, dc.S.VpExtY);
        }

        if (dc.S.MapMode is MM_ISOTROPIC or MM_ANISOTROPIC && xn != 0 && yn != 0)
        {
            dc.S.VpExtX = dc.S.VpExtX * xn / xd;
            dc.S.VpExtY = dc.S.VpExtY * yn / yd;
        }

        return true;
    }

    [Export]
    public static bool ScaleWindowExtEx(uint hdc, int xn, int xd, int yn, int yd, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null || xd == 0 || yd == 0)
        {
            return false;
        }

        if (psz != 0)
        {
            WriteSize(psz, dc.S.WinExtX, dc.S.WinExtY);
        }

        if (dc.S.MapMode is MM_ISOTROPIC or MM_ANISOTROPIC && xn != 0 && yn != 0)
        {
            dc.S.WinExtX = dc.S.WinExtX * xn / xd;
            dc.S.WinExtY = dc.S.WinExtY * yn / yd;
        }

        return true;
    }

    [Export]
    public static int SetGraphicsMode(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || mode is not (GM_COMPATIBLE or GM_ADVANCED))
        {
            return 0;
        }

        int prev = dc.S.GraphicsMode;
        dc.S.GraphicsMode = mode;
        return prev;
    }

    [Export]
    public static int SetMapMode(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || mode < MM_TEXT || mode > MM_ANISOTROPIC)
        {
            return 0;
        }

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

    [Export]
    public static bool SetViewportExtEx(uint hdc, int x, int y, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (psz != 0)
        {
            WriteSize(psz, dc.S.VpExtX, dc.S.VpExtY);
        }

        if (dc.S.MapMode is MM_ISOTROPIC or MM_ANISOTROPIC && x != 0 && y != 0)
        {
            dc.S.VpExtX = x;
            dc.S.VpExtY = y;
        }

        return true;
    }

    [Export]
    public static bool SetViewportOrgEx(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (ppt != 0)
        {
            WritePoint(ppt, dc.S.VpOrgX, dc.S.VpOrgY);
        }

        dc.S.VpOrgX = x;
        dc.S.VpOrgY = y;
        return true;
    }

    [Export]
    public static bool SetWindowExtEx(uint hdc, int x, int y, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (psz != 0)
        {
            WriteSize(psz, dc.S.WinExtX, dc.S.WinExtY);
        }

        if (dc.S.MapMode is MM_ISOTROPIC or MM_ANISOTROPIC && x != 0 && y != 0)
        {
            dc.S.WinExtX = x;
            dc.S.WinExtY = y;
        }

        return true;
    }

    [Export]
    public static bool SetWindowOrgEx(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (ppt != 0)
        {
            WritePoint(ppt, dc.S.WinOrgX, dc.S.WinOrgY);
        }

        dc.S.WinOrgX = x;
        dc.S.WinOrgY = y;
        return true;
    }

    [Export]
    public static bool SetWorldTransform(uint hdc, uint pXform)
    {
        var dc = GetDc(hdc);
        if (dc == null || pXform == 0 || dc.S.GraphicsMode != GM_ADVANCED)
        {
            return false;
        }

        float F(uint off) => BitConverter.UInt32BitsToSingle(M.Read32(pXform + off));
        float m11 = F(0), m12 = F(4), m21 = F(8), m22 = F(12), dx = F(16), dy = F(20);
        if (Math.Abs((m11 * m22) - (m12 * m21)) < 1e-12f)
        {
            return false;
        }

        dc.S.M11 = m11;
        dc.S.M12 = m12;
        dc.S.M21 = m21;
        dc.S.M22 = m22;
        dc.S.Dx = dx;
        dc.S.Dy = dy;
        return true;
    }
}
