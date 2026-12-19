using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>oleaut32.dll (BSTR, VARIANT).</summary>
[Dll("oleaut32.dll")]
public static partial class Oleaut32
{
    public const ushort VT_EMPTY = 0;
    public const ushort VT_NULL = 1;
    public const ushort VT_I2 = 2;
    public const ushort VT_I4 = 3;
    public const ushort VT_R4 = 4;
    public const ushort VT_R8 = 5;
    public const ushort VT_BSTR = 8;
    public const ushort VT_DISPATCH = 9;
    public const ushort VT_ERROR = 10;
    public const ushort VT_BOOL = 11;
    public const ushort VT_UNKNOWN = 13;
    public const ushort VT_I1 = 16;
    public const ushort VT_UI1 = 17;
    public const ushort VT_UI2 = 18;
    public const ushort VT_UI4 = 19;
    public const ushort VT_I8 = 20;
    public const ushort VT_UI8 = 21;
    public const ushort VT_INT = 22;
    public const ushort VT_UINT = 23;
    public const ushort VT_BYREF = 0x4000;
    public const uint S_OK = 0;
    public const uint E_INVALIDARG = 0x80070057;
    public const uint E_OUTOFMEMORY = 0x8007000E;
    public const uint DISP_E_TYPEMISMATCH = 0x80020005;
    public const uint DISP_E_BADVARTYPE = 0x80020008;
    public const uint DISP_E_OVERFLOW = 0x8002000A;

    /// <summary>Allocates a BSTR: 4-byte byte length, the characters, a terminating 0; the BSTR points to the characters.</summary>
    public static uint AllocBstr(byte[] bytes)
    {
        uint p = E.ProcessHeap.Alloc((uint)bytes.Length + 6);
        if (p == 0)
        {
            return 0;
        }

        M.Write32(p, (uint)bytes.Length);
        M.Write(p + 4, bytes);
        M.Write16(p + 4 + (uint)bytes.Length, 0);
        return p + 4;
    }

    public static uint AllocBstr(string s) => AllocBstr(System.Text.Encoding.Unicode.GetBytes(s));

    public static void FreeBstr(uint b)
    {
        if (b != 0)
        {
            E.ProcessHeap.Free(b - 4);
        }
    }

    public static string BstrText(uint b) => b == 0 ? string.Empty : M.ReadUtf16(b, (int)(M.Read32(b - 4) / 2));

    public static uint Clear(uint v)
    {
        ushort vt = M.Read16(v);
        if ((vt & VT_BYREF) == 0)
        {
            if (vt == VT_BSTR)
            {
                FreeBstr(M.Read32(v + 8));
            }
            else if (vt is VT_UNKNOWN or VT_DISPATCH)
            {
                Release(M.Read32(v + 8));
            }
        }

        M.Write16(v, VT_EMPTY);
        return S_OK;
    }

    public static uint Copy(uint dst, uint src)
    {
        if (dst == src)
        {
            return S_OK;
        }

        var raw = M.ReadBytes(src, 16);
        Clear(dst);
        M.Write(dst, raw);
        ushort vt = M.Read16(src);
        if (vt == VT_BSTR)
        {
            M.Write32(dst + 8, M.Read32(src + 8) == 0 ? 0 : AllocBstr(BstrText(M.Read32(src + 8))));
        }
        else if (vt is VT_UNKNOWN or VT_DISPATCH)
        {
            AddRef(M.Read32(src + 8));
        }

        return S_OK;
    }

