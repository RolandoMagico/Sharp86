using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>version.dll (file version resources).</summary>
[Dll("version.dll")]
public static partial class Version
{
    /// <summary>The RT_VERSION resource of a PE file on the host, or null.</summary>
    public static byte[]? ReadVersionResource(string winPath)
    {
        string host = E.Paths.ToHost(winPath);
        if (!File.Exists(host))
        {
            // a bare name like "WA.exe" refers to a loaded module
            var m = E.Modules.FirstOrDefault(m => m.Image != null && string.Equals(m.Name, Path.GetFileName(winPath), StringComparison.OrdinalIgnoreCase));
            if (m == null)
            {
                return null;
            }

            host = m.HostPath;
        }

        byte[] f;
        try
        {
            f = File.ReadAllBytes(host);
        }
        catch (IOException)
        {
            return null;
        }

        if (f.Length < 0x40 || f[0] != 'M' || f[1] != 'Z')
        {
            return null;
        }

        int nt = BitConverter.ToInt32(f, 0x3C);
        if (nt + 24 > f.Length || BitConverter.ToUInt32(f, nt) != 0x4550)
        {
            return null;
        }

        int nSec = BitConverter.ToUInt16(f, nt + 6), optSize = BitConverter.ToUInt16(f, nt + 20), opt = nt + 24;
        if (BitConverter.ToUInt16(f, opt) != 0x10B)
        {
            return null;
        }

        uint rsrc = BitConverter.ToUInt32(f, opt + 96 + 16);
        if (rsrc == 0)
        {
            return null;
        }

        int secs = opt + optSize;
        int Off(uint rva)
        {
            for (int i = 0; i < nSec; i++)
            {
                int s = secs + (i * 40);
                uint va = BitConverter.ToUInt32(f, s + 12), vsz = Math.Max(BitConverter.ToUInt32(f, s + 8), BitConverter.ToUInt32(f, s + 16)), raw = BitConverter.ToUInt32(f, s + 20);
                if (rva >= va && rva < va + vsz)
                {
                    return (int)(raw + rva - va);
                }
            }

            return -1;
        }

        int root = Off(rsrc);
        if (root < 0)
        {
            return null;
        }

        // type 16 (RT_VERSION) -> first name -> first language
        int dir = root;
        for (int level = 0; level < 3; level++)
        {
            int n = BitConverter.ToUInt16(f, dir + 12) + BitConverter.ToUInt16(f, dir + 14);
            int pick = -1;
            for (int i = 0; i < n; i++)
            {
                int e = dir + 16 + (i * 8);
                uint id = BitConverter.ToUInt32(f, e);
                if (level > 0 || id == 16)
                {
                    pick = e;
                    break;
                }
            }

            if (pick < 0)
            {
                return null;
            }

            uint target = BitConverter.ToUInt32(f, pick + 4);
            if (level < 2)
            {
                if ((target & 0x80000000) == 0)
                {
                    return null;
                }

                dir = root + (int)(target & 0x7FFFFFFF);
            }
            else
            {
                int entry = root + (int)target;
                int data = Off(BitConverter.ToUInt32(f, entry));
                int size = BitConverter.ToInt32(f, entry + 4);
                return data < 0 || data + size > f.Length ? null : f.AsSpan(data, size).ToArray();
            }
        }

        return null;
    }

