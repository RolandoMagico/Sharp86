using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Advapi32.Advapi32Shared;

namespace Sharp86.Advapi32;

/// <summary>Sets the default (unnamed) string value of a key or subkey (Windows 3.1 API).</summary>
[Dll("advapi32.dll")]
public static class RegSetValueA
{
    public static uint Call(uint hKey, uint subKey, uint type, uint data, uint size)
    {
        if (type != 1) return ERROR_INVALID_PARAMETER; // REG_SZ only
        uint key = hKey;
        if (subKey != 0 && A(subKey).Length > 0)
        {
            uint phk = E.ProcessHeap.Alloc(4);
            uint r = Open(hKey, A(subKey), phk, true);
            key = M.Read32(phk);
            E.ProcessHeap.Free(phk);
            if (r != 0) return r;
        }
        string text = A(data);
        uint tmp = E.ProcessHeap.Alloc((uint)text.Length + 1);
        E.WriteAnsiString(tmp, text);
        uint result = Set(key, "", 1, tmp, (uint)(text.Length + 1) * 1u, false);
        E.ProcessHeap.Free(tmp);
        if (key != hKey) E.Handles.Close(key);
        return result;
    }
}
