using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcsncpy_s
{
    public static int Call(uint d, uint size, uint s, uint count)
    {
        string t = U(s);
        int n = (int)Math.Min((uint)t.Length, Math.Min(count, size - 1));
        M.WriteUtf16(d, t[..n]);
        return 0;
    }
}
