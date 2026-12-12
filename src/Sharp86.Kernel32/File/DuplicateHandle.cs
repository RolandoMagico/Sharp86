using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class DuplicateHandle
{
    public static bool Call(uint sp, uint src, uint dp, uint pDst, uint access, bool inherit, uint options)
    {
        if (pDst != 0)
            M.Write32(pDst, src);
        return true;
    }
}
