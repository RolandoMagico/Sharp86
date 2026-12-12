using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class AddFontMemResourceEx
{
    public static uint Call(uint pFileView, uint cjSize, uint pvResrved, uint pNumFonts)
    {
        if (pNumFonts != 0) M.Write32(pNumFonts, 1);
        return 0x30001;
    }
}
