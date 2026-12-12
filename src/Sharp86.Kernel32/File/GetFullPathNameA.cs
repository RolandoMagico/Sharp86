using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFullPathNameA
{
    public static uint Call(uint name, uint size, uint buf, uint filePart)
    {
        string full = FullWinPath(A(name));
        uint r = OutA(full, buf, size);
        if (filePart != 0 && r < size)
        {
            int idx = full.LastIndexOf('\\');
            M.Write32(filePart, idx >= 0 && idx < full.Length - 1 ? buf + (uint)Emulator.Ansi.GetByteCount(full[..(idx + 1)]) : 0);
        }

        return r;
    }
}
