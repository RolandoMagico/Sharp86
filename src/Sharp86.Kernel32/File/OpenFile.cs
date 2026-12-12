using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Opens, creates, tests or deletes a file (16-bit compatible API).</summary>
[Dll("kernel32.dll")]
public static class OpenFile
{
    public static uint Call(uint name, uint ofs, uint style)
    {
        // OFSTRUCT: cBytes, fFixedDisk, nErrCode, Reserved1, Reserved2, szPathName[128]
        const uint OF_WRITE = 0x1, OF_READWRITE = 0x2, OF_PARSE = 0x100, OF_DELETE = 0x200, OF_CREATE = 0x1000, OF_EXIST = 0x4000;
        string file = A(name);
        M.Fill(ofs, 0, 136);
        M.Write8(ofs, 136);
        M.Write8(ofs + 1, 1);
        GetFullPathNameA.Call(name, 128, ofs + 8, 0);
        if ((style & OF_PARSE) != 0) return 0;
        if ((style & OF_DELETE) != 0)
        {
            if (DeleteFileA.Call(name)) return 1;
            M.Write16(ofs + 2, (ushort)E.LastError);
            return 0xFFFFFFFF;
        }
        uint access = (style & 3) == OF_WRITE ? 0x40000000u : (style & 3) == OF_READWRITE ? 0xC0000000u : 0x80000000u;
        uint h = CreateFileA.Call(name, access, 3, 0, (style & OF_CREATE) != 0 ? 2u : 3u, 0x80, 0);
        if (h == 0xFFFFFFFF)
        {
            M.Write16(ofs + 2, (ushort)E.LastError);
            return 0xFFFFFFFF; // HFILE_ERROR
        }
        if ((style & OF_EXIST) != 0) { E.Handles.Close(h); return 1; }
        return h;
    }
}
