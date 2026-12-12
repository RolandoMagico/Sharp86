using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fgetws
{
    public static uint Call(uint buf, int n, uint f)
    {
        int i = 0;
        while (i < n - 1)
        {
            uint c = fgetwc.Call(f);
            if (c == 0xFFFF)
                break;
            M.Write16(buf + (uint)i++ * 2, (ushort)c);
            if (c == '\n')
                break;
        }

        if (i == 0)
            return 0;
        M.Write16(buf + (uint)i * 2, 0);
        return buf;
    }
}
