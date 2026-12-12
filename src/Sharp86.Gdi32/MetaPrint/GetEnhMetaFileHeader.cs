using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetEnhMetaFileHeader
{
    public static uint Call(uint hemf, uint nSize, uint lpEmh)
    {
        var emf = E.Handles.Get<GdiEnhMetaFile>(hemf);
        if (emf == null) return 0;
        if (lpEmh == 0) return 88;
        if (nSize < 88) return 0;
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
}
