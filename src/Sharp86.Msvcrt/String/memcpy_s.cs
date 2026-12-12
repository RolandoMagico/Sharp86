using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class memcpy_s
{
    public static int Call(uint d, uint size, uint s, uint n)
    {
        if (n > size)
        {
            M.Fill(d, 0, size);
            return 34;
        }

        M.Copy(d, s, n);
        return 0;
    }
}
