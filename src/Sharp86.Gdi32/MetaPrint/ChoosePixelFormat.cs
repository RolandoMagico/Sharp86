using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ChoosePixelFormat
{
    public static int Call(uint hdc, uint ppfd) => GetDc(hdc) != null && ppfd != 0 ? 1 : 0;
}
