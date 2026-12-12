using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetTextFaceA
{
    public static int Call(uint hdc, int c, uint pName)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        string name = dc.S.Font.FaceName;
        if (pName == 0) return name.Length + 1;
        return (int)OutTruncA(name, pName, (uint)Math.Max(0, c)) + 1;
    }
}
