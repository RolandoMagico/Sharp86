using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oleacc;

/// <summary>Returns an accessible object to a client (there are no clients).</summary>
[Dll("oleacc.dll")]
public static class LresultFromObject
{
    public static uint Call(uint iid, uint wParam, uint unk) => 0x80004001;
}
