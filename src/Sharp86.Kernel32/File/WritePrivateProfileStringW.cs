using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WritePrivateProfileStringW
{
    public static bool Call(uint app, uint key, uint value, uint file) => IniWrite(U(app), key == 0 ? null : U(key), value == 0 ? null : U(value), U(file));
}
