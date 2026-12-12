using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetDeviceGammaRamp
{
    public static bool Call(uint hdc, uint pRamp)
    {
        if (GetDc(hdc) == null || pRamp == 0) return false;
        M.Write(pRamp, State.SystemGammaRamp);
        return true;
    }
}
