using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetInformationJobObject
{
    public static bool Call(uint job, uint cls, uint info, uint len) => true;
}
