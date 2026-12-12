using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

/// <summary>Reads the default (unnamed) string value of a key or subkey (Windows 3.1 API).</summary>
[Dll("advapi32.dll")]
public static class RegQueryValueA
{
    public static uint Call(uint hKey, uint subKey, uint data, uint pSize)
    {
        uint key = hKey;
        if (subKey != 0 && A(subKey).Length > 0)
        {
            uint phk = E.ProcessHeap.Alloc(4);
            uint r = Open(hKey, A(subKey), phk, false);
            key = M.Read32(phk);
            E.ProcessHeap.Free(phk);
            if (r != 0) return r;
        }
        try
        {
            string? path = KeyPath(key);
            if (path == null) return ERROR_INVALID_HANDLE;
            if (Store.TryGetValue(path, out var vals) && vals.ContainsKey("")) return Query(key, "", 0, data, pSize, false);
            // a key without a default value returns an empty string
            uint need = 1u;
            if (pSize != 0)
            {
                uint size = M.Read32(pSize);
                M.Write32(pSize, need);
                if (data != 0 && size < need) return ERROR_MORE_DATA;
            }
            if (data != 0) M.Write8(data, 0);
            return 0;
        }
        finally { if (key != hKey) E.Handles.Close(key); }
    }
}
