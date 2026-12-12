using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oledlg;

/// <summary>Checks whether an OLE object can be converted (no).</summary>
[Dll("oledlg.dll"), Ordinal(2)]
public static class OleUICanConvertOrActivateAs
{
    public static bool Call(uint clsid, bool isLinked, uint format) => false;
}