    /// <summary>VariantChangeType for numbers, booleans and strings.</summary>
    public static uint ChangeType(uint dst, uint src, ushort vt)
    {
        ushort from = M.Read16(src);
        if (from == vt)
        {
            return Copy(dst, src);
        }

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
                    if (vt != VT_BOOL)
                    {
                        return vt == VT_BSTR ? Copy(dst, src) : DISP_E_TYPEMISMATCH;
                    }

                    if (s.Equals("true", StringComparison.OrdinalIgnoreCase))
                    {
                        d = -1;
                    }
                    else if (s.Equals("false", StringComparison.OrdinalIgnoreCase))
                    {
                        d = 0;
                    }
                    else
                    {
                        return DISP_E_TYPEMISMATCH;
                    }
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
            case VT_I1:
                if (!Range(sbyte.MinValue, sbyte.MaxValue))
                {
                    return DISP_E_OVERFLOW;
                }

                M.Write8(dst + 8, (byte)l);
                break;
            case VT_UI1:
                if (!Range(0, byte.MaxValue))
                {
                    return DISP_E_OVERFLOW;
                }

                M.Write8(dst + 8, (byte)l);
                break;
            case VT_I2:
                if (!Range(short.MinValue, short.MaxValue))
                {
                    return DISP_E_OVERFLOW;
                }

                M.Write16(dst + 8, (ushort)l);
                break;
            case VT_UI2:
                if (!Range(0, ushort.MaxValue))
                {
                    return DISP_E_OVERFLOW;
                }

                M.Write16(dst + 8, (ushort)l);
                break;
            case VT_I4 or VT_INT:
                if (!Range(int.MinValue, int.MaxValue))
                {
                    return DISP_E_OVERFLOW;
                }

                M.Write32(dst + 8, (uint)l);
                break;
            case VT_UI4 or VT_UINT:
                if (!Range(0, uint.MaxValue))
                {
                    return DISP_E_OVERFLOW;
                }

                M.Write32(dst + 8, (uint)l);
                break;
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

    // ------------------------------------------------------------------ exported functions

    /// <summary>Allocates a BSTR from a UTF-16 string.</summary>
    [Export]
    [Ordinal(2)]
    public static uint SysAllocString(uint s) => s == 0 ? 0 : AllocBstr(U(s));

    /// <summary>Allocates a BSTR from bytes.</summary>
    [Export]
    [Ordinal(150)]
    public static uint SysAllocStringByteLen(uint s, uint length) => AllocBstr(s == 0 ? new byte[length] : M.ReadBytes(s, (int)length));

    /// <summary>Allocates a BSTR of a given length.</summary>
    [Export]
    [Ordinal(4)]
    public static uint SysAllocStringLen(uint s, uint length) => AllocBstr(s == 0 ? new byte[length * 2] : M.ReadBytes(s, (int)length * 2));

    /// <summary>Frees a BSTR.</summary>
    [Export]
    [Ordinal(6)]
    public static void SysFreeString(uint b) => FreeBstr(b);

    /// <summary>Replaces a BSTR by a copy of a string.</summary>
    [Export]
    [Ordinal(3)]
    public static bool SysReAllocString(uint pBstr, uint s)
    {
        uint n = s == 0 ? AllocBstr(string.Empty) : AllocBstr(U(s));
        FreeBstr(M.Read32(pBstr));
        M.Write32(pBstr, n);
        return n != 0;
    }

    /// <summary>Replaces a BSTR by a string of a given length.</summary>
    [Export]
    [Ordinal(5)]
    public static bool SysReAllocStringLen(uint pBstr, uint s, uint length)
    {
        uint n = AllocBstr(s == 0 ? new byte[length * 2] : M.ReadBytes(s, (int)length * 2));
        FreeBstr(M.Read32(pBstr));
        M.Write32(pBstr, n);
        return n != 0;
    }

    /// <summary>Returns the length of a BSTR in bytes.</summary>
    [Export]
    [Ordinal(149)]
    public static uint SysStringByteLen(uint b) => b == 0 ? 0 : M.Read32(b - 4);

    /// <summary>Returns the length of a BSTR in characters.</summary>
    [Export]
    [Ordinal(7)]
    public static uint SysStringLen(uint b) => b == 0 ? 0 : M.Read32(b - 4) / 2;

    /// <summary>Converts a VARIANT to another type (numbers, booleans, strings).</summary>
    [Export]
    [Ordinal(12)]
    public static uint VariantChangeType(uint dst, uint src, uint flags, uint vt) => ChangeType(dst, src, (ushort)vt);

    /// <summary>Converts a VARIANT to another type (numbers, booleans, strings).</summary>
    [Export]
    [Ordinal(147)]
    public static uint VariantChangeTypeEx(uint dst, uint src, uint lcid, uint flags, uint vt) => ChangeType(dst, src, (ushort)vt);

    /// <summary>Clears a VARIANT (frees a BSTR, releases an object).</summary>
    [Export]
    [Ordinal(9)]
    public static uint VariantClear(uint v) => Clear(v);

    /// <summary>Copies a VARIANT (BSTRs are duplicated, objects AddRef'ed).</summary>
    [Export]
    [Ordinal(10)]
    public static uint VariantCopy(uint dst, uint src) => Copy(dst, src);

    /// <summary>Copies a VARIANT.</summary>
    [Export]
    [Ordinal(11)]
    public static uint VariantCopyInd(uint dst, uint src) => Copy(dst, src);

    /// <summary>Initializes a VARIANT (VT_EMPTY).</summary>
    [Export]
    [Ordinal(8)]
    public static void VariantInit(uint v) => M.Write16(v, VT_EMPTY);

    // ------------------------------------------------------------------ private helpers

    private static void Release(uint unk)
    {
        if (unk != 0)
        {
            E.CallGuest(M.Read32(M.Read32(unk) + 8), unk);
        }
    }

    private static void AddRef(uint unk)
    {
        if (unk != 0)
        {
            E.CallGuest(M.Read32(M.Read32(unk) + 4), unk);
        }
    }
}
