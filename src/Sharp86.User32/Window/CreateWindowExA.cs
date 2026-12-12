using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Creates a window: sends WM_NCCREATE, WM_CREATE, WM_SIZE and WM_MOVE, and shows it if WS_VISIBLE is set. The window is not displayed on the Mac; it draws into an off-screen bitmap.</summary>
[Dll("user32.dll")]
public static class CreateWindowExA
{
    public static uint Call(uint exStyle, uint className, uint windowName, uint style, int x, int y, int width, int height, uint parent, uint menu, uint hInstance, uint param) => CreateWindowCore(exStyle, className, windowName, style, x, y, width, height, parent, menu, hInstance, param, false);
}
