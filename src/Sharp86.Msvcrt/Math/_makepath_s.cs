using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _makepath_s
{
    public static int Call(uint buf, uint size, uint drive, uint dir, uint fname, uint ext)
    {
        _makepath.Call(buf, drive, dir, fname, ext);
        return 0;
    }
}
