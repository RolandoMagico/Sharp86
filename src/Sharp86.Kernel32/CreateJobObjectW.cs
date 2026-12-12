using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CreateJobObjectW
{
    public static uint Call(uint sa, uint name) => E.Handles.Add(new EventObject());
}
