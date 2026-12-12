using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class tmpnam
{
    public static uint Call(uint buf)
    {
        string n = @"C:\windows\temp\t" + Random.Shared.Next(0x10000, 0xFFFFF).ToString("x") + ".tmp";
        if (buf == 0)
        {
            buf = StaticBuf("tmpnam", 260);
        }

        E.WriteAnsiString(buf, n);
        return buf;
    }
}
