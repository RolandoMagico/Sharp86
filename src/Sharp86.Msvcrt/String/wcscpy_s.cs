using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcscpy_s
{
    public static int Call(uint d, uint size, uint s)
    {
        string t = U(s);
        if (t.Length + 1 > size)
        {
            if (size > 0)
                M.Write16(d, 0);
            return 34;
        }

        M.WriteUtf16(d, t);
        return 0;
    }
}
