using Sharp86.Core;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateDIBSection
{
    public static uint Call(uint hdc, uint pbmi, uint usage, uint ppvBits, uint hSection, uint offset)
    {
        if (!ReadDibHeader(pbmi, out var info) || info.BitCount == 0) return 0;
        var dc = hdc != 0 ? GetDc(hdc) : null;
        int stride = DibStrideBytes(info.Width, info.BitCount);
        uint size = (uint)Math.Max(4, stride * info.Height);
        uint bitsPtr = E.Space.Allocate(0, size, true, 0x04, AddressSpace.MEM_PRIVATE, "dibsection");
        if (ppvBits != 0) M.Write32(ppvBits, bitsPtr);

        var bmp = new GdiBitmap
        {
            Width = info.Width,
            Height = info.Height,
            Planes = Math.Max((ushort)1, info.Planes),
            BitsPerPixel = info.BitCount,
            IsDibSection = true,
            DibBitsPtr = bitsPtr,
            DibStride = stride,
            DibTopDown = info.TopDown,
            DibCompression = info.Compression,
            MaskR = info.MaskR,
            MaskG = info.MaskG,
            MaskB = info.MaskB,
            DibPalette = ReadDibPalette(dc, pbmi, info, usage),
            OwnsGuestMemory = true,
            DibSectionHandle = hSection,
            DibSectionOffset = offset,
        };
        bmp.Handle = E.Handles.Add(bmp);
        Trace($"CreateDIBSection({info.Width}x{info.Height}x{info.BitCount}) -> 0x{bmp.Handle:X} (bits=0x{bitsPtr:X8})");
        return bmp.Handle;
    }
}
