using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFullPathNameW
{
    public static uint Call(uint name, uint size, uint buf, uint filePart)
    {
        string full = FullWinPath(U(name));
        uint r = OutW(full, buf, size);
        if (filePart != 0 && r < size)
        {
            int idx = full.LastIndexOf('\\');
            M.Write32(filePart, idx >= 0 && idx < full.Length - 1 ? buf + (uint)(idx + 1) * 2 : 0);
        }

        return r;
    }
}
