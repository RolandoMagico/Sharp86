using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Reports whether the clip list changed.</summary>
[Dll(Dll), ComMethod("IDirectDrawClipper", "IsClipListChanged")]
public static class IDirectDrawClipper_IsClipListChanged
{
    public static uint Call(uint self, uint pChanged)
    {
        if (pChanged != 0) M.Write32(pChanged, 0);
        return DD_OK;
    }
}
