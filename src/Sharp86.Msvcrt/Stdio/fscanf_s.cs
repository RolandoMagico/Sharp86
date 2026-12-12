using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fscanf_s
{
    public static int Call(ApiCall c, uint f, uint fmt) => fscanf.Call(c, f, fmt);
}
