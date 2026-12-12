using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetPrivateProfileIntA
{
    public static uint Call(uint app, uint key, int def, uint file) => int.TryParse(IniGet(A(app), A(key), def.ToString(), A(file)), out int v) ? (uint)v : (uint)def;
}
