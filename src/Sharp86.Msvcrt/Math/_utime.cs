using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_utime"), Export("_utime32"), Export("_utime64")]
public static class _utime
{
    public static int Call(uint path, uint times)
    {
        try
        {
            File.SetLastWriteTimeUtc(E.Paths.ToHost(A(path)), DateTime.UtcNow);
            return 0;
        }
        catch
        {
            SetErrno(2);
            return -1;
        }
    }
}
