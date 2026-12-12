using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oleaut32;

/// <summary>BSTR and VARIANT helpers (no exports).</summary>
public static partial class Oleaut32Shared
{
    public const ushort VT_EMPTY = 0, VT_NULL = 1, VT_I2 = 2, VT_I4 = 3, VT_R4 = 4, VT_R8 = 5, VT_BSTR = 8, VT_DISPATCH = 9,
        VT_ERROR = 10, VT_BOOL = 11, VT_UNKNOWN = 13, VT_I1 = 16, VT_UI1 = 17, VT_UI2 = 18, VT_UI4 = 19, VT_I8 = 20, VT_UI8 = 21,
        VT_INT = 22, VT_UINT = 23, VT_BYREF = 0x4000;
    public const uint S_OK = 0, E_INVALIDARG = 0x80070057, E_OUTOFMEMORY = 0x8007000E, DISP_E_TYPEMISMATCH = 0x80020005,
        DISP_E_BADVARTYPE = 0x80020008, DISP_E_OVERFLOW = 0x8002000A;

    /// <summary>Allocates a BSTR: 4-byte byte length, the characters, a terminating 0; the BSTR points to the characters.</summary>
    public static uint AllocBstr(byte[] bytes)
    {
        uint p = E.ProcessHeap.Alloc((uint)bytes.Length + 6);
        if (p == 0) return 0;
        M.Write32(p, (uint)bytes.Length);
        M.Write(p + 4, bytes);
        M.Write16(p + 4 + (uint)bytes.Length, 0);
        return p + 4;
    }

    public static uint AllocBstr(string s) => AllocBstr(System.Text.Encoding.Unicode.GetBytes(s));

    public static void FreeBstr(uint b) { if (b != 0) E.ProcessHeap.Free(b - 4); }

    public static string BstrText(uint b) => b == 0 ? "" : M.ReadUtf16(b, (int)(M.Read32(b - 4) / 2));

    static void Release(uint unk) { if (unk != 0) E.CallGuest(M.Read32(M.Read32(unk) + 8), unk); }
    static void AddRef(uint unk) { if (unk != 0) E.CallGuest(M.Read32(M.Read32(unk) + 4), unk); }

    public static uint Clear(uint v)
    {
        ushort vt = M.Read16(v);
        if ((vt & VT_BYREF) == 0)
        {
            if (vt == VT_BSTR) FreeBstr(M.Read32(v + 8));
            else if (vt is VT_UNKNOWN or VT_DISPATCH) Release(M.Read32(v + 8));
        }
        M.Write16(v, VT_EMPTY);
        return S_OK;
    }

    public static uint Copy(uint dst, uint src)
    {
        if (dst == src) return S_OK;
        var raw = M.ReadBytes(src, 16);
        Clear(dst);
        M.Write(dst, raw);
        ushort vt = M.Read16(src);
        if (vt == VT_BSTR) M.Write32(dst + 8, M.Read32(src + 8) == 0 ? 0 : AllocBstr(BstrText(M.Read32(src + 8))));
        else if (vt is VT_UNKNOWN or VT_DISPATCH) AddRef(M.Read32(src + 8));
        return S_OK;
    }

    /// <summary>VariantChangeType for numbers, booleans and strings.</summary>
    public static uint ChangeType(uint dst, uint src, ushort vt)
    {
        ushort from = M.Read16(src);
        if (from == vt) return Copy(dst, src);
        double d;
        string? s = null;
        switch (from)
        {
            case VT_EMPTY: d = 0; break;
            case VT_I1: d = (sbyte)M.Read8(src + 8); break;
            case VT_UI1: d = M.Read8(src + 8); break;
            case VT_I2: d = (short)M.Read16(src + 8); break;
            case VT_UI2: d = M.Read16(src + 8); break;
            case VT_I4 or VT_INT: d = (int)M.Read32(src + 8); break;
            case VT_UI4 or VT_UINT: d = M.Read32(src + 8); break;
            case VT_I8: d = (long)M.Read64(src + 8); break;
            case VT_UI8: d = M.Read64(src + 8); break;
            case VT_R4: d = BitConverter.Int32BitsToSingle((int)M.Read32(src + 8)); break;
            case VT_R8: d = BitConverter.Int64BitsToDouble((long)M.Read64(src + 8)); break;
            case VT_BOOL: d = (short)M.Read16(src + 8) != 0 ? -1 : 0; break;
            case VT_BSTR:
                s = BstrText(M.Read32(src + 8));
                if (!double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d))
                {
                    if (vt != VT_BOOL) return vt == VT_BSTR ? Copy(dst, src) : DISP_E_TYPEMISMATCH;
                    if (s.Equals("true", StringComparison.OrdinalIgnoreCase)) d = -1;
                    else if (s.Equals("false", StringComparison.OrdinalIgnoreCase)) d = 0;
                    else return DISP_E_TYPEMISMATCH;
                }
                break;
            default: return DISP_E_TYPEMISMATCH;
        }
        long l = (long)Math.Round(d);
        bool Range(long min, long max) => l >= min && l <= max;
        Clear(dst);
        M.Fill(dst, 0, 16);
        switch (vt)
        {
            case VT_I1: if (!Range(sbyte.MinValue, sbyte.MaxValue)) return DISP_E_OVERFLOW; M.Write8(dst + 8, (byte)l); break;
            case VT_UI1: if (!Range(0, byte.MaxValue)) return DISP_E_OVERFLOW; M.Write8(dst + 8, (byte)l); break;
            case VT_I2: if (!Range(short.MinValue, short.MaxValue)) return DISP_E_OVERFLOW; M.Write16(dst + 8, (ushort)l); break;
            case VT_UI2: if (!Range(0, ushort.MaxValue)) return DISP_E_OVERFLOW; M.Write16(dst + 8, (ushort)l); break;
            case VT_I4 or VT_INT: if (!Range(int.MinValue, int.MaxValue)) return DISP_E_OVERFLOW; M.Write32(dst + 8, (uint)l); break;
            case VT_UI4 or VT_UINT: if (!Range(0, uint.MaxValue)) return DISP_E_OVERFLOW; M.Write32(dst + 8, (uint)l); break;
            case VT_I8 or VT_UI8: M.Write64(dst + 8, (ulong)l); break;
            case VT_R4: M.Write32(dst + 8, (uint)BitConverter.SingleToInt32Bits((float)d)); break;
            case VT_R8: M.Write64(dst + 8, (ulong)BitConverter.DoubleToInt64Bits(d)); break;
            case VT_BOOL: M.Write16(dst + 8, d != 0 ? (ushort)0xFFFF : (ushort)0); break;
            case VT_BSTR:
                string text = s ?? (from == VT_BOOL ? (d != 0 ? "True" : "False") : d.ToString(System.Globalization.CultureInfo.InvariantCulture));
                M.Write32(dst + 8, AllocBstr(text));
                break;
            default: return DISP_E_BADVARTYPE;
        }
        M.Write16(dst, vt);
        return S_OK;
    }
}
