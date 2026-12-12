using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fwrite
{
    public static uint Call(uint buf, uint size, uint count, uint f)
    {
        uint total = size * count;
        if (total == 0)
            return 0;
        if (!FileWrite(f, M.ReadBytes(buf, (int)total)))
        {
            SetFlag(f, IOERR, true);
            return 0;
        }

        return count;
    }
}
