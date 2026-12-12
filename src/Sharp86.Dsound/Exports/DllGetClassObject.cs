using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>COM class factory (CoCreateInstance). Not supported yet; use DirectSoundCreate.</summary>
[Dll(Dll), Ordinal(5)]
public static class DllGetClassObject
{
    public static uint Call(uint clsid, uint iid, uint ppv)
    {
        if (ppv != 0) M.Write32(ppv, 0);
        return CLASS_E_CLASSNOTAVAILABLE;
    }
}
