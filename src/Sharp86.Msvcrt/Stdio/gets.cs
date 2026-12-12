using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class gets
{
    public static uint Call(uint buf)
    {
        int i = 0, c;
        while ((c = FileGetc(Iob)) >= 0 && c != '\n')
            M.Write8(buf + (uint)i++, (byte)c);
        if (c < 0 && i == 0)
            return 0;
        M.Write8(buf + (uint)i, 0);
        return buf;
    }
}
