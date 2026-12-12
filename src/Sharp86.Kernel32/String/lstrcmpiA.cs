using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class lstrcmpiA
{
    public static int Call(uint a, uint b) => Math.Sign(string.Compare(A(a), A(b), StringComparison.OrdinalIgnoreCase));
}
