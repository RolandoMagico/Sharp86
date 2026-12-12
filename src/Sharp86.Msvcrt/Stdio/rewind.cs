using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class rewind
{
    public static void Call(uint f)
    {
        SeekCore(f, 0, 0);
        clearerr.Call(f);
    }
}
