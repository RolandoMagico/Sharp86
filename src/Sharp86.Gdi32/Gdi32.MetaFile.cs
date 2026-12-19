using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: metafiles.</summary>
public static partial class Gdi32
{
    [Export]
    public static uint CloseEnhMetaFile(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.IsEnhMeta)
        {
            return 0;
        }

        var bounds = dc.MetaBounds;
        E.Handles.Close(hdc);
        var emf = new GdiEnhMetaFile { Bounds = bounds, Data = new byte[88] };
        emf.Handle = E.Handles.Add(emf);
        return emf.Handle;
    }

    [Export]
    public static uint CloseMetaFile(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.IsMeta)
        {
            return 0;
        }

        E.Handles.Close(hdc);
        var mf = new GdiMetaFile { Data = new byte[18] };
        mf.Handle = E.Handles.Add(mf);
        return mf.Handle;
    }

    [Export]
    public static uint CreateEnhMetaFileA(uint hdc, uint lpFilename, uint lprc, uint lpDesc)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc
        {
            IsEnhMeta = true,
            MetaFilePath = lpFilename != 0 ? A(lpFilename) : null,
            MetaBounds = lprc != 0 ? ReadRect(lprc) : new(0, 0, ScreenWidth * 100, ScreenHeight * 100),
        };
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        return dc.Handle;
    }

    [Export]
    public static uint CreateEnhMetaFileW(uint hdc, uint lpFilename, uint lprc, uint lpDesc)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc
        {
            IsEnhMeta = true,
            MetaFilePath = lpFilename != 0 ? U(lpFilename) : null,
            MetaBounds = lprc != 0 ? ReadRect(lprc) : new(0, 0, ScreenWidth * 100, ScreenHeight * 100),
        };
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        return dc.Handle;
    }

    [Export]
    public static uint CreateMetaFileA(uint pszFile)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc { IsMeta = true, MetaFilePath = pszFile != 0 ? A(pszFile) : null };
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        return dc.Handle;
    }

    [Export]
    public static uint CreateMetaFileW(uint pszFile)
    {
        var bmp = new GdiBitmap { Width = ScreenWidth, Height = ScreenHeight, Planes = 1, BitsPerPixel = 32 };
        var dc = new GdiDc { IsMeta = true, MetaFilePath = pszFile != 0 ? U(pszFile) : null };
        State.InitDcDefaults(dc, bmp);
        dc.Handle = E.Handles.Add(dc);
        return dc.Handle;
    }

    [Export]
    public static bool DeleteEnhMetaFile(uint hemf) => E.Handles.Get<GdiEnhMetaFile>(hemf) != null && E.Handles.Close(hemf);

    [Export]
    public static bool DeleteMetaFile(uint hmf) => E.Handles.Get<GdiMetaFile>(hmf) != null && E.Handles.Close(hmf);

    [Export]
    public static bool GdiComment(uint hdc, uint cbSize, uint lpData) => GetDc(hdc) != null;

    [Export]
    public static uint GetEnhMetaFileBits(uint hemf, uint nSize, uint lpData)
    {
        var emf = E.Handles.Get<GdiEnhMetaFile>(hemf);
        if (emf == null)
        {
            return 0;
        }

        if (lpData == 0)
        {
            return (uint)emf.Data.Length;
        }

        int n = Math.Min((int)nSize, emf.Data.Length);
        M.Write(lpData, emf.Data.AsSpan(0, n));
        return (uint)n;
    }

    [Export]
    public static uint GetEnhMetaFileHeader(uint hemf, uint nSize, uint lpEmh)
    {
        var emf = E.Handles.Get<GdiEnhMetaFile>(hemf);
        if (emf == null)
        {
            return 0;
        }

        if (lpEmh == 0)
        {
            return 88;
        }

        if (nSize < 88)
        {
            return 0;
        }

        M.Fill(lpEmh, 0, 88);
        M.Write32(lpEmh + 0, 1);  // EMR_HEADER
        M.Write32(lpEmh + 4, 88); // nSize
        WriteRect(lpEmh + 8, emf.Bounds);
        WriteRect(lpEmh + 24, emf.Bounds);
        M.Write32(lpEmh + 40, 0x464D4520); // ENHMETA_SIGNATURE " EMF"
        M.Write32(lpEmh + 44, 0x10000);    // nVersion
        M.Write32(lpEmh + 48, (uint)emf.Data.Length);
        return 88;
    }

    [Export]
    public static uint GetMetaFileBitsEx(uint hmf, uint cbBuffer, uint lpData)
    {
        var mf = E.Handles.Get<GdiMetaFile>(hmf);
        if (mf == null)
        {
            return 0;
        }

        if (lpData == 0)
        {
            return (uint)mf.Data.Length;
        }

        int n = Math.Min((int)cbBuffer, mf.Data.Length);
        M.Write(lpData, mf.Data.AsSpan(0, n));
        return (uint)n;
    }

    [Export]
    public static uint GetWinMetaFileBits(uint hemf, uint cbData16, uint pData16, int iMapMode, uint hdcRef)
    {
        var emf = E.Handles.Get<GdiEnhMetaFile>(hemf);
        if (emf == null)
        {
            return 0;
        }

        if (pData16 == 0)
        {
            return (uint)emf.Data.Length;
        }

        int n = Math.Min((int)cbData16, emf.Data.Length);
        M.Write(pData16, emf.Data.AsSpan(0, n));
        return (uint)n;
    }

    [Export]
    public static bool PlayEnhMetaFile(uint hdc, uint hemf, uint lprect) => GetDc(hdc) != null && E.Handles.Get<GdiEnhMetaFile>(hemf) != null;

    [Export]
    public static bool PlayMetaFile(uint hdc, uint hmf) => GetDc(hdc) != null && E.Handles.Get<GdiMetaFile>(hmf) != null;

    [Export]
    public static uint SetEnhMetaFileBits(uint nSize, uint pb)
    {
        if (pb == 0 || nSize == 0)
        {
            return 0;
        }

        var emf = new GdiEnhMetaFile { Data = M.ReadBytes(pb, (int)nSize) };
        emf.Handle = E.Handles.Add(emf);
        return emf.Handle;
    }

    [Export]
    public static uint SetMetaFileBitsEx(uint cbBuffer, uint lpData)
    {
        if (lpData == 0 || cbBuffer == 0)
        {
            return 0;
        }

        var mf = new GdiMetaFile { Data = M.ReadBytes(lpData, (int)cbBuffer) };
        mf.Handle = E.Handles.Add(mf);
        return mf.Handle;
    }

    [Export]
    public static uint SetWinMetaFileBits(uint nSize, uint lpMeta16Data, uint hdcRef, uint lpMFP)
    {
        if (lpMeta16Data == 0 || nSize == 0)
        {
            return 0;
        }

        var emf = new GdiEnhMetaFile { Data = M.ReadBytes(lpMeta16Data, (int)nSize) };
        emf.Handle = E.Handles.Add(emf);
        return emf.Handle;
    }
}
