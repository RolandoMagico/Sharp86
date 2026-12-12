using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_findnext64"), Export("_findnexti64")]
public static class _findnext64
{
    public static int Call(int h, uint data) => FindNextCore(h, data, 2);
}
