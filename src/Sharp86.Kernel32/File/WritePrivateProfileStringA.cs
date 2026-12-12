using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WritePrivateProfileStringA
{
    public static bool Call(uint app, uint key, uint value, uint file) => IniWrite(A(app), key == 0 ? null : A(key), value == 0 ? null : A(value), A(file));
}
