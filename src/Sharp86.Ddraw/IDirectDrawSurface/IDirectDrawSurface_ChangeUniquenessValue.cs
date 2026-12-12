using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ddraw.DdrawShared;
using G = Sharp86.Gdi32.Gdi32Shared;
using U32 = Sharp86.User32.User32Shared;

namespace Sharp86.Ddraw;

/// <summary>Changes the uniqueness value.</summary>
[Dll(Dll), ComMethod("IDirectDrawSurface4", "ChangeUniquenessValue"), ComMethod("IDirectDrawSurface7", "ChangeUniquenessValue")]
public static class IDirectDrawSurface_ChangeUniquenessValue
{
    public static uint Call(uint self)
    {
        if (Surf(self) is { } s) s.Uniqueness++;
        return DD_OK;
    }
}
