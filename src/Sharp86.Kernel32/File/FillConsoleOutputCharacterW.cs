using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FillConsoleOutputCharacterW
{
    public static bool Call(uint h, uint ch, uint len, uint coord, uint pWritten) => FillConsoleOutputCharacterA.Call(h, ch, len, coord, pWritten);
}
