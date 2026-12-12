using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Registers a class factory of the program.</summary>
[Dll("ole32.dll")]
public static class CoRegisterClassObject
{
    public static uint Call(uint clsid, uint unk, uint context, uint flags, uint pCookie)
    {
        if (pCookie != 0) M.Write32(pCookie, 1);
        return S_OK;
    }
}
