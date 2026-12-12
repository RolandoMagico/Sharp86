using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetProfileStringA
{
    public static uint Call(uint app, uint key, uint def, uint buf, uint size) => GetPrivateProfileStringA.Call(app, key, def, buf, size, 0);
}
