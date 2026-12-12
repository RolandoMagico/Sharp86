using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fgetwc
{
    public static uint Call(uint f)
    {
        int c = FileGetc(f);
        if (c < 0)
            return 0xFFFF;
        if (c < 0x80)
            return (uint)c;
        return Emulator.Ansi.GetString([(byte)c])[0];
    }
}
