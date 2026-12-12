using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[DataExport, Export("??_7type_info@@6B@")]
public static class type_info_vftable
{
    public static uint Call(ApiCall c)
    {
        uint vt = E.ProcessHeap.Alloc(8, true);
        M.Write32(vt, E.Api.Resolve("msvcrt.dll", "??_Gtype_info@@UAEPAXI@Z", false));
        return vt;
    }
}
