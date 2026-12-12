using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_findnext"), Export("_findnext32")]
public static class _findnext
{
    public static int Call(int h, uint data) => FindNextCore(h, data, 0);
}
