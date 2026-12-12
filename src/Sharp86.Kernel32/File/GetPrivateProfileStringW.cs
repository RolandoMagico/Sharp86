using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetPrivateProfileStringW
{
    public static uint Call(uint app, uint key, uint def, uint buf, uint size, uint file)
    {
        string v = IniGet(app == 0 ? null : U(app), key == 0 ? null : U(key), def == 0 ? "" : U(def), U(file));
        return IniOut(v, buf, size, true, app == 0 || key == 0);
    }
}
