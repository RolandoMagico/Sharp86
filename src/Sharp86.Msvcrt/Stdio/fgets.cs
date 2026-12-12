using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fgets
{
    public static uint Call(uint buf, int n, uint f)
    {
        if (n <= 0)
            return 0;
        int i = 0;
        while (i < n - 1)
        {
            int c = FileGetc(f);
            if (c < 0)
                break;
            M.Write8(buf + (uint)i++, (byte)c);
            if (c == '\n')
                break;
        }

        if (i == 0)
            return 0;
        M.Write8(buf + (uint)i, 0);
        return buf;
    }
}
