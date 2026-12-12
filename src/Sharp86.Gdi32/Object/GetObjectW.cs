using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetObjectW
{
    public static int Call(uint h, int c, uint pv) => GetObjectA.GetObjectImpl(h, c, pv, wide: true);
}
