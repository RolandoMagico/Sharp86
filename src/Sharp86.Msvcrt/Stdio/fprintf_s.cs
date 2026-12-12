using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fprintf_s
{
    public static int Call(ApiCall c, uint f, uint fmt) => fprintf.Call(c, f, fmt);
}