    /// <summary>
    /// Finds a node by a path like "\\StringFileInfo\\040904b0\\ProductName". Node: wLength, wValueLength, wType,
    /// szKey (UTF-16), padding, value, padding, children.
    /// </summary>
    public static (uint Value, uint Length, bool Text)? FindValue(uint block, string sub)
    {
        var parts = sub.Split('\\', StringSplitOptions.RemoveEmptyEntries);
        uint node = block;
        foreach (var part in parts)
        {
            uint end = node + M.Read16(node);
            string key = M.ReadUtf16(node + 6);
            uint value = Align4(node + 6 + ((uint)(key.Length + 1) * 2));
            uint valLen = M.Read16(node + 2);
            uint child = Align4(value + (M.Read16(node + 4) == 1 ? valLen * 2 : valLen));
            uint found = 0;
            while (child + 6 < end)
            {
                ushort len = M.Read16(child);
                if (len == 0)
                {
                    break;
                }

                if (string.Equals(M.ReadUtf16(child + 6), part, StringComparison.OrdinalIgnoreCase))
                {
                    found = child;
                    break;
                }

                child = Align4(child + len);
            }

            if (found == 0)
            {
                return null;
            }

            node = found;
        }

        string k = M.ReadUtf16(node + 6);
        uint v = Align4(node + 6 + ((uint)(k.Length + 1) * 2));
        return (v, M.Read16(node + 2), M.Read16(node + 4) == 1);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Copies the version resource (VS_VERSIONINFO) of a file.</summary>
    [Export]
    public static bool GetFileVersionInfoA(uint file, uint handle, uint length, uint data)
    {
        var res = ReadVersionResource(A(file));
        if (res == null)
        {
            return FailB(1813);
        }

        if (data == 0 || length == 0)
        {
            return FailB(122);
        }

        M.Write(data, res.AsSpan(0, (int)Math.Min(length, (uint)res.Length)));
        return true;
    }

    /// <summary>Returns the buffer size needed for the version resource of a file.</summary>
    [Export]
    public static uint GetFileVersionInfoSizeA(uint file, uint pHandle)
    {
        if (pHandle != 0)
        {
            M.Write32(pHandle, 0);
        }

        var res = ReadVersionResource(A(file));
        if (res == null)
        {
            return Fail(1813); // ERROR_RESOURCE_TYPE_NOT_FOUND
        }

        // twice the size, as on Windows: room for the ANSI copies made by VerQueryValueA
        return (uint)res.Length * 2;
    }

    /// <summary>Returns the buffer size needed for the version resource of a file.</summary>
    [Export]
    public static uint GetFileVersionInfoSizeW(uint file, uint pHandle)
    {
        if (pHandle != 0)
        {
            M.Write32(pHandle, 0);
        }

        var res = ReadVersionResource(U(file));
        if (res == null)
        {
            return Fail(1813); // ERROR_RESOURCE_TYPE_NOT_FOUND
        }

        // twice the size, as on Windows: room for the ANSI copies made by VerQueryValueA
        return (uint)res.Length * 2;
    }

    /// <summary>Copies the version resource (VS_VERSIONINFO) of a file.</summary>
    [Export]
    public static bool GetFileVersionInfoW(uint file, uint handle, uint length, uint data)
    {
        var res = ReadVersionResource(U(file));
        if (res == null)
        {
            return FailB(1813);
        }

        if (data == 0 || length == 0)
        {
            return FailB(122);
        }

        M.Write(data, res.AsSpan(0, (int)Math.Min(length, (uint)res.Length)));
        return true;
    }

    /// <summary>Returns a value from a version resource; strings are returned as ANSI.</summary>
    [Export]
    public static bool VerQueryValueA(uint block, uint subBlock, uint ppBuffer, uint pLength)
    {
        var r = FindValue(block, A(subBlock));
        if (r == null)
        {
            return false;
        }

        uint value = r.Value.Value;
        if (r.Value.Text)
        {
            // ANSI copy in the second half of the buffer (GetFileVersionInfoSize returned twice the size)
            string s = M.ReadUtf16(value, (int)r.Value.Length);
            uint size = M.Read16(block);
            value = block + size + ((value - block) / 2);
            E.WriteAnsiString(value, s);
        }

        M.Write32(ppBuffer, value);
        if (pLength != 0)
        {
            M.Write32(pLength, r.Value.Length);
        }

        return r.Value.Length > 0 || !r.Value.Text;
    }

    /// <summary>Returns a value from a version resource ("\\", "\\VarFileInfo\\Translation", "\\StringFileInfo\\lang\\Name").</summary>
    [Export]
    public static bool VerQueryValueW(uint block, uint subBlock, uint ppBuffer, uint pLength)
    {
        var r = FindValue(block, U(subBlock));
        if (r == null)
        {
            return false;
        }

        M.Write32(ppBuffer, r.Value.Value);
        if (pLength != 0)
        {
            M.Write32(pLength, r.Value.Length);
        }

        return r.Value.Length > 0 || !r.Value.Text;
    }

    // ------------------------------------------------------------------ private helpers

    private static uint Align4(uint v) => (v + 3) & ~3u;
}
