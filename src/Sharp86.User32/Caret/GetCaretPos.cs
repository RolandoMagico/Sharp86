using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the position of the text cursor.</summary>
[Dll("user32.dll")]
public static class GetCaretPos
{
    public static bool Call(uint pt)
    {
        M.Write32(pt, (uint)Ui.CaretX);
        M.Write32(pt + 4, (uint)Ui.CaretY);
        return true;
    }
}
