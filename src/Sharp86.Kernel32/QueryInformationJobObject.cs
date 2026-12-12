using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class QueryInformationJobObject
{
    public static bool Call(uint job, uint cls, uint info, uint len, uint ret)
    {
        if (info != 0)
            M.Fill(info, 0, len);
        if (ret != 0)
            M.Write32(ret, len);
        return true;
    }
}
