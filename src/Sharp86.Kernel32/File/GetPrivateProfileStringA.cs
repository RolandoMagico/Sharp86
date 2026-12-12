using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetPrivateProfileStringA
{
    public static uint Call(uint app, uint key, uint def, uint buf, uint size, uint file)
    {
        string v = IniGet(app == 0 ? null : A(app), key == 0 ? null : A(key), def == 0 ? "" : A(def), A(file));
        return IniOut(v, buf, size, false, app == 0 || key == 0);
    }
}
