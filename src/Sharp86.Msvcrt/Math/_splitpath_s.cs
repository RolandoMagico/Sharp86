using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _splitpath_s
{
    public static int Call(uint path, uint drive, uint ds, uint dir, uint dirs, uint fname, uint fs, uint ext, uint es)
    {
        _splitpath.Call(path, drive, dir, fname, ext);
        return 0;
    }
}
