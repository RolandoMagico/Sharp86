using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CreateFileW
{
    public static uint Call(uint name, uint access, uint share, uint sa, uint disp, uint flags, uint tmpl) => CreateFileCore(U(name), access, disp, flags);
}
