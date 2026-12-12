using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Moves the text cursor.</summary>
[Dll("user32.dll")]
public static class SetCaretPos
{
    public static bool Call(int x, int y)
    {
        Ui.CaretX = x;
        Ui.CaretY = y;
        return true;
    }
}
